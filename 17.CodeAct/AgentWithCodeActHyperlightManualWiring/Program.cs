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

options.Tools =
[
  AIFunctionFactory.Create(MaintenanceTools.CheckMotorsAsync, name: "check_motors"),
  AIFunctionFactory.Create(MaintenanceTools.CheckTirePressureAsync, name: "check_tire_pressure"),
  AIFunctionFactory.Create(MaintenanceTools.CheckBatteryHealthAsync, name: "check_battery_health")
];
using var executeCode = new HyperlightExecuteCodeFunction(options);

var instructions = """
  You are Robby's maintenance reporter.
  Write one Python program and call execute_code to collect the requested maintenance checks.
  Use synchronous call_tool(...), not await or asyncio.run. Import only json.
  Call each requested tool once and preserve its returned text without inventing readings or pass/fail thresholds.
  End the program with print(json.dumps(...)) of the observations.
  Report the printed JSON, followed by a short summary grounded only in those results.
  """;

// Without a context provider, register the function and append its runtime guidance explicitly.
var agent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
  Name = "MaintenanceAgent",
  ChatOptions = new ChatOptions
  {
    MaxOutputTokens = 4096,
    Instructions = instructions + "\n\n" + executeCode.BuildInstructions(toolsVisibleToModel: false),
    Tools = [executeCode]
  }
});

var prompt = """
  # MISSION REPORT: Pre-mission Maintenance

  Check Robby's motors, tire pressure, and battery health once each.
  Collect the returned observations in one JSON report using the keys motors, tire_pressure, and battery_health.
  Report only the checks; do not calibrate sensors, update firmware, or move the car.
  """;
Console.WriteLine($"USER: {prompt}");

var response = await agent.RunAsync(prompt);
Console.WriteLine($"ASSISTANT: {response.Text}");
