using CommunityToolkit.VectorData.InMemory;
using Helpers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];
var embeddingModel = configuration["OpenAI:EmbeddingModelId"];

var client = new OpenAIClient(apiKey);
var chatClient = client.GetChatClient(model);

IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator = client
  .GetEmbeddingClient(embeddingModel)
  .AsIEmbeddingGenerator();

InMemoryVectorStore vectorStore = new(new InMemoryVectorStoreOptions
{
  EmbeddingGenerator = embeddingGenerator
});

ChatHistoryMemoryProvider chatHistoryMemoryProvider = new(
  vectorStore,
  collectionName: "RobotCarKnowledge",
  vectorDimensions: 1536,
  session => new ChatHistoryMemoryProvider.State(
    storageScope: new() { UserId = "User_1", SessionId = Guid.NewGuid().ToString() },
    searchScope: new() { UserId = "User_1" }),
  options: new ChatHistoryMemoryProviderOptions { MaxResults = 2 }
);

ChatClientAgent weatherAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "WeatherAgent",
  Description = "An agent that feeds weather information.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      You are an AI assistant collecting weather information.
      Acknowledge receipt in one sentence without repeating the reports.
      """
  },
  AIContextProviders = [chatHistoryMemoryProvider],
});

Microsoft.Extensions.AI.ChatMessage[] weatherReports =
[
  new(ChatRole.User, "June 1, 2025 - Morning: 14°C, partly cloudy, wind 8 km/h, dry. Afternoon: 20°C, mostly sunny, wind 12 km/h, no rain. Night: 13°C, clear, wind 6 km/h, calm."),
  new(ChatRole.User, "June 2, 2025 - Morning: 15°C, sunny, wind 10 km/h, dry. Afternoon: 22°C, mostly sunny, wind 14 km/h, dry roads. Night: 14°C, few clouds, wind 8 km/h, no precipitation."),
  new(ChatRole.User, "June 3, 2025 - Morning: 13°C, cloudy, wind 10 km/h, dry. Afternoon: 21°C, clearing skies, wind 13 km/h, dry. Night: 13°C, mostly clear, wind 7 km/h, calm."),
  new(ChatRole.User, "June 4, 2025 - Morning: 12°C, overcast, wind 11 km/h, dry. Afternoon: 19°C, showers likely, wind 16 km/h, wet roads possible. Night: 12°C, cloudy, wind 9 km/h, light drizzle."),
  new(ChatRole.User, "June 5, 2025 - Morning: 12°C, cloudy, wind 13 km/h, occasional light rain. Afternoon: 18°C, overcast, wind 18 km/h, scattered rain showers. Night: 11°C, mostly cloudy, wind 10 km/h, some drizzle.")
];

AgentSession weatherSession = await weatherAgent.CreateSessionAsync();
foreach (var report in weatherReports)
{
  report.MessageId = Guid.NewGuid().ToString();
  ColorHelper.PrintColoredLine($"USER: {report.Text}", ConsoleColor.Yellow);
}
AgentResponse weatherResponse = await weatherAgent.RunAsync(weatherReports, weatherSession);
ColorHelper.PrintColoredLine($"WEATHER: {weatherResponse.Text}", ConsoleColor.Green);

ChatClientAgent motorsAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "MotorsAgent",
  Description = "An agent that assists a robot with the basic moves.",
  ChatOptions = new ChatOptions
  {
    Instructions = """
      You are an AI assistant controlling a robot car capable of performing basic moves: forward, backward, turn left, turn right, and stop.
      You have to break down the provided complex commands into the basic moves you know.
      For movement commands, respond only with the moves and their parameters (angle or distance).
      For weather questions, use only the stored reports. If the requested reading is missing, say so.
      """
  },
  AIContextProviders = [chatHistoryMemoryProvider],
});

// Share user-scoped memory without sharing the weather agent's chat history.
AgentSession motorsSession = await motorsAgent.CreateSessionAsync();
var weatherQuestion = "What were the temperature and road conditions on June 2, 2025, in the afternoon?";
ColorHelper.PrintColoredLine($"USER: {weatherQuestion}", ConsoleColor.Yellow);
AgentResponse weatherAnswer = await motorsAgent.RunAsync(weatherQuestion, motorsSession);
ColorHelper.PrintColoredLine($"MOTORS: {weatherAnswer.Text}", ConsoleColor.Green);

var prompt = """
  Complex command: 
  "There is a tree directly in front of the car. Avoid it and then return to the original path."
  """;
ColorHelper.PrintColoredLine($"USER: {prompt}", ConsoleColor.Yellow);
AgentResponse response = await motorsAgent.RunAsync(prompt, motorsSession);
ColorHelper.PrintColoredLine($"ASSISTANT: {response.Text}", ConsoleColor.Green);

var followUpPrompt = "What was your second to last basic move?";
ColorHelper.PrintColoredLine($"USER: {followUpPrompt}", ConsoleColor.Yellow);
AgentResponse followUpResponse = await motorsAgent.RunAsync(followUpPrompt, motorsSession);
ColorHelper.PrintColoredLine($"ASSISTANT: {followUpResponse.Text}", ConsoleColor.Green);

Console.WriteLine("MOTORS SESSION HISTORY:");
await AgentsHelper.PrintChatMessagesAsync(motorsSession);
