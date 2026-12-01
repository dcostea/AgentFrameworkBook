using FileSkills;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];
using var chatClient = new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient();
using var skillsProvider = MaintenanceReportSkills.CreateProvider();

var instructions = """
  ## PERSONA
  You are RobotCarAgent, helping Robby's operator understand maintenance notes.
  You replace EnvironmentAgent and its three specialists with one agent using skills.

  ## ACTIONS
  Use a skill when its advertised description matches the user's task.
  Load its instructions before reading the resources it asks for.
  Read only the resources relevant to the request; do not read every file automatically.
  Answer unrelated questions directly without loading a skill.

  ## CONTEXT
  This is a report-writing example. No sensor readings or hardware operations are available.
  Never claim to have inspected, calibrated, repaired, or updated Robby.

  ## TEMPLATE
  Follow a loaded skill's report template; otherwise give a concise direct answer.
  """;

AIAgent agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  Name = "RobotCarAgent",
  ChatOptions = new ChatOptions
  {
    Instructions = instructions,
    AllowMultipleToolCalls = false,
    MaxOutputTokens = 1200
  },
  AIContextProviders = [skillsProvider]
})
  .AsBuilder()
  .Use(ToolLoggingMiddleware.LogToolCallAsync)
  .Build();

var batteryPrompt = """
  Prepare a maintenance report for Robby's battery from these notes:
  charge is 35%; the case is intact; battery health was not measured.
  """;

var sensorsPrompt = """
  Prepare a maintenance report for Robby's sensors from these notes:
  the temperature reading is missing; the distance sensor lens is dusty;
  the last calibration date is unknown.
  """;

var unrelatedPrompt = "What does the word maintenance mean? Answer in one sentence.";

Console.WriteLine("One portable skill, two references, one template. No scripts or hardware operations are configured.");

Console.WriteLine($"\nUSER: {batteryPrompt}");
var batteryResponse = await agent.RunAsync(batteryPrompt);
Console.WriteLine($"ASSISTANT: {batteryResponse.Text}");

Console.WriteLine($"\nUSER: {sensorsPrompt}");
var sensorsResponse = await agent.RunAsync(sensorsPrompt);
Console.WriteLine($"ASSISTANT: {sensorsResponse.Text}");

Console.WriteLine($"\nUSER: {unrelatedPrompt}");
var unrelatedResponse = await agent.RunAsync(unrelatedPrompt);
Console.WriteLine($"ASSISTANT: {unrelatedResponse.Text}");
