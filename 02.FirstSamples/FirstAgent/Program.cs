using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var model = configuration["OpenAI:ModelId"];
var apiKey = configuration["OpenAI:ApiKey"];
var chatClient = new OpenAIClient(apiKey)
  .GetChatClient(model);

AIAgent agent = chatClient.AsAIAgent("""
  ## Persona
  You are an AI assistant controlling a robot car capable of performing 
  basic moves: forward, backward, turn left, turn right, and stop.
 
  ## Action
  You have to break down the provided complex commands into the basic 
  moves you know.
 
  ## Template
  Use a JSON array like [move1, move2, move3] for the response.
  Respond only with the moves, without any additional explanations.
  """);

var prompt = """  
  Complex command: 
  "There is a tree directly in front of the car. Avoid it and then 
  come back to the original path."  
  """;

AgentResponse result = await agent.RunAsync(prompt);
Console.WriteLine(result.Text);
