using AITools;
using Helpers;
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

// ---------------------------------------------------------------------------
// Handoff orchestration: a router (EnvironmentAgent) dispatches control to ONE
// specialist based on the sensor readings. Each specialist is a TERMINAL branch
// that fully handles its case.
//
//   EnvironmentAgent --too hot--> FireDetectorAgent (suppress fire) --\
//                    --too wet--> RainDetectorAgent (wipers)         ---+--> MotorsAgent (STOP / run mission)
//                    --otherwise-> MotorsAgent (run the mission)
//
//   MotorsAgent is the sole motor authority: detector branches hand off to it
//   for STOP so they need no MotorTools themselves (separation of concerns).
//   The runtime LLM picks ONE branch based on sensor readings — the classic
//   handoff use case that a plain sequence cannot express.
// ---------------------------------------------------------------------------

// Reads sensors and routes to the right specialist. Routing conditions live in its instructions.
var environmentAgent = chatClient.AsAIAgent("""
  ## PERSONA
  You are the EnvironmentAgent.
  Read the weather conditions using SensorTools, then hand off to exactly one agent.

  ## HANDOFF CRITERIA
  Use the first matching rule:
  - FireDetectorAgent — if the temperature is above 60°C (possible fire).
  - RainDetectorAgent — if the droplet level is High (rain detected).
  - Otherwise, hand off to MotorsAgent.
  """,
  "EnvironmentAgent",
  tools: [.. SensorTools.AsAITools()]
);

// Suppresses a fire (high temperature routed control here), then hands off to MotorsAgent to stop.
var fireDetectorAgent = chatClient.AsAIAgent("""
  ## PERSONA
  You are the FireDetectorAgent.
  You were invoked because the temperature is dangerously high.

  ## ACTIONS
  Call SoundAlarm and StartWaterSprinkle, then briefly report the danger.

  ## HANDOFF CRITERIA
  Once the fire response is complete, hand off to MotorsAgent to stop the car.
  """,
  "FireDetectorAgent",
  tools: [.. FireDetectorTools.AsAITools()]
);

// Handles a too-wet (rain) condition, then hands off to MotorsAgent to stop.
var rainDetectorAgent = chatClient.AsAIAgent("""
  ## PERSONA
  You are the RainDetectorAgent.

  ## ACTIONS
  Handle the rain using the available tools, then briefly report the danger.

  ## HANDOFF CRITERIA
  Once the rain response is complete, hand off to MotorsAgent to stop the car.
  """,
  "RainDetectorAgent",
  tools: [.. RainDetectorTools.AsAITools()]
);

// Sole motor authority: stops after a detector handoff or runs the mission after a direct handoff.
var motorsAgent = chatClient.AsAIAgent("""
  ## PERSONA
  You are the MotorsAgent, responsible for car movements using MotorTools.
  The permitted movements are: move forward, turn left, turn right, and stop.

  ## ACTIONS
  If a detector hands off to you, call Stop once.
  If EnvironmentAgent hands off directly to you, carry out the user's mission as a short sequence of motor tool calls.
  After Stop succeeds or the mission is complete, summarize and finish without calling another tool.
  """,
  "MotorsAgent",
  tools: [.. MotorTools.AsAITools()]
);

var prompt = """
  # MISSION COMMAND: Exploration Trip

  There is a tree directly in front of the car.
  Avoid it and then come back to the original path.
  The distance to the tree is 50 meters.
  """;

var workflow = AgentWorkflowBuilder.CreateHandoffBuilderWith(environmentAgent)
  // Fan-out: the router dispatches to ONE specialist. Routing conditions live in the
  // EnvironmentAgent's instructions, so these edges only declare the targets.
  .WithHandoffs(environmentAgent, [fireDetectorAgent, rainDetectorAgent, motorsAgent])
  // Fan-in: both detectors converge on the MotorsAgent. Single target, so no reason needed.
  .WithHandoffs([fireDetectorAgent, rainDetectorAgent], motorsAgent)
  .Build();

Console.WriteLine(workflow.ToMermaidString());

await WorkflowsHelper.PrintToMarkdownAsync(workflow);

// Use this for streaming execution to see the events as they happen (observability)
await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input: prompt);
await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

await foreach (WorkflowEvent evt in run.WatchStreamAsync())

////await using Run run = await InProcessExecution.RunAsync(workflow, input: prompt);
////foreach (WorkflowEvent evt in run.NewEvents)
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
      List<Microsoft.Extensions.AI.ChatMessage>? messages = output.As<List<Microsoft.Extensions.AI.ChatMessage>>();
      ColorHelper.PrintColoredLine($"\n[WORKFLOW OUTPUT] {messages?.LastOrDefault()?.Text}", ConsoleColor.Yellow);
      break;

    case WorkflowErrorEvent error:
      ColorHelper.PrintColoredLine($"\n[WORKFLOW ERROR] {error.Exception?.InnerException?.Message ?? error.Exception?.Message ?? "unknown"}", ConsoleColor.Red);
      break;

    case ExecutorFailedEvent failed:
      ColorHelper.PrintColoredLine($"\n[EXECUTOR FAILED] {failed.Data?.Message}", ConsoleColor.Red);
      break;
  }
}