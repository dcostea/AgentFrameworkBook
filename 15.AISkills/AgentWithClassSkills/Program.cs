using ClassSkills;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];

var services = new ServiceCollection();
services.AddSingleton<MaintenanceService>();
using var serviceProvider = services.BuildServiceProvider();

using var chatClient = new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient();
using var skillsProvider = new AgentSkillsProvider([new MaintenanceSkill()], new AgentSkillsProviderOptions
{
  // Only trusted local content and shared mock checks bypass approval in this example.
  DisableLoadSkillApproval = true,
  DisableReadSkillResourceApproval = true,
  DisableRunSkillScriptApproval = true
});

var instructions = """
  ## PERSONA
  You are RobotCarAgent, helping Robby's operator with simulated maintenance inspections.

  ## ACTIONS
  Use the maintenance-inspection skill when its description matches the request.
  Load the skill and follow its procedure, reading its checklist before invoking its scripts.
  Answer unrelated questions directly without loading the skill.

  ## CONTEXT
  One agent uses a class-based skill whose resources and scripts receive host-provided services.
  No real hardware operations are available. Never invent readings or claim unexecuted actions.

  ## TEMPLATE
  Give a concise summary of the confirmed simulated readings, including their units.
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
}, services: serviceProvider)
  .AsBuilder()
  .Use(ToolLoggingMiddleware.LogToolCallAsync)
  .Build();

var prompt = "Please check Robby's battery health and tire pressure, and summarize the readings. Do not perform repairs.";

Console.WriteLine("One class-based skill; a DI-provided maintenance service; shared mock checks only.");
Console.WriteLine($"USER: {prompt}");
var session = await agent.CreateSessionAsync();
using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(2));
var response = await agent.RunAsync(prompt, session, cancellationToken: cancellation.Token);
Console.WriteLine($"ASSISTANT: {response.Text}");
