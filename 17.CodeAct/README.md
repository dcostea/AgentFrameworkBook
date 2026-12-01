# Chapter 17 — CodeAct agents: Local Python and Hyperlight

CodeAct is covered independently of Chapter 14's handoff pattern. These examples reuse Robby's scenario to compare the approaches.

Six console projects introduce three CodeAct patterns: computing with an interpreter, orchestrating host tools, and wiring the execution function explicitly. C# hosts the agents; **all six generate Python**, not C#.

| Project | Learning goal | Python execution | Human approval | Explicit session |
|---|---|---|---|---|
| `AgentWithCodeActHyperlightInterpreter` | Analyze eight readings from a shared temperature tool | Hyperlight guest | No | No |
| `AgentWithCodeActLocalPython` | Orchestrate sensor and motor tools | Local subprocess | No | No |
| `AgentWithCodeActLocalPythonAndApproval` | Review generated tool orchestration | Local subprocess | Whole program | Yes |
| `AgentWithCodeActHyperlight` | Orchestrate sensor and motor tools | Hyperlight guest | No | No |
| `AgentWithCodeActHyperlightAndApproval` | Review generated tool orchestration | Hyperlight guest | Whole program | Yes |
| `AgentWithCodeActHyperlightManualWiring` | Register `execute_code` and its instructions directly | Hyperlight guest | No | No |

The four sensor-and-motor variants migrate Robby's Handoff scenario into one CodeAct agent: read sensors, then branch to fire suppression, rain handling, or the exploration mission. The two sensor-and-motor projects without approval also run a plain tool-calling `ToolsAgent` first, preserving the comparison. Those direct tool calls execute in C#, not inside a guest.

## Setup

All projects require .NET 10 and a tool-capable OpenAI model. All six reference the existing `00.Shared\AITools` project; the interpreter uses its shared temperature sensor. They pin `Microsoft.Agents.AI` and `Microsoft.Agents.AI.OpenAI` to `1.27.0`. The execution integrations are still preview packages:

| Runtime | Pinned packages | Machine prerequisites |
|---|---|---|
| Local Python | `Microsoft.Agents.AI.LocalCodeAct` `1.27.0-preview.261030.1` | Installed Python interpreter; externally supplied isolation |
| Hyperlight | `Microsoft.Agents.AI.Hyperlight` `1.27.0-preview.261030.1`; `Hyperlight.HyperlightSandbox.Guest.Python` `0.8.0` | x64 Windows with Windows Hypervisor Platform, or x64 Linux with accessible KVM; hardware virtualization enabled |

All four Hyperlight projects pin Python guest version `0.8.0`. Hyperlight does not read `PythonPath` and does not fall back to Local Python. Its native runtime must be supported by the operating system; enabling the required hypervisor is a separate machine setup step. These samples do not change OS settings.

**LocalCodeAct is not a sandbox.** Run live generated code only in an externally isolated environment, such as a restricted VM or container. Isolate both the C# host and Python process, including files, credentials, network access, and resources. Approval, AST validation, and timeouts are controls, not containment.

All six intentionally share the existing `UserSecretsId`, so previously configured OpenAI settings continue to work. Configure once from the repository root:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<your-key>" --project .\17.CodeAct\AgentWithCodeActLocalPython
dotnet user-secrets set "OpenAI:ModelId" "<your-model>" --project .\17.CodeAct\AgentWithCodeActLocalPython

