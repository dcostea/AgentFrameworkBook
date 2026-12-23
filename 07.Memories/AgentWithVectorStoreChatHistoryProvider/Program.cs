using CommunityToolkit.VectorData.InMemory;
using Helpers;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using Providers;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];
var embeddingModel = configuration["OpenAI:EmbeddingModelId"];

var client = new OpenAIClient(apiKey);
using var embeddingGenerator = client.GetEmbeddingClient(embeddingModel).AsIEmbeddingGenerator();
using var vectorStore = new InMemoryVectorStore();
using var history = vectorStore.GetCollection<string, ChatHistoryItem>("ChatHistory");
await history.EnsureCollectionExistsAsync();

const int TopResults = 1;

VectorStoreChatHistoryProvider vectorStoreChatHistoryProvider = new(history, embeddingGenerator, TopResults);

ChatClientAgent agent = client.GetChatClient(model)
  .AsAIAgent(new ChatClientAgentOptions
  {
    Name = "RobotCarAgent",
    Description = "An agent that assists a robot with the basic moves.",
    ChatOptions = new ChatOptions
    {
      Instructions = """
        You are an AI assistant controlling a robot car capable of performing basic moves: forward, backward, turn left, turn right, and stop.
        You have to break down the provided complex commands into the basic moves you know.
        For a question about a previous maneuver, describe the plan from the conversation history.
        If the plan is missing, say so instead of inventing one.
      """
    },
    ChatHistoryProvider = vectorStoreChatHistoryProvider
  });

AgentSession session = await agent.CreateSessionAsync();
string[] prompts =
[
  "There is a tree directly in front of the car. Avoid it and then return to the original path.",
  "Move forward 20 meters and stop.",
  "Turn right 90 degrees and move forward 10 meters.",
  "How did you plan to navigate around the obstacle?"
];

foreach (var prompt in prompts)
{
  ColorHelper.PrintColoredLine($"USER: {prompt}", ConsoleColor.Yellow);
  AgentResponse response = await agent.RunAsync(prompt, session);
  ColorHelper.PrintColoredLine($"ASSISTANT: {response.Text}", ConsoleColor.Green);
}
