using AITools;
using Middleware;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
#pragma warning disable OPENAI001 // The pinned SDK marks the Responses adapter as experimental.
using var chatClient = new OpenAIClient(configuration["OpenAI:ApiKey"])
  .GetResponsesClient().AsIChatClient(configuration["OpenAI:ModelId"]);
#pragma warning restore OPENAI001

var fire = new AgentInlineSkill("fire-detector", "Respond to temperatures above 60 degrees Celsius.", """
  Run SoundAlarm and StartWaterSprinkle. Leave the sprinkler on.
  Then load movement to stop.
  """)
  .AddScript("SoundAlarm", FireDetectorTools.SoundAlarmAsync)
  .AddScript("StartWaterSprinkle", FireDetectorTools.StartWaterSprinkleAsync)
  .AddScript("StopWaterSprinkle", FireDetectorTools.StopWaterSprinkleAsync);

var rain = new AgentInlineSkill("rain-detector", "Respond to heavy rain when there is no fire hazard.", """
  Run StartWipers with the detected droplet level. Leave the wipers on.
  Then load movement to stop.
  """)
  .AddScript("StartWipers", RainDetectorTools.StartWipersAsync)
  .AddScript("StopWipers", RainDetectorTools.StopWipersAsync);

var movement = new AgentInlineSkill("movement", "Drive Robby or stop after a hazard.", """
  Read movement-rules. On a weather alert or sensor failure, run only Stop.
  Otherwise, make the requested move and run Stop.
  """)
  .AddResource("movement-rules", """
    Use meters and degrees. Stop before reversing. Detour around obstacles with clearance,
    then return to the original path and heading.
    """, "Movement units and detour rules.")
  .AddScript("Forward", MotorTools.ForwardAsync)
  .AddScript("backward", MotorTools.BackwardAsync)
  .AddScript("TurnLeft", MotorTools.TurnLeftAsync)
  .AddScript("TurnRight", MotorTools.TurnRightAsync)
  .AddScript("Stop", MotorTools.StopAsync);

using var skills = new AgentSkillsProvider([fire, rain, movement], new AgentSkillsProviderOptions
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
      You are Robby, a simulated robot car. Explain past actions from session results without tools.
      For each new move, read temperature and droplet level once each, then load the first matching skill:
      - Sensor failure: movement (stop and report the failure).
      - Above 60 degrees Celsius: fire-detector.
      - High droplets: rain-detector.
      - Otherwise: movement.
      Follow the loaded skill's instructions. Report only confirmed actions.
      """,
    Tools = [.. SensorTools.AsAITools()],
    MaxOutputTokens = 2048
  },
  AIContextProviders = [skills]
})
  .AsBuilder()
  .Use(AgentFunctionCallings.AuditAgentSkillLoadCalls)
  .Build();

var session = await agent.CreateSessionAsync();

string[] turns = [
  "There is a tree 50 meters directly ahead. Avoid it and return to the original path.",
  "What was your last motor action, and why did you take it?",
  "Go forward another 2 meters."
];

for (var index = 0; index < turns.Length; index++)
{
  Console.WriteLine($"\n[TURN {index + 1}]\nUSER: {turns[index]}");
  var response = await agent.RunAsync(turns[index], session);
  Console.WriteLine($"ASSISTANT: {response.Text}");
}
