using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hyperlight;
using HyperlightSandbox.Guest.Python;
using System.Runtime.InteropServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var apiKey = configuration["OpenAI:ApiKey"]!;
var model = configuration["OpenAI:ModelId"]!;

// Guard against unsupported platforms, since Hyperlight requires a supported hypervisor.
if (RuntimeInformation.ProcessArchitecture != Architecture.X64
  || !(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()))
  throw new PlatformNotSupportedException("This Hyperlight sample requires x64 Windows or Linux with a supported hypervisor.");

// Create a chat client for the OpenAI model, with logging middleware to print model calls.
using IChatClient chatClient = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsIChatClient()
  .AsBuilder()
  .Use(ModelLoggingMiddleware.LogModelCallAsync, null)
  .Build();

// Create CodeAct compatible tools, which will be used by both the Tools agent and the CodeAct agent below.
var tools = CodeActTools.Create();

// Configure the Hyperlight CodeAct provider to run Python in a guest WASM module.
var options = HyperlightCodeActProviderOptions.CreateForWasm(PythonGuestModule.GetModulePath());
options.Tools = tools;
// Approval is asked once per execute_code script, not per tool: the sandbox reaches tools through call_tool(...),
// so a tool's own approval flag is never checked at call time. By default (NeverRequire), Hyperlight makes execute_code
// require approval if any tool is an ApprovalRequiredAIFunction (documented for Hyperlight only); AlwaysRequire makes the gate explicit.
options.ApprovalMode = CodeActApprovalMode.AlwaysRequire;
options.HeapSize = "128Mi";
options.StackSize = "80Mi";

// Python runs in the guest; registered C# callbacks still run in the host.
using var codeAct = new HyperlightCodeActProvider(options);

var instructions = """
  Read Robby's temperature and droplet level, then act on the readings; never invent readings.
  - Temperature above 60°C (possible fire): sound the alarm, start the water sprinkle, then stop the car.
  - Droplet level High (rain detected): start the wipers, then stop the car.
  - Otherwise conditions are safe: carry out the mission as a short move sequence.

  Use synchronous call_tool(...), not await or asyncio.run; import only json, and no __future__ imports.
  End the Python with print(json.dumps(...)) of its results; answer only from what it printed.
  """;

// The Tools agent uses the same instructions as the CodeAct agent, but does not have the Hyperlight provider.
var agent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "CodeActAgent",
  AIContextProviders = [codeAct],
  ChatOptions = new ChatOptions
  {
    MaxOutputTokens = 4096,
    Instructions = instructions
  }
});

var prompt = """
  # MISSION COMMAND: Exploration Trip

  There is a wide wall in front of the car.
  Go back and find another path.
  """;
Console.WriteLine($"USER: {prompt}");

var session = await agent.CreateSessionAsync();

// The agent has generated Python code to read Robby's sensors and act on the readings.
var response = await agent.RunAsync(prompt, session);

// If the response does not contain a tool call, print the model's text and exit.
var request = response.Messages.SelectMany(message => message.Contents)
  .OfType<ToolApprovalRequestContent>().SingleOrDefault();
if (request is null)
{
  Console.WriteLine($"ASSISTANT: {response.Text}");
  return;
}

// If the response contains a tool call, print the Python code and ask the user to approve execution.
var call = (FunctionCallContent)request.ToolCall;
Console.WriteLine($"\nREVIEW PYTHON:\n{call.Arguments!["code"]}");
Console.Write("Approve execution? (Y/N): ");
var approved = string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
Console.WriteLine(approved ? "EXECUTION APPROVED" : "EXECUTION DECLINED");

// Send the approval or rejection back to the agent and print the final response.
response = await agent.RunAsync(
  [new ChatMessage(ChatRole.User, [request.CreateResponse(approved)])], session);

// Print the model's final text.
Console.WriteLine($"ASSISTANT: {response.Text}");
