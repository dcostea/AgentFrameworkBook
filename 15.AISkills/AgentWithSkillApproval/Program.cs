using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using SkillApproval;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];

using var chatClient = new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient();
using var skillsProvider = FirmwareSkills.CreateProvider();
var toolLogging = new ToolLoggingMiddleware();

var instructions = """
  ## PERSONA
  You are RobotCarAgent, maintaining Robby in a local simulation.
  You replace EnvironmentAgent and its three specialists with one agent using skills.

  ## ACTIONS
  1. For a firmware update, load firmware-update and follow its update-checklist resource.
  2. Request the skill's UpdateFirmware script once. The host, not the model, asks for approval.
     A user asking for an update is not approval of the pending tool call.
  3. If the operator rejects the call, acknowledge the rejection and stop without retrying
     or using another route. Do not claim that an unexecuted operation succeeded.
  4. Report only results confirmed by tools. On failure, stop and explain the failure.

  ## TEMPLATE
  End with UPDATED and the confirmed result, or NOT_UPDATED and the reason.
  """;

var agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  Name = "RobotCarAgent",
  ChatOptions = new ChatOptions
  {
    Instructions = instructions,
    MaxOutputTokens = 1024,
    AllowMultipleToolCalls = false
  },
  AIContextProviders = [skillsProvider]
})
  .AsBuilder()
  .UseToolApproval(new ToolApprovalAgentOptions
  {
    AutoApprovalRules = [AgentSkillsProvider.ReadOnlyToolsAutoApprovalRule],
    MaxAutoApprovalIterations = 8
  })
  .Use(toolLogging.LogToolCallAsync)
  .Build();

var prompt = """
  Please update Robby's firmware using the firmware-update skill.
  """;

Console.WriteLine("Trusted inline skill; shared mock firmware update; no hardware access.");
Console.WriteLine("Only Y approves a displayed tool call. All other input, including Enter or EOF, rejects it.");
Console.WriteLine($"USER: {prompt}");
Console.WriteLine($"Completed firmware updates before the run: {toolLogging.CompletedFirmwareUpdates}");

var session = await agent.CreateSessionAsync();
var response = await agent.RunAsync(prompt, session);
var request = response.Messages
  .SelectMany(message => message.Contents)
  .OfType<ToolApprovalRequestContent>()
  .SingleOrDefault();
if (request is null)
{
  Console.WriteLine($"ASSISTANT: {response.Text}");
  return;
}

var toolCall = (FunctionCallContent)request.ToolCall;
Console.WriteLine($"[PENDING] {toolCall.Name} {JsonSerializer.Serialize(toolCall.Arguments)}");
Console.Write("Approve this tool call? (Y/N): ");
var approved = Console.ReadLine()?.Equals("Y", StringComparison.OrdinalIgnoreCase) ?? false;
Console.WriteLine($"APPROVAL: {(approved ? "Approved" : "Rejected")}");

response = await agent.RunAsync(
  [new ChatMessage(ChatRole.User, [request.CreateResponse(approved)])], session);
Console.WriteLine($"ASSISTANT: {response.Text}");
Console.WriteLine($"Completed firmware updates at exit: {toolLogging.CompletedFirmwareUpdates}");