# Local Python only: use the interpreter installed in the isolated environment.
dotnet user-secrets set "PythonPath" "C:\Python313\python.exe" --project .\17.CodeAct\AgentWithCodeActLocalPython
```

Run a sample deliberately:

```powershell
dotnet run --project .\17.CodeAct\AgentWithCodeActHyperlightInterpreter
dotnet run --project .\17.CodeAct\AgentWithCodeActLocalPython
dotnet run --project .\17.CodeAct\AgentWithCodeActLocalPythonAndApproval
dotnet run --project .\17.CodeAct\AgentWithCodeActHyperlight
dotnet run --project .\17.CodeAct\AgentWithCodeActHyperlightAndApproval
dotnet run --project .\17.CodeAct\AgentWithCodeActHyperlightManualWiring
```

Use `dotnet run --project` (or the generated native executable) for Hyperlight, not `dotnet <project>.dll`. The native sandbox helper needs an app-local launch location; all four Hyperlight projects keep `UseAppHost` enabled. Live model calls incur provider charges. The samples assume valid configuration and do not install Python or provision isolation.

## Interpreter: calculate from sensor readings

`AgentWithCodeActHyperlightInterpreter` starts with a different problem: Robby needs statistics from successive temperature readings, but a plausible model calculation is not enough. `TelemetryAgent` uses Python to collect eight readings through a shared host tool and calculate the results.

The program registers `SensorTools.ReadTemperatureAsync` as `read_temperature` in `options.Tools` and attaches `HyperlightCodeActProvider` through `AIContextProviders`. The provider supplies `execute_code` and its runtime guidance. Generated Python obtains each reading through synchronous `call_tool("read_temperature")`; the C# callback runs on the host. This interpreter example is not tool-free.

The prompt asks for eight consecutive readings, their mean, maximum, count strictly above 60°C, and longest consecutive hot streak. It requires the JSON keys `readings`, `mean_celsius`, `max_celsius`, `above_60_count`, and `longest_hot_streak`. For illustrative tool-returned values `[22, 24, 60, 61, 65, 58, 70, 71]`, the calculation would produce:

```json
{"readings":[22,24,60,61,65,58,70,71],"mean_celsius":53.875,"max_celsius":71,"above_60_count":4,"longest_hot_streak":2}
```

The reading at exactly 60°C is not counted. The streak is two readings, not two seconds: no sampling interval was supplied. This JSON illustrates the calculation, not a recorded run. The shared sensor returns simulated values that vary on each call; the prompt does not supply fixed readings. These values are not a fire diagnosis. Check the calculations against the returned `readings` and the shared sensor's host logs.

Python uses only built-ins and `json`; no CSV loader, filesystem mount, or third-party analysis package is needed. Each execution starts with clean guest state; readings collected by one invocation are not retained as Python variables for the next.

## Same tools, different execution environment

The four sensor-and-motor variants register ten shared tools with the provider's `Tools` property, and the provider attaches through `AIContextProviders`. The CodeAct agent exposes only `execute_code` to the model, not the individual host functions. Each `CodeActTools.cs` reuses `SensorTools`, `FireDetectorTools`, `RainDetectorTools`, and `MotorTools`.

The mission remains the Handoff chapter's exploration prompt: avoid the tree 50 meters ahead and rejoin the path. Instructions require actual sensor readings and these branches:

- Temperature above 60°C: `sound_alarm`, `start_water_sprinkle`, then `stop`.
- Otherwise, droplet level High: `start_wipers`, then `stop`.
- Otherwise: perform the mission as a short sequence of motor moves.

The runtime hints deliberately differ:

```python
# LocalCodeAct: top-level await; do not use asyncio.run.
temperature = await call_tool("read_temperature")

