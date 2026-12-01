using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

//var model = "gemma-4-e2b-it-generic-gpu:3";
//var model = "qwen3-vl-8b-instruct-generic-cpu:2";
var model = "qwen3.5-9b-generic-gpu:4";
var endpoint = "http://127.0.0.1:5273/v1/";

var prompt = """
  ## Persona
  You are an AI assistant controlling a robot car capable of performing basic moves: forward, backward, turn left, turn right, and stop.

  ## Action
  You have to break down the provided complex commands into the basic moves you know.

  ## Complex Command
  There is a tree in front of the car. Avoid it and resume the original path.

  ## Template
  Respond with a JSON array like [move1, move2, move3].
  Do not respond with reasoning, comments, or any additional text.
  """;
Console.WriteLine($"USER: {prompt}");

// The OpenAI SDK requires a credential, but the local server does not require an API key.
var openAIClient = new OpenAIClient(new ApiKeyCredential("not-needed"), new OpenAIClientOptions
{
  Endpoint = new Uri(endpoint)
});

// Using the OpenAI SDK directly against Foundry Local.
ChatClient foundryChatClient = openAIClient.GetChatClient(model);
ClientResult<ChatCompletion> response = await foundryChatClient.CompleteChatAsync([new UserChatMessage(prompt)],
  new ChatCompletionOptions { MaxOutputTokenCount = 512 });
Console.WriteLine($"\nAssistant (Foundry Local ChatClient): {response.Value.Content.First().Text}");

// Using the same local model through the IChatClient abstraction.
using IChatClient chatClient = foundryChatClient.AsIChatClient();
ChatResponse chatResponse = await chatClient.GetResponseAsync(prompt,
  new ChatOptions { MaxOutputTokens = 512 });
Console.WriteLine($"\nAssistant (IChatClient): {chatResponse.Text}");
