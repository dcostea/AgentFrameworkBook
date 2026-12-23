using System.Text.Json;
using AITools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
#pragma warning disable OPENAI001 // The pinned SDK marks the Responses adapter as experimental.
using var chatClient = new OpenAIClient(configuration["OpenAI:ApiKey"])
  .GetResponsesClient().AsIChatClient(configuration["OpenAI:ModelId"]);
#pragma warning restore OPENAI001

var motors = new AgentInlineSkill("motors",
  "Move Robby backward by a distance in meters.",
  """
  Request backward once with the requested distance in meters.
  Report a simulated move only on success. On rejection or failure, report it without retrying.
  """)
  .AddScript("backward", MotorTools.BackwardAsync);
using var skills = new AgentSkillsProvider([motors], options: new AgentSkillsProviderOptions
{
  DisableLoadSkillApproval = false,         // Require approval for loading skills
  DisableReadSkillResourceApproval = true,
  DisableRunSkillScriptApproval = false     // Require approval for running scripts
});

var agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  Name = "RobotCarAgent",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      For a request to back up, load motors before requesting its script.
      If loading is rejected or fails, report it and stop without requesting the script.
      """,
    MaxOutputTokens = 1024,
    AllowMultipleToolCalls = false
  },
  AIContextProviders = [skills]
});

var prompt = "Back up 2 meters.";
Console.WriteLine($"USER: {prompt}");
var session = await agent.CreateSessionAsync();
var response = await agent.RunAsync(prompt, session);

var approvalSteps = new[]
{
  AgentSkillsProvider.LoadSkillToolName,
  AgentSkillsProvider.RunSkillScriptToolName
};

foreach (var expectedTool in approvalSteps)
{
  var request = response.Messages
    .SelectMany(message => message.Contents)
    .OfType<ToolApprovalRequestContent>()
    .SingleOrDefault();

  if (request is null)
    break;

  if (request.ToolCall is not FunctionCallContent call)
    throw new InvalidOperationException("Expected a function call to approve.");

  if (call.Name != expectedTool)
  {
    Console.Error.WriteLine($"[STOPPED] Expected {expectedTool}, but received {call.Name}. No approval sent.");
    return;
  }

  var question = expectedTool == AgentSkillsProvider.LoadSkillToolName
    ? "Allow loading the skill?"
    : "Allow running the script?";
  Console.WriteLine($"[PENDING] {call.Name} {JsonSerializer.Serialize(call.Arguments)}");
  Console.Write($"{question} (Y/N): ");
  var approved = string.Equals(Console.ReadLine(), "Y", StringComparison.OrdinalIgnoreCase);
  Console.WriteLine($"APPROVAL: {(approved ? "Approved" : "Rejected")}");
  var decision = new ChatMessage(ChatRole.User, [request.CreateResponse(approved)]);
  response = await agent.RunAsync([decision], session);

  if (!approved)
    break;
}
if (!string.IsNullOrWhiteSpace(response.Text))
  Console.WriteLine($"ASSISTANT: {response.Text}");
