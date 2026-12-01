using AITools;
using Helpers;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];

using IChatClient chatClient = new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient()
  .AsBuilder()
  .ConfigureOptions(options => options.Reasoning = new ReasoningOptions { Effort = ReasoningEffort.None })
  .Build();

var environmentAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "EnvironmentAgent",
  Description = "Reads weather conditions and routes the mission to a specialist.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      ## PERSONA
      You are the EnvironmentAgent.
      Read the weather conditions using SensorTools, then hand off to exactly one agent.
      """,
    Tools = [.. SensorTools.AsAITools()],
    MaxOutputTokens = 1024,
  },
});

var fireDetectorAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "FireDetectorAgent",
  Description = "Handles possible fires and explains fire-detector actions.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      ## PERSONA
      You are the FireDetectorAgent.
      You were invoked because the temperature is dangerously high.

      ## ACTIONS
      Call SoundAlarm once and StartWaterSprinkle once for the current fire response, then briefly report the danger.
      """,
    Tools = [.. FireDetectorTools.AsAITools()],
    MaxOutputTokens = 1024,
  },
});

var rainDetectorAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "RainDetectorAgent",
  Description = "Handles heavy rain and explains rain-detector actions.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      ## PERSONA
      You are the RainDetectorAgent.

      ## ACTIONS
      Handle the rain using the available tools, then briefly report the danger.
      """,
    Tools = [.. RainDetectorTools.AsAITools()],
    MaxOutputTokens = 1024,
  },
});

var motorsAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "MotorsAgent",
  Description = "Executes motor requests and explains completed motor actions.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      ## PERSONA
      You are the MotorsAgent, responsible for car movements using MotorTools.
      The permitted movements are: move forward, turn left, turn right, and stop.

      ## ACTIONS
      If a detector hands off to you, call Stop once.
      If EnvironmentAgent hands off directly to you, carry out the user's mission as a short sequence of motor tool calls.
      After Stop succeeds or the mission is complete, summarize and finish without calling another tool.
      """,
    Tools = [.. MotorTools.AsAITools()],
    MaxOutputTokens = 1024,
  },
});

var workflow = AgentWorkflowBuilder.CreateHandoffBuilderWith(environmentAgent)
  // The original prompts' HANDOFF CRITERIA now describe the outgoing handoffs.
  .WithHandoff(environmentAgent, fireDetectorAgent,
    "The temperature is above 60°C (possible fire).")
  .WithHandoff(environmentAgent, rainDetectorAgent,
    "The temperature is 60°C or below and the droplet level is High (rain detected).")
  .WithHandoff(environmentAgent, motorsAgent,
    "The temperature is 60°C or below and the droplet level is not High.")
  .WithHandoffs([fireDetectorAgent, rainDetectorAgent], motorsAgent,
    "Once the fire or rain response is complete, the car must stop.")
  .WithHandoff(motorsAgent, environmentAgent,
    "The user asks for a NEW mission that needs fresh readings.")
  .EnableReturnToPrevious()
  .Build();

string[] turns =
[
  """
  # MISSION COMMAND: Exploration Trip

  There is a tree directly in front of the car.
  Avoid it and then come back to the original path.
  The distance to the tree is 50 meters.
  """,

  "What was your last motor action, and why did you take it?",

  """
  # MISSION COMMAND: Continue Exploration Trip

  Go forward another 2 meters.
  """,
];

// Keep the same run and participant sessions across all three turns.
await using StreamingRun run = await InProcessExecution.OpenStreamingAsync(workflow);
foreach (var turn in turns)
{
  ColorHelper.PrintColoredLine("---------");
  ColorHelper.PrintColoredLine($"\n[USER] {turn}", ConsoleColor.Cyan);

  if (!await run.TrySendMessageAsync(turn)
    || !await run.TrySendMessageAsync(new TurnToken(emitEvents: true)))
  {
    throw new InvalidOperationException("The workflow did not accept the next turn.");
  }

  await foreach (WorkflowEvent evt in run.WatchStreamAsync())
  {
    switch (evt)
    {
      case ExecutorCompletedEvent completed:
        ColorHelper.PrintColoredLine($"[EXECUTOR] {completed.ExecutorId} completed.", ConsoleColor.White);
        break;

      case AgentResponseUpdateEvent update:
        ColorHelper.PrintColored(update.Update.Text, ConsoleColor.Green);
        break;

      case WorkflowOutputEvent output:
        var lastMessage = output.As<List<ChatMessage>>()?.LastOrDefault();
        if (lastMessage?.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(lastMessage.Text))
        {
          ColorHelper.PrintColoredLine($"\n[WORKFLOW OUTPUT] {lastMessage.Text}", ConsoleColor.Yellow);
        }
        break;

      case WorkflowErrorEvent error:
        throw new InvalidOperationException("The workflow reported an error.", error.Exception);

      case ExecutorFailedEvent failed:
        throw new InvalidOperationException($"Executor '{failed.ExecutorId}' failed.");
    }
  }
}
