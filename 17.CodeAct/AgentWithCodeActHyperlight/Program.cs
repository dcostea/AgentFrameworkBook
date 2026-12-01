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
options.HeapSize = "128Mi";
options.StackSize = "80Mi";

// Python runs in the guest; registered C# callbacks still run in the host.
using var codeActProvider = new HyperlightCodeActProvider(options);

const string instructions = """
  Read Robby's temperature and droplet level, then act on the readings; never invent readings.
  - Temperature above 60°C (possible fire): sound the alarm, start the water sprinkle, then stop the car.
  - Droplet level High (rain detected): start the wipers, then stop the car.
  - Otherwise conditions are safe: carry out the mission as a short move sequence.
  """;

// The Tools agent uses the same instructions as the CodeAct agent, but does not have the Hyperlight provider.
var toolsAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "ToolsAgent",
  ChatOptions = new ChatOptions
  {
    MaxOutputTokens = 4096,
    Instructions = instructions,
    Tools = [.. tools]
  }
});

// The CodeAct agent uses the same instructions as the Tools agent,
// but adds guidance for how to call tools from Python code.
var codeActAgentInstructions = $"""
  {instructions}
  Use synchronous call_tool(...), not await or asyncio.run; import only json, and no __future__ imports.
  End the Python with print(json.dumps(...)) of its results.
  Answer only from what it printed.
  """;

// The CodeAct agent uses the same instructions as the Tools agent,
// but adds guidance for how to call tools from Python code.
var codeActAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "CodeActAgent",
  ChatOptions = new ChatOptions
  {
    MaxOutputTokens = 4096,
    // Print observations so the model can ground its answer in execution results.
    Instructions = codeActAgentInstructions
  },
  AIContextProviders = [codeActProvider]
});

var prompt = """
  # MISSION COMMAND: Exploration Trip

  There is a tree directly in front of the car.
  Avoid it and then come back to the original path.
  The distance to the tree is 50 meters.
  """;
Console.WriteLine($"USER: {prompt}");

Console.WriteLine("USING AGENT WITH TOOLS");
var response = await toolsAgent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");

Console.WriteLine("\nUSING CODE ACT AGENT");
var response2 = await codeActAgent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response2.Text}");
