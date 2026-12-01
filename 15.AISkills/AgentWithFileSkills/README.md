# Giving Robby a Portable Skill

Robby can read maintenance notes, but a long base prompt is an awkward place for every reporting procedure and reference. This sample moves that guidance into a portable `SKILL.md` package, then loads supporting information only when a request needs it.

This is the first Chapter 15 section: **portable skills and on-demand resources together**. There is one agent, not a workflow or handoff, and no scripts or hardware operations are configured.

## What the files teach

```text
skills\maintenance-report\
  SKILL.md
  references\
    battery-checks.md
    sensor-checks.md
  assets\
    report-template.md
```

- `SKILL.md` contains YAML `name` and `description`, followed by the reporting procedure. The description explains **when** to use it; the body explains **how**.
- `references` contains supporting guidance. Battery reports should not require the sensor reference, and vice versa.
- `assets` contains the output template, read when preparing a report.
- `MaintenanceReportSkills.cs` registers the folder with `AgentSkillsProvider`. No script runner is needed for instructions and resources.
- `Program.cs` registers that provider through `AIContextProviders` and prints tool calls without embedding the handbook in the base prompt.

The project copies the complete skill folder to build and publish output. `AppContext.BaseDirectory` makes discovery independent of the shell's working directory. Resource identifiers in the skill use portable forward-slash names, exactly as advertised by the provider.

## Follow the disclosure sequence

```text
Advertise name + description
          |
       load_skill
          |
Read relevant reference + report template
          |
Generate report from supplied observations
```

The initial context advertises the skill's name and description, not the full procedure or reference contents. `load_skill` retrieves the procedure; `read_skill_resource` retrieves individual references and the template. These are separate model decisions, visible in the trace.

The sample runs three prompts with **a fresh session for each**:

1. Battery notes: preserve the supplied 35% charge and intact-case observation, while acknowledging unmeasured battery health.
2. Sensor notes: preserve the dusty-lens observation and acknowledge the missing temperature reading and calibration date.
3. A definition of *maintenance*: answer directly without activating the reporting procedure.

The descriptions guide selection; they do not guarantee it. Inspect both the calls made and unnecessary reads. This sample does not claim a measured token saving.

> **Note:** In Agent Framework 1.26.0, the provider advertises all three generic skill tools, including `run_skill_script`. This package contains no scripts and supplies no runner. A generic tool name does not imply that an executable operation exists.

## Run

Requires .NET 10, Agent Framework **1.26.0**, and a tool-capable OpenAI model. From the repository root:

```powershell
dotnet user-secrets set "OpenAI:ModelId" "<your-model>" --project .\15.AISkills\AgentWithFileSkills
dotnet user-secrets set "OpenAI:ApiKey" "<your-api-key>" --project .\15.AISkills\AgentWithFileSkills
dotnet run --project .\15.AISkills\AgentWithFileSkills
```

The project shares the book's `UserSecretsId`, so existing configuration can be reused. Running the sample makes model API calls and incurs usage charges. Each prompt has a two-minute cancellation timeout and a per-response output-token cap.

An **illustrative**, not recorded, battery trace is:

```text
[TOOL] load_skill {"skillName":"maintenance-report"}
[TOOL] read_skill_resource {"skillName":"maintenance-report","resourceName":"references/battery-checks.md"}
[TOOL] read_skill_resource {"skillName":"maintenance-report","resourceName":"assets/report-template.md"}
ASSISTANT: ... Findings ... Missing information ... Next checks ...
```

Resource-read order and final wording can vary. The sensor prompt should use the sensor reference instead; the definition prompt should produce no skill calls.

## Skill, tool, or workflow?

| Concept | Responsibility in this example |
| --- | --- |
| Skill | Reusable procedure for writing a report |
| Tool | An operation that loads the procedure or reads a resource |
| Reference | Supporting information selected by the procedure |
| Workflow | Not used; would explicitly orchestrate execution |

Start with a file-based skill when the new capability is reusable guidance. Move to the existing `AgentWithAISkills` example when the procedure needs typed C# operations.

> **Important:** Only these checked-in, trusted local instructions and resources bypass approval. Loading content can influence the model; read-only does not mean trustworthy. This sample is neither an authorization system nor a sandbox.

## Exercise

Add a tire-inspection reference and extend the skill's selection instructions. Confirm that a battery-only request still avoids loading the new reference, and that a definition request still avoids loading the skill.

## References

- [Agent Skills in Agent Framework](https://learn.microsoft.com/agent-framework/agents/skills?pivots=programming-language-csharp)
- [Agent Skills specification](https://agentskills.io/specification)
- [Released provider implementation](https://github.com/microsoft/agent-framework/blob/dotnet-1.26.0/dotnet/src/Microsoft.Agents.AI/Skills/AgentSkillsProvider.cs)
