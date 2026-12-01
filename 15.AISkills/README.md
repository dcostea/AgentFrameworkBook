# Chapter 15 — Giving Robby Reusable AI Skills

Robby already has tools and can hand work to specialist agents. Sometimes the next capability needs neither another agent nor another graph: it needs a reusable procedure that the current agent can discover and follow.

An **Agent Skill** packages a description of when to use a capability, instructions for carrying it out, and optional resources or executable operations. An `AgentSkillsProvider` exposes those capabilities through the agent's context. A skill does not create another agent, transfer its session, or enforce a workflow by itself.

## This chapter covers

1. Portable file-based skills and on-demand references/templates.
2. Skill instructions connected to typed C# actions.
3. Class-based skills with dependency injection and dynamic resources.
4. Requiring human approval before a skill action executes.

## The four sections

| Section | Project | Main question |
| --- | --- | --- |
| 15.1 | [AgentWithFileSkills](AgentWithFileSkills/README.md) | How do we package guidance without putting every procedure and reference in the base prompt? |
| 15.2 | [AgentWithAISkills](AgentWithAISkills/README.md) | How does a skill use existing tools to do work? |
| 15.3 | [AgentWithClassSkills](AgentWithClassSkills/README.md) | How do we package a skill as a C# class and connect it to application services? |
| 15.4 | [AgentWithSkillApproval](AgentWithSkillApproval/README.md) | What prevents a proposed action from executing before an explicit decision? |

Each section has a separate runnable console project. Evaluation techniques remain in Chapter 11; the closing exercise applies them to skills.

### 15.1 Portable Skills And On-Demand Resources

Start with `AgentWithFileSkills`. Robby turns supplied battery or sensor observations into a maintenance report. One `SKILL.md` contains the procedure, two references provide component-specific guidance, and an asset provides the report template.

Only the name and description are advertised initially. The model loads the procedure with `load_skill` and reads individual supporting files with `read_skill_resource`. A battery report should not need the sensor reference; a definition of *maintenance* should not need the skill at all. Separate sessions make those differences easier to observe.

Think of the package as Robby's maintenance handbook:

- The index entry (**name and description**) identifies the relevant procedure.
- The procedure page (**skill body**) explains the steps.
- The reference appendix (**resources**) supplies details when needed.
- The service action (**script**) performs work only if the application has configured it.

The first sample deliberately stops before that last step: no scripts or runner are configured.

### 15.2 Skills Connected To Actions

Continue with the existing `AgentWithAISkills` sample. One `RobotCarAgent` selects fire-response, rain-response, and movement skills while reusing the book's existing `SensorTools`, `FireDetectorTools`, `RainDetectorTools`, and `MotorTools`.

These executable skills use `AgentInlineSkill`. Their scripts are registered C# delegates, not generated code or shell commands. The `run_skill_script` tool forwards typed arguments to the chosen operation. Ordinary sensor tools remain directly available because the agent needs observations before choosing a skill.

> **Important:** Progressive disclosure is not authorization. The generic script tool can address a configured operation even without a prior `load_skill` call. The existing sample deliberately bypasses approvals only for its trusted local mock operations; its prompt priorities are not deterministic safety controls.

### 15.3 Class-Based Skills And Dependency Injection

`AgentWithClassSkills` moves a maintenance procedure into `MaintenanceSkill : AgentClassSkill<MaintenanceSkill>`. Attributes identify its resource and script methods. Both receive an `IServiceProvider` supplied by the host and resolve a registered `MaintenanceService`.

The service generates an inspection checklist on demand, then delegates battery-health and tire-pressure checks to the existing shared `MaintenanceTools`. Its checklist timestamp shows when a resource was generated, not when the skill was registered. The framework supplies the service provider; it is not an argument the model invents or sends.

This is another way to author a skill, not a different execution model: discovery, `load_skill`, `read_skill_resource`, and `run_skill_script` still work as before. The service is a stateless adapter over trusted mocks, not a new simulation or a place to store conversation state.

### 15.4 Human Approval For Skill Actions

`AgentWithSkillApproval` proposes a firmware update using the existing mock `MaintenanceTools.UpdateFirmwareAsync`. The provider's default approvals stay enabled. `AgentSkillsProvider.ReadOnlyToolsAutoApprovalRule` automatically permits trusted instruction/resource reads, while executing the update still requires an explicit decision.