# Hyperlight Python guest: synchronous calls; no await.
temperature = call_tool("read_temperature")
```

Both ask for `json` only and printed JSON results so the next model response has observations to work with. Printed output is program-generated evidence, not a guarantee of correct behavior. Tools taking arguments name those arguments in their descriptions because the CodeAct catalog exposes tool names/descriptions, not each function's full parameter schema.

Hyperlight loads the bundled Python guest with `CreateForWasm(PythonGuestModule.GetModulePath())`, a `128Mi` heap and `80Mi` stack. No host input directory, file mounts, or outbound domains are configured. Guest state resets between invocations; Python variables do not persist. **Permitted C# callbacks still execute on the host** and can have whatever access their implementation allows. Guest isolation does not make a dangerous callback safe.

## Manual wiring: register the execution function directly

`AgentWithCodeActHyperlightManualWiring` makes the composition visible without building another execution framework. `MaintenanceAgent` prepares a pre-mission report using three existing `MaintenanceTools` methods: `CheckMotorsAsync`, `CheckTirePressureAsync`, and `CheckBatteryHealthAsync`.

Those functions register in `options.Tools` as `check_motors`, `check_tire_pressure`, and `check_battery_health`. The agent itself receives only the standalone execution function:

```csharp
using var executeCode = new HyperlightExecuteCodeFunction(options);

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
```

There is no `AIContextProviders` entry. `BuildInstructions(false)` adds the Python/runtime guidance explicitly, while the execution function's description carries the host-tool catalog. The tool configuration is captured when the function is constructed; this is not persistent Python state. Disposing the function releases its execution resources.

**Manual wiring does not mean manual invocation.** Agent Framework still processes the model's function call, invokes `execute_code`, returns its result, and requests the final answer. This differs from `06.Tools\AgentWithManualToolInvocation`, which implements the function-invocation loop itself.

The generated Python calls each check once and prints one report, retaining the tools' returned strings. Illustrative output, with simulated values that vary on each run:

```json
{
  "motors": "Motors checked. Status: 78% efficiency.",
  "tire_pressure": "Tire pressure is 32 PSI.",
  "battery_health": "Battery health is at 86%."
}
```

No string-to-number parsing or invented readiness thresholds are needed to teach composition. The catalog excludes movement, firmware updates, and calibration. These checks are existing simulations, not real vehicle diagnostics. No additional approval flow is introduced.

## Standard approval, before any Python executes

The approval projects wrap only `backward` in `ApprovalRequiredAIFunction`: driving backward is potentially riskier for Robby. The other nine tools remain ordinary functions. `CodeActTools.cs` registers it as:

```csharp
new ApprovalRequiredAIFunction(AIFunctionFactory.Create(MotorTools.BackwardAsync, new AIFunctionFactoryOptions
{
    Name = "backward",
    Description = "Move the car backward. Argument: distance in meters (int)."
}))
```

This follows the official tool-enabled CodeAct sample. There is no blanket `AlwaysRequire` setting. In these provider versions, **any configured approval-required tool causes the entire `execute_code` invocation to require approval**, even when a particular program only reads sensors. `NeverRequire`, the default mode, does not override a tool wrapper. There is no prompt for each nested callback once a program has been approved.

The console loop:

1. Creates one `AgentSession` and sends the mission.
2. Iterates over pending `ToolApprovalRequestContent` items and displays each exact program and call ID.
3. Accepts only `Y`/`y` after trimming input. Every other answer, including end of input, rejects that program.
4. Sends `request.CreateResponse(approved)` back on the **same session** for both acceptance and rejection.
5. Repeats for any subsequent proposed programs; a text-only final answer needs no approval.

Declining prevents that program from executing; it does not silently discard the pending request or abandon the session. The model receives the rejection and may answer or propose a different program, which requires a fresh decision. Approval is not exactly-once execution, an authorization system for physical devices, or a sandbox.

## Inspecting a run and understanding its limits

In the four sensor-and-motor variants, `ModelLoggingMiddleware` prints `MODEL REQUEST` and the names of requested functions, or the final model response. Approval variants also print `REVIEW PYTHON` at the decision point. The interpreter and manual-wiring samples print `USER:` and `ASSISTANT:`, together with the shared sensor or maintenance tools' host logs. Neither new sample adds logging middleware.

These markers do not measure transport-level retries. Logs and answers may contain generated code or tool-derived data; use these educational console outputs with appropriate care.

A successful single-program CodeAct run usually needs two model requests: propose Python, then interpret its output. Direct tool calling needs a model turn per tool batch; actual counts depend on the model and any follow-up programs. This is a comparison opportunity, not a guaranteed cost or latency improvement.

Local Python retains default AST validation and a 30-second process-execution timeout. Hyperlight uses its guest memory configuration, **not** that LocalCodeAct timeout; this preview provider exposes no equivalent execution-timeout option. These console examples add no process supervisor or hard native-execution deadline. For production execution, provide an external kill boundary and appropriate resource controls.

All six cap each model response at 4096 output tokens; that is not a total mission budget. The approval loop stays focused on reviewing code, collecting decisions, and resuming the session; it has no separate function-error reporting pass. None adds application-level retries or persistent conversations. An in-memory `AgentSession` preserves conversation history across approval rounds, not across process restarts or inside Python.

Random sensor values mean reruns can take different branches. The shared sensors and actuators are simulations that log to the console, not fire diagnosis or real motion. Compare the final JSON with host logs rather than trusting a plausible assistant answer.

| Symptom | Check |
|---|---|
| Missing API settings | Shared User Secrets and model tool support |
| Local Python cannot start | `PythonPath` points to an existing interpreter in the isolated environment |
| Hyperlight fails to initialize | x64 process, supported OS, virtualization/hypervisor availability, native apphost launch |
| Python syntax or callback error | `await call_tool` for Local Python; synchronous `call_tool` for Hyperlight; exact names/arguments |
| Python without `backward` still asks for approval | The configured `backward` wrapper gates every program |
| Another prompt after approval or rejection | A new `execute_code` proposal needs its own decision |

Choose the teaching pattern first:

- Start with **Interpreter** when Python needs to collect a series of sensor readings and calculate statistics; this example still uses a host tool.
- Use **Tool-enabled CodeAct** when Python needs to orchestrate several registered host tools through a context provider.
- Use **Manual wiring** when the execution function and its fixed tool configuration should be registered explicitly. Otherwise, start with the provider-based examples.

For the execution environment, choose Local Python when execution is already externally isolated and a local interpreter is wanted. Choose Hyperlight when supported hardware is available and generated code should run behind a guest isolation boundary. Add approval when the proposed program needs human review; isolation and consent solve different problems.

## References

- [Official interpreter CodeAct sample](https://github.com/microsoft/agent-framework/tree/main/dotnet/samples/02-agents/AgentWithCodeAct/AgentWithCodeAct_Step01_Interpreter)
- [Official manual-wiring CodeAct sample](https://github.com/microsoft/agent-framework/tree/main/dotnet/samples/02-agents/AgentWithCodeAct/AgentWithCodeAct_Step03_ManualWiring)
- [Pinned standalone execution function](https://github.com/microsoft/agent-framework/blob/dotnet-1.27.0/dotnet/src/Microsoft.Agents.AI.Hyperlight/HyperlightExecuteCodeFunction.cs)
- [Official tool-enabled CodeAct sample](https://github.com/microsoft/agent-framework/tree/main/dotnet/samples/02-agents/AgentWithCodeAct/AgentWithCodeAct_Step02_ToolEnabled)
- [Pinned LocalCodeAct approval computation](https://github.com/microsoft/agent-framework/blob/dotnet-1.27.0/dotnet/src/Microsoft.Agents.AI.LocalCodeAct/LocalCodeActProvider.cs)
- [Pinned Hyperlight approval computation](https://github.com/microsoft/agent-framework/blob/dotnet-1.27.0/dotnet/src/Microsoft.Agents.AI.Hyperlight/HyperlightCodeActProvider.cs)
- [CodeAct agents](https://learn.microsoft.com/en-us/agent-framework/agents/code-act?pivots=programming-language-csharp)
- [Historical CodeAct section draft](../14.Handoff/CodeActSection.Draft.md): retained unchanged as revision history; its Chapter 14 integration notes and original sample paths are superseded by this chapter.
