using AITools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
using var chatClient = new OpenAIClient(configuration["OpenAI:ApiKey"])
  .GetChatClient(configuration["OpenAI:ModelId"]).AsIChatClient()
  .AsBuilder()
  .ConfigureOptions(options => options.Reasoning = new ReasoningOptions { Effort = ReasoningEffort.None })
  .Build();

var fire = new AgentInlineSkill("fire-detector", "Respond to a dangerously high temperature.", """
  Run SoundAlarm and StartWaterSprinkle. Briefly report the danger.
  Then load motors to stop.
  """)
  .AddScript("SoundAlarm", FireDetectorTools.SoundAlarmAsync)
  .AddScript("StartWaterSprinkle", FireDetectorTools.StartWaterSprinkleAsync)
  .AddScript("StopWaterSprinkle", FireDetectorTools.StopWaterSprinkleAsync);

var rain = new AgentInlineSkill("rain-detector", "Respond to a high droplet level.", """
  Run StartWipers with the detected droplet level. Briefly report the danger.
  Then load motors to stop.
  """)
  .AddScript("StartWipers", RainDetectorTools.StartWipersAsync)
  .AddScript("StopWipers", RainDetectorTools.StopWipersAsync);

var motors = new AgentInlineSkill("motors", "Control the robot car's movements.", """
  Use only Forward, TurnLeft, TurnRight, and Stop.
  After a detector skill, run Stop once. Otherwise, carry out the mission in a few moves.
  Summarize and finish without more tool calls after Stop succeeds or the mission is complete.
  """)
  .AddScript("Forward", MotorTools.ForwardAsync)
  .AddScript("TurnLeft", MotorTools.TurnLeftAsync)
  .AddScript("TurnRight", MotorTools.TurnRightAsync)
  .AddScript("Stop", MotorTools.StopAsync)
  .AddScript("Backward", MotorTools.BackwardAsync);

using var skills = new AgentSkillsProvider([fire, rain, motors], new AgentSkillsProviderOptions
{
  DisableLoadSkillApproval = true,
  DisableReadSkillResourceApproval = true,
  DisableRunSkillScriptApproval = true
});

var agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  Name = "RobotCarAgent",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      You are Robby, a simulated robot car.
      Read temperature and droplet level, then load the first matching skill:
      - Above 60 degrees Celsius: fire-detector.
      - High droplets: rain-detector.
      - Otherwise: motors.
      Follow the loaded skill's instructions. Use its scripts for actions.
      """,
    Tools = [.. SensorTools.AsAITools()],
    MaxOutputTokens = 2048
  },
  AIContextProviders = [skills]
});

var prompt = """
  # MISSION COMMAND: Exploration Trip

  There is a tree directly in front of the car.
  Avoid it and then come back to the original path.
  The distance to the tree is 50 meters.
  """;

Console.WriteLine($"USER: {prompt}");
var response = await agent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");
