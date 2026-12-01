# Class-Based AI Skills With Dependency Injection

Robby's inline skills work well while each procedure stays small. As maintenance grows, keeping instructions, resources, and scripts together becomes useful. We also want a skill to use application services without constructing those services itself.

This sample packages a maintenance procedure as `MaintenanceSkill : AgentClassSkill<MaintenanceSkill>`. Dependency injection (DI) supplies a service to its resource and script methods. We still have one `RobotCarAgent`, not a new agent for each maintenance check.

## What This Sample Adds

| Aspect | Inline skills | This class-based skill |
|---|---|---|
| Definition | `AgentInlineSkill` with delegates | Derive from `AgentClassSkill<MaintenanceSkill>` |
| Resource registration | Add resource delegates | Apply `[AgentSkillResource]` to a method |
| Script registration | Add script delegates | Apply `[AgentSkillScript]` to methods |
| Application dependency | Captured or passed to delegates | Resolved from the host's `IServiceProvider` |
| Tool execution | `run_skill_script` | The same `run_skill_script` tool |

- Choose a class when instructions and related members benefit from one reusable C# type.
- Choose DI when those members need services managed by the application.
- Otherwise, start with the smaller [inline example](../AgentWithAISkills/README.md). DI is not exclusive to class-based skills; combining them here keeps the progression focused.

## Follow The Dependencies

Think of a maintenance workshop:

- The procedure card (`MaintenanceSkill`) describes which checks to perform.
- The workshop counter (the DI container) supplies the registered maintenance service.
- The technician (`MaintenanceService`) follows the existing checks instead of inventing another simulation.

```text
Program.cs
  ├─ registers MaintenanceService in the DI container
  ├─ registers MaintenanceSkill with AgentSkillsProvider
  └─ passes services: serviceProvider to ChatClientAgent
                   │
             RobotCarAgent
                   │
     load_skill → read_skill_resource → run_skill_script
                   │                         │
          inspection-checklist       requested check
                   └───────────┬─────────────┘
                       IServiceProvider
                               │
                      MaintenanceService
                               │
                    shared MaintenanceTools
```

**Figure 15.3 Class-Based Skill Dependencies** shows how the host supplies a service to both resource reads and script execution.

First, the agent discovers the skill's name and description. Loading it reveals the instructions and member metadata. When the agent requests the checklist or a check, Agent Framework invokes the attributed method and supplies the service provider from the host.

## Requirements

The project targets **.NET 10** and pins Agent Framework **1.27.0**. Its NuGet dependencies are already declared in the project file:

```powershell
dotnet add package Microsoft.Agents.AI.OpenAI --version 1.27.0
dotnet add package Microsoft.Extensions.Configuration.UserSecrets --version 10.0.13
dotnet add package Microsoft.Extensions.DependencyInjection --version 10.0.13
```

Run those commands only when recreating the project. The existing project also references `00.Shared\AITools\AITools.csproj`.

Code paths: `/AgentWithClassSkills/Program.cs`, `/AgentWithClassSkills/MaintenanceSkill.cs`, and `/AgentWithClassSkills/MaintenanceService.cs`.

## Register The Service And Supply It To The Agent

`Program.cs` is the composition root, the place where application dependencies are assembled. The important wiring is:

**Listing 15.3 Supplying Host Services To A Class-Based Skill**

```csharp
// Configuration and chat-client creation omitted for brevity.
var services = new ServiceCollection();
services.AddSingleton<MaintenanceService>();                    // ❶
using var serviceProvider = services.BuildServiceProvider();

using var skillsProvider = new AgentSkillsProvider(
  [new MaintenanceSkill()], new AgentSkillsProviderOptions     // ❷
  {
    DisableLoadSkillApproval = true,
    DisableReadSkillResourceApproval = true,
    DisableRunSkillScriptApproval = true
  });

var agent = new ChatClientAgent(chatClient, new ChatClientAgentOptions
{
  ChatOptions = new ChatOptions { MaxOutputTokens = 1200 },
  AIContextProviders = [skillsProvider]
}, services: serviceProvider);                                 // ❸
```

- ❶ Register a singleton service for this small, stateless console sample.
- ❷ Register the class-based skill; its attributes identify resources and scripts.
- ❸ Pass the container to the agent so its default function-invocation layer can supply services during tool calls.

The runnable `Program.cs` adds PACT instructions, tool logging, a session, and a two-minute cancellation timeout. The application owns and disposes the container. We do not register an extra function-invocation middleware layer.

`MaintenanceSkill` takes `IServiceProvider` as a method parameter and calls `GetRequiredService<MaintenanceService>()`. This is runtime parameter injection: **the model does not provide `IServiceProvider` as an argument**. It selects a skill resource or script; the framework supplies the host dependency. The class itself does not need constructor injection for this pattern.