The console shows the requested function and its arguments. Only `Y` approves; other input rejects. The application creates a structured approval response and continues the **same session**. A model's request to run an operation is not evidence that the operation ran, so execution is traced separately.

> **Important:** The firmware operation is a shared book simulation, not a real device update. Approval is demonstrated on a registered, trusted delegate. It does not sandbox code or make untrusted skill content safe.

## Skill, Tool, Or Orchestration?

| Need | Start with |
| --- | --- |
| Reusable instructions with supporting files | File-based skill |
| A callable operation with a defined input schema | Tool or a skill's registered script |
| Several procedures within one agent and session | Multiple skills |
| Explicit agent-to-agent transfer | Handoff |
| Deterministic execution structure and application state | Workflow |
| Permission for a proposed action | Runtime approval/application policy |

Choose skills when the main variation is **how the current agent performs a task**. Otherwise, keep a simple tool for a single operation, or use the earlier orchestration patterns when multiple agents or explicit execution structure are the actual requirement.

In Agent Framework **1.27.0**, the provider advertises all three generic skill tools even when a package has no scripts. Available operations still depend on the configured skills; tool advertisement alone does not create an implementation.

## Requirements And Run Commands

The projects target **.NET 10** and use Agent Framework **1.27.0**. They share the book's user-secrets identifier and the `OpenAI:ModelId` / `OpenAI:ApiKey` settings. The console examples need a tool-capable OpenAI model. No package upgrade or separate skill scripting runtime is required.

From the repository root:

```powershell
dotnet user-secrets set "OpenAI:ModelId" "<your-model>" --project .\15.AISkills\AgentWithFileSkills
dotnet user-secrets set "OpenAI:ApiKey" "<your-api-key>" --project .\15.AISkills\AgentWithFileSkills

dotnet run --project .\15.AISkills\AgentWithFileSkills
dotnet run --project .\15.AISkills\AgentWithAISkills
dotnet run --project .\15.AISkills\AgentWithClassSkills
dotnet run --project .\15.AISkills\AgentWithSkillApproval
```

These commands make model API calls and incur usage charges. Read each project's README for its trace, configuration, and exercise. Do not commit credentials or put them in skill files.

### Troubleshooting

| Symptom | Check |
| --- | --- |
| Missing `OpenAI:ModelId` or `OpenAI:ApiKey` | Configure user secrets for a Chapter 15 project. |
| File skill is not discovered | Build the project and verify its `skills` folder was copied beside the application. |
| Unexpected or missing skill calls | Inspect discovery descriptions and actual tool traces; rerun with a fresh session. |
| Firmware update does not execute | Inspect the pending approval and enter `Y` only when deliberately approving it. |

## Exercise

Add two prompts to `AgentWithFileSkills`: a maintenance-report request and a similar-looking request that should not load the skill. Run each in a fresh session and compare actual tool calls/results with the final answer. Apply [Chapter 11's evaluation techniques](../11.ObservabilityAndEvaluations/Evaluators) to keep skill activation and answer quality as separate checks.

## Summary

- Skills package procedures for an existing agent rather than creating additional agents.
- Discovery descriptions determine when a procedure is likely to be selected.
- Resources are read separately from the skill body and can be selected by relevance.
- File packages are portable content; executable bindings and host approval remain application responsibilities.
- Inline skill scripts can reuse existing typed C# tools without introducing a shell runtime.
- Class-based skills group attributed members, while dependency injection connects dynamic resources and scripts to host-provided services.
- Actual tool invocations and their returned results distinguish intended behavior from completed work.
- Human approval is a structured runtime decision, not an instruction that the model approves for itself.

## Sources

- [Official Agent Skills documentation](https://learn.microsoft.com/agent-framework/agents/skills?pivots=programming-language-csharp)
- [Released .NET skills implementation](https://github.com/microsoft/agent-framework/tree/dotnet-1.27.0/dotnet/src/Microsoft.Agents.AI/Skills)
- [Agent Skills specification](https://agentskills.io/specification)
- [Authoring best practices](https://agentskills.io/skill-creation/best-practices)
- [Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)
