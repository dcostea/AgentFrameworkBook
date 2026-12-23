using Providers;
using Helpers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using OpenAI.Responses;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];

var providerFilePath = @"Data\robot-car-guidelines.txt";
AIContextProvider fileBasedContextProvider = new FileBasedContextProvider(providerFilePath);
ChatHistoryProvider inMemoryChatHistoryProvider = new InMemoryChatHistoryProvider();

ChatClientAgent agent = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsAIAgent(new ChatClientAgentOptions
  {
    Name = "RobotCarAgent",
    Description = "An agent that assists a robot with the basic moves.",
    ChatOptions = new ChatOptions
    {
      Instructions = """
      You are an AI assistant controlling a robot car capable of performing basic moves: forward, backward, turn left, turn right, and stop.
      You have to break down the provided complex commands into the basic moves you know.
      Respond only with the moves and their parameters (angle or distance), without any additional explanations.
      """,
    },
    AIContextProviders = [fileBasedContextProvider],
    ChatHistoryProvider = inMemoryChatHistoryProvider
  });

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

Console.WriteLine("HISTORY:");
await AgentsHelper.PrintChatMessagesAsync(session);
