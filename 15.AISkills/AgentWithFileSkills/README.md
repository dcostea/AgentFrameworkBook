# A file-based maintenance inspection skill

[Program.cs](Program.cs) uses the same agent instructions and prompt as [AgentWithClassSkills](../AgentWithClassSkills/README.md). [MaintenanceSkillsSource.cs](MaintenanceSkillsSource.cs) uses `AgentFileSkillsSource` to read [SKILL.md](skills/maintenance-inspection/SKILL.md) and find the [inspection checklist](skills/maintenance-inspection/references/inspection-checklist.md).

The skill's `scripts/` folder contains [CheckBatteryHealth.cs](skills/maintenance-inspection/scripts/CheckBatteryHealth.cs) and [CheckTirePressure.cs](skills/maintenance-inspection/scripts/CheckTirePressure.cs). Both call the existing `MaintenanceTools` mocks from the shared [`AITools` project](../../00.Shared/AITools/AITools.csproj).

The project compiles these files into the host application. `MaintenanceSkillsSource` registers their methods as delegates on the resulting `AgentInlineSkill`. When the agent requests `run_skill_script`, the provider calls the registered delegate in-process. It doesn't discover or execute the `.cs` files at runtime, so no script runner is needed.

## Run

From the repository root, using the [chapter settings](../README.md#requirements-and-run-commands):

```powershell
dotnet run --project .\15.AISkills\AgentWithFileSkills
```

The shared [agent function-call middleware](../AgentWithInlineSkills/AgentFunctionCallings.cs) prints each `[TOOL]` line before the tool executes, while the request is still running. Look for `load_skill`, `read_skill_resource`, and two `run_skill_script` calls. The script IDs are `CheckBatteryHealth` and `CheckTirePressure`. The mock `MAINTENANCE: CHECKING` lines show which checks ran; the assistant should summarize their simulated percentage and PSI.

MSBuild copies the skill's Markdown files beside the executable. `Program.cs` uses that location regardless of the shell's working directory. The C# files stay in the source tree; the executable uses the compiled methods.

**Exercise:** Run the [class-based sample](../AgentWithClassSkills/README.md) with the same prompt. Compare the checks and units, not the numbers: the mocks generate a new reading on each run.
