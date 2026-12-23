using Helpers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];

ChatClientAgent agent = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsAIAgent(instructions: """
    You are an AI assistant controlling a robot car capable of performing basic moves: forward, backward, turn left, turn right, and stop.
    You have to break down the provided complex commands into the basic moves you know.
    Respond only with the moves and their parameters (angle or distance), without any additional explanations.
    """
  );

AgentSession session = await agent.CreateSessionAsync();

var prompt = """
  Complex command: 
  "There is a tree directly in front of the car. Avoid it and then return to the original path."
  """;
ColorHelper.PrintColoredLine($"USER: {prompt}", ConsoleColor.Yellow);
AgentResponse response = await agent.RunAsync(prompt, session);
ColorHelper.PrintColoredLine($"ASSISTANT: {response.Text}", ConsoleColor.Green);

var followUpPrompt = "What was your second to last basic move?";
ColorHelper.PrintColoredLine($"USER: {followUpPrompt}", ConsoleColor.Yellow);
AgentResponse followUpResponse = await agent.RunAsync(followUpPrompt, session);
ColorHelper.PrintColoredLine($"ASSISTANT: {followUpResponse.Text}", ConsoleColor.Green);