`MaintenanceService` is deliberately a small adapter. The shared `MaintenanceTools` class has static methods, so the adapter makes those existing checks available through DI without changing shared code or duplicating its mocks. A real application can put hardware or API integration behind an application service; this sample stays with the book's existing tools.

## Read A Resource On Demand

The `inspection-checklist` resource is a method, not a stored Markdown string. Each `read_skill_resource` call resolves the maintenance service and generates the checklist, including the current UTC time. Loading the skill lists the resource but does not execute it.

Two reads can therefore return different generation timestamps. This is **dynamic resource generation**, not automatic updates, background polling, or conversation memory. The checklist contains guidance; reading it does not run either maintenance check.

The skill's scripts call `CheckBatteryHealthAsync()` and `CheckTirePressureAsync()` on the same injected service. Those methods forward to the shared tools and return their strings unchanged. Battery health is not the current battery charge level, and a returned mock reading does not establish that Robby is safe to drive.

## Run The Sample

From the repository root, configure the shared user secrets if they are not already present:

```powershell
dotnet user-secrets set "OpenAI:ModelId" "<your-tool-capable-model>" --project .\15.AISkills\AgentWithClassSkills
dotnet user-secrets set "OpenAI:ApiKey" "<your-api-key>" --project .\15.AISkills\AgentWithClassSkills
dotnet run --project .\15.AISkills\AgentWithClassSkills
```

The project uses the same `UserSecretsId` as the other chapter examples. Running the console application makes paid model requests; the shared maintenance operations are local mocks.

**Code output:** illustrative, abbreviated output; argument JSON and mock-tool status messages are omitted here. Actual call order and readings depend on the model and the shared random mocks.

```text
One class-based skill; a DI-provided maintenance service; shared mock checks only.
USER: Please check Robby's battery health and tire pressure, and summarize the readings. Do not perform repairs.
[TOOL] load_skill ...
[TOOL] read_skill_resource ...
[RESULT] # Robby's inspection checklist
Generated at: 2026-06-15T10:20:30.1234567+00:00
...
[TOOL] run_skill_script ...
[RESULT] Battery health is at 72%.
[TOOL] run_skill_script ...
[RESULT] Tire pressure is 32 PSI.
ASSISTANT: Robby's simulated readings are 72% battery health and 32 PSI tire pressure. No repairs were performed.
```

The logger prints the actual generic tool calls and their results, but suppresses the full loaded instructions to keep the trace readable. It does not claim that every completed invocation succeeded: returned `Error:` messages remain visible.

---
**IMPORTANT** The sample disables all three skill-tool approvals only for trusted local instructions and shared mock checks. DI is dependency wiring, not authorization or a sandbox, and a prompt's read-before-run instruction is not an enforced permission boundary. Continue with [human approval](../AgentWithSkillApproval/README.md) before connecting consequential actions.
---

## Troubleshooting

| Symptom | Check |
|---|---|
| Missing API key or model | Set both user-secret keys for this project or another project sharing its secrets ID. |
| Service resolution fails | Register `MaintenanceService` and pass the same provider through `services:` to `ChatClientAgent`. |
| A check is not requested | Inspect the tool trace and use a tool-capable model; tool selection remains model-driven. |
| Execution is canceled | The console run has a two-minute timeout; cancellation does not roll back completed operations. |

## EXERCISE

Add a `CheckMotors` script to the class, delegating through `MaintenanceService` to the existing `MaintenanceTools.CheckMotorsAsync()`. Update the skill instructions and request that check explicitly. Bonus: ask for the checklist twice and compare its generation timestamps without running any checks.

## Summary

- A class-based skill groups its frontmatter, instructions, resources, and scripts in one C# type.
- Attributes register resource and script methods without manual delegate lists.
- The model still uses the generic skill tools rather than calling each C# method directly.
- Resource methods execute on demand, so their content can reflect current application data.
- The host injects `IServiceProvider`; it is not a model-supplied business argument.
- A DI service can reuse existing shared tools without introducing new simulations.
- Class-based authoring and DI do not replace authorization, approval, or outcome verification.

## Official References

- [Agent skills documentation](https://learn.microsoft.com/agent-framework/agents/skills)
- [Class-based skills sample, 1.27.0](https://github.com/microsoft/agent-framework/blob/dotnet-1.27.0/dotnet/samples/02-agents/AgentSkills/Agent_Step03_ClassBasedSkills/Program.cs)
- [Skills with DI sample, 1.27.0](https://github.com/microsoft/agent-framework/blob/dotnet-1.27.0/dotnet/samples/02-agents/AgentSkills/Agent_Step05_SkillsWithDI/Program.cs)
