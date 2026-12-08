# A class-based maintenance skill

[MaintenanceSkill.cs](MaintenanceSkill.cs) defines one skill, `maintenance-inspection`. Its constructor registers method references in `Resources` and `Scripts`; it doesn't call them. Reading `references/inspection-checklist.md` invokes `GetInspectionChecklist` without taking a measurement. The UTC timestamp belongs to the checklist, not to a reading. Running either script calls the corresponding [maintenance mock](../../00.Shared/AITools/MaintenanceTools.cs) directly. The resource and script IDs match the [file-based version](../AgentWithFileSkills/README.md), even though the class supplies its checklist without reading from disk.

[Program.cs](Program.cs) registers `MaintenanceSkill` with `AgentSkillsProvider` and attaches the provider to `RobotCarAgent` through `AIContextProviders`. The skill's instructions, resource, and scripts all live in one C# class. No `SKILL.md` or `skills` directory is needed.

## Run

From the repository root, using the [chapter settings](../README.md#requirements-and-run-commands):

```powershell
dotnet run --project .\15.AISkills\AgentWithClassSkills
```

The prompt asks for battery health and tire pressure. Compare the two `MAINTENANCE: CHECKING` lines with the percentage and PSI in the assistant's summary. Approval is bypassed for these trusted local mocks, not as a general policy for device access.

**Exercise:** Change the prompt to ask only for tire pressure. Check that the console shows a tire-pressure check but no battery-health check.
