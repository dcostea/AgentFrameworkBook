using Microsoft.Agents.AI;
using Microsoft.Agents.AI.LocalCodeAct;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var apiKey = configuration["OpenAI:ApiKey"]!;
var model = configuration["OpenAI:ModelId"]!;
var pythonPath = configuration["PythonPath"]!;

using IChatClient chatClient = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsIChatClient()
  .AsBuilder()
  .Use(ModelLoggingMiddleware.LogModelCallAsync, null)
  .Build();

var tools = CodeActTools.Create();

using var codeAct = new LocalCodeActProvider(pythonPath, new LocalCodeActProviderOptions
{
  Tools = tools,
  // Approval is asked once per execute_code script, not per tool: the script's call_tool(...) calls go straight to the host tools,
  // so a tool's own approval flag is never checked. Unlike Hyperlight, the docs do not describe approval propagating from
  // ApprovalRequiredAIFunction tools in Local CodeAct, so the script gate is set explicitly.
  ApprovalMode = LocalCodeActApprovalMode.AlwaysRequire,
  ExecutionLimits = new ProcessExecutionLimits { TimeoutSeconds = 30 }
});

// Print observations so the model can ground its answer in execution results.
var instructions = """
  Read Robby's temperature and droplet level, then act on the readings; never invent readings.
  - Temperature above 60°C (possible fire): sound the alarm, start the water sprinkle, then stop the car.
  - Droplet level High (rain detected): start the wipers, then stop the car.
  - Otherwise conditions are safe: carry out the mission as a short move sequence.

  Use top-level await, not asyncio.run; import only json, and no __future__ imports.
  End the Python with print(json.dumps(...)) of its results; answer only from what it printed.
  """;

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

var response = await agent.RunAsync(prompt, session);

var request = response.Messages.SelectMany(message => message.Contents)
  .OfType<ToolApprovalRequestContent>().SingleOrDefault();
if (request is null)
{
  Console.WriteLine($"ASSISTANT: {response.Text}");
  return;
}

var call = (FunctionCallContent)request.ToolCall;
Console.WriteLine($"\nREVIEW PYTHON:\n{call.Arguments!["code"]}");
Console.Write("Approve execution? (Y/N): ");
var approved = string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
Console.WriteLine(approved ? "EXECUTION APPROVED" : "EXECUTION DECLINED");

response = await agent.RunAsync(
  [new ChatMessage(ChatRole.User, [request.CreateResponse(approved)])], session);
Console.WriteLine($"ASSISTANT: {response.Text}");
