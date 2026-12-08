using FileSkills;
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

var skillDirectory = Path.Combine(AppContext.BaseDirectory, "skills", "maintenance-inspection");

using var skills = new AgentSkillsProvider(
  new MaintenanceSkillsSource(skillDirectory),
  options: new AgentSkillsProviderOptions
  {
    DisableLoadSkillApproval = true,
    DisableReadSkillResourceApproval = true,
    DisableRunSkillScriptApproval = true
  },
  ownsSource: true);

var agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  Name = "RobotCarAgent",
  ChatOptions = new ChatOptions
  {
    Instructions = "Load and follow maintenance-inspection only for battery-health or tire-pressure requests.",
    MaxOutputTokens = 1200
  },
  AIContextProviders = [skills]
})
  .AsBuilder()
  .Use(AgentFunctionCallings.AuditAgentFunctionCalls)
  .Build();

var prompt = "Check Robby's battery health and tire pressure, then summarize the readings.";
Console.WriteLine($"USER: {prompt}");
var response = await agent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");
