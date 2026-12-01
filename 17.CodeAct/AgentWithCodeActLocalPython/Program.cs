using Microsoft.Agents.AI;
using Microsoft.Agents.AI.LocalCodeAct;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var apiKey = configuration["OpenAI:ApiKey"]!;
var model = configuration["OpenAI:ModelId"]!;
var pythonPath = configuration["PythonPath"]!;

var tools = CodeActTools.Create();

using IChatClient chatClient = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsIChatClient()
  .AsBuilder()
  .Use(ModelLoggingMiddleware.LogModelCallAsync, null)
  .Build();

using var codeActProvider = new LocalCodeActProvider(pythonPath, new LocalCodeActProviderOptions
{
  Tools = tools,
  ApprovalMode = LocalCodeActApprovalMode.NeverRequire,
  ExecutionLimits = new ProcessExecutionLimits { TimeoutSeconds = 30 }
});

// The Handoff workflow's routing, migrated into one agent and shared by both variants below.
const string instructions = """
  Read Robby's temperature and droplet level, then act on the readings; never invent readings.
  - Temperature above 60°C (possible fire): sound the alarm, start the water sprinkle, then stop the car.
  - Droplet level High (rain detected): start the wipers, then stop the car.
  - Otherwise conditions are safe: carry out the mission as a short move sequence.
  """;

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

var codeActAgentInstructions = $"""
  {instructions}
  Use top-level await, not asyncio.run; import only json, and no __future__ imports.
  End the Python with print(json.dumps(...)) of its results.
  Answer only from what it printed.
  """;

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

Console.WriteLine("Using agent with tools");
var response = await toolsAgent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");

Console.WriteLine("\nUsing code act agent");
var response2 = await codeActAgent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response2.Text}");
