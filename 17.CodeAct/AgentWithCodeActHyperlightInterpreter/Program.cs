using AITools;
using HyperlightSandbox.Guest.Python;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hyperlight;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using System.Runtime.InteropServices;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
var apiKey = configuration["OpenAI:ApiKey"]!;
var model = configuration["OpenAI:ModelId"]!;

// Guard against unsupported platforms, since Hyperlight requires a supported hypervisor.
if (RuntimeInformation.ProcessArchitecture != Architecture.X64
  || !(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()))
  throw new PlatformNotSupportedException("This Hyperlight sample requires x64 Windows or Linux with a supported hypervisor.");

using IChatClient chatClient = new OpenAIClient(apiKey)
  .GetChatClient(model)
  .AsIChatClient();

// Configure the Hyperlight CodeAct provider to run Python in a guest WASM module.
var options = HyperlightCodeActProviderOptions.CreateForWasm(PythonGuestModule.GetModulePath());
options.HeapSize = "128Mi";
options.StackSize = "80Mi";

// The sandboxed Python reaches the shared sensor through call_tool("read_temperature").
options.Tools = [AIFunctionFactory.Create(SensorTools.ReadTemperatureAsync, "read_temperature")];

// Create the Hyperlight CodeAct provider that will run Python code in a sandboxed environment.
using var codeActProvider = new HyperlightCodeActProvider(options);

// Create an agent that uses the Hyperlight CodeAct provider to run Python code in a sandboxed environment.
var agent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "TelemetryAgent",
  ChatOptions = new ChatOptions
  {
    MaxOutputTokens = 4096,
    Instructions = """
      You are Robby's telemetry analyst.
      Write Python and call execute_code to calculate results; do not guess or calculate them in prose.
      Use only Python built-ins and json. End the program with print(json.dumps(...)).
      Get every temperature by calling read_temperature from the Python code; never invent readings.
      Report the printed JSON, followed by a short explanation grounded only in those results.
      A hot streak is a count of consecutive readings, not a duration or a fire diagnosis.
      """
  },
  AIContextProviders = [codeActProvider]
});

var prompt = """
  # MISSION REPORT: Temperature Review

  Take 8 consecutive temperature readings in Celsius from Robby's sensor.
  Calculate the mean, maximum, number of readings strictly above 60 degrees,
  and longest consecutive sequence of readings strictly above 60 degrees.
  Use the JSON keys readings, mean_celsius, max_celsius, above_60_count, and longest_hot_streak.
  """;
Console.WriteLine($"USER: {prompt}");

var response = await agent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");
