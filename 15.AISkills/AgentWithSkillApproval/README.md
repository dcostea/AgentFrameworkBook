# Approving a skill's firmware update

Robby can discover a maintenance procedure without permission to execute it. This sample separates those two decisions: one `RobotCarAgent` loads a trusted inline skill and reads its checklist automatically, but the operator must approve the actual firmware script call.

The operation is **only a simulation**. `FirmwareSkills.cs` binds `UpdateFirmware` directly to the existing `AITools.MaintenanceTools.UpdateFirmwareAsync` method. That shared mock prints `MAINTENANCE: UPDATING firmware...`, waits 2.5 seconds, and returns `Firmware has been updated to the latest version.` No command in this sample calls hardware, downloads firmware, or runs a shell script.

## From function approval to skill approval

Chapter 6's `06.Tools\AgentWithFunctionApproval` introduces approval-required functions. Here the same request/response flow protects the skills provider's generic `run_skill_script` tool. Its JSON arguments identify the operation inside the skill: `skillName` is `firmware-update`, and `scriptName` is `UpdateFirmware`.

The earlier `AgentWithAISkills` and [AgentWithClassSkills](../AgentWithClassSkills/README.md) samples disable the provider's three approval requirements for trusted mock convenience. This fourth section keeps **all three requirements enabled**, using the defaults:

| Provider tool | This sample's policy |
| --- | --- |
| `load_skill` | Automatically approve reads from this trusted inline source |
| `read_skill_resource` | Automatically approve reads from this trusted inline source |
| `run_skill_script` | Return a pending `ToolApprovalRequestContent` for the operator |

The policy is registered explicitly in `Program.cs`:

```csharp
.UseToolApproval(new ToolApprovalAgentOptions
{
  AutoApprovalRules = [AgentSkillsProvider.ReadOnlyToolsAutoApprovalRule],
  MaxAutoApprovalIterations = 8
})
```

Think of the checklist as a maintenance manual, not the ignition key. Loading instructions and reading a resource provide context; neither grants permission to execute the operation.

## Follow the flow

1. The provider advertises the `firmware-update` skill and its description.
2. The model calls `load_skill`, then reads the trusted `update-checklist` resource. The read-only rule handles those approvals.
3. The model requests `run_skill_script`. The host prints the **actual** pending tool name and JSON arguments, including `skillName` and `scriptName`.
4. The console accepts only `Y` or `y`. `N`, an empty line, EOF, `yes`, whitespace, and every other value reject the call. The original user prompt requesting an update is **not approval**.
5. Each decision becomes `request.CreateResponse(approved)` inside a user `ChatMessage`. The agent resumes with the **same session**. The loop handles every pending request and checks the next response for more.
6. A rejection should end with `NOT_UPDATED`, without retrying or claiming success. After an approved script actually returns, the model should report `UPDATED` and the confirmed result.

The human loop is deliberately visible in `Program.cs`, not hidden behind a service or another agent. It stops after three approval rounds instead of continuing a consent/retry loop indefinitely. The middleware's eight-iteration cap also bounds each chain of automatic read approvals; reaching that cap can surface a read approval for the operator. Pending calls left when the application stops are not executed. These round limits do not impose a wall-clock timeout or undo an operation already invoked.

`AllowMultipleToolCalls = false` asks the model for one tool call at a time; it is not an authorization rule. The loop still handles all approval requests returned in a response.

## Actual execution, not requested execution

The console reports a completed-update counter before the run, before every human decision, and at exit. It starts at zero on every fresh run.

The invocation middleware increments the counter **after** `await next(...)` returns the shared mock's known success value for `run_skill_script`. It does not count model-generated tool requests, skill loads, resource reads, or rejected calls. Provider lookups can return `Error:` strings without throwing, so a completed generic tool call alone is not counted as a successful firmware update. Script results and read lookup errors are printed explicitly.

This is a completion counter for this one trusted, single-script sample, not a general audit subsystem. The shared mock's maintenance line and the host's `[SCRIPT RESULT]` / `[EXECUTED]` lines are execution evidence; the assistant's prose is not.

## Files and public surface

- `15.AISkills\AgentWithSkillApproval\AgentWithSkillApproval.csproj`
- `15.AISkills\AgentWithSkillApproval\Program.cs`
- `15.AISkills\AgentWithSkillApproval\FirmwareSkills.cs`
- `15.AISkills\AgentWithSkillApproval\README.md`

`SkillApproval.FirmwareSkills.CreateProvider()` returns an `AgentSkillsProvider` with its default approvals intact. Creating the provider requires no credentials, makes no model calls, and does not execute the firmware update. The console's completion counter is local to `Program.cs`; it is not provider/session state.

## Setup and run

Requires **.NET 10**, a tool-capable OpenAI model, and an OpenAI API key. The Agent Framework .NET baseline is **1.26.0** (`Microsoft.Agents.AI.OpenAI`); `Microsoft.Extensions.Configuration.UserSecrets` is pinned to **10.0.13**. The project references `00.Shared\AITools\AITools.csproj` and needs no Workflows package.

Run these PowerShell commands from the repository root:

```powershell
dotnet user-secrets set "OpenAI:ModelId" "<your-model>" --project .\15.AISkills\AgentWithSkillApproval\AgentWithSkillApproval.csproj
dotnet user-secrets set "OpenAI:ApiKey" "<your-api-key>" --project .\15.AISkills\AgentWithSkillApproval\AgentWithSkillApproval.csproj
dotnet build .\15.AISkills\AgentWithSkillApproval\AgentWithSkillApproval.csproj
dotnet run --project .\15.AISkills\AgentWithSkillApproval\AgentWithSkillApproval.csproj
```

The shared `UserSecretsId` is `03178d60-8dbc-4f22-89c5-60d2cd1718b8`. If the book's `OpenAI:ModelId` and `OpenAI:ApiKey` values are already configured under that ID, skip the two setup commands. Setting them here updates the same secret store used by the other book samples. The application checks for missing values before creating the client.

**A live run incurs OpenAI API usage**, including skill discovery, reads, and the response after a rejection. A rejected update prevents the mock operation, not the model calls. Building the project does not call a model.

### First run: reject with N

Wait for the pending script call, then enter `N`. The completed-update counter should remain zero; the shared mock's `MAINTENANCE: UPDATING firmware...` line and `[EXECUTED]` line should not appear. The model is instructed to acknowledge rejection and stop. If it requests approval again instead, reject again; the application bounds the loop.

Illustrative excerpt, **not a recorded live model run**:

```text
[PENDING] run_skill_script {"skillName":"firmware-update","scriptName":"UpdateFirmware","arguments":{}}
Completed firmware updates before this decision: 0
Approve this tool call? (Y/N): N
APPROVAL: Rejected
ASSISTANT: NOT_UPDATED. The firmware update was rejected.
Completed firmware updates at exit: 0
```

### Fresh run: approve with Y

Run the application again to start a new agent session and reset the counter. Verify the displayed tool and arguments, then enter `Y`. After the shared mock's delay, its actual result should appear, followed by a completed-update count of one. There is no command-line flag that automatically approves execution, and this answer does not establish an "always approve" rule.

Illustrative excerpt, **not a recorded live model run**:

```text
[PENDING] run_skill_script {"skillName":"firmware-update","scriptName":"UpdateFirmware","arguments":{}}
Completed firmware updates before this decision: 0
Approve this tool call? (Y/N): Y
APPROVAL: Approved
[TOOL] run_skill_script {"skillName":"firmware-update","scriptName":"UpdateFirmware","arguments":{}}
[05:51:00:000] MAINTENANCE: UPDATING firmware...
[SCRIPT RESULT] Firmware has been updated to the latest version.
[EXECUTED] Completed firmware updates: 1
ASSISTANT: UPDATED. Firmware has been updated to the latest version.
Completed firmware updates at exit: 1
```

All output examples above are illustrative, not measured results. Argument formatting, timestamps, assistant text, and model call order can vary. An approved request is not proof of success; check the actual script result.

## Trust and limitations

- Auto-approval is appropriate here because the skill and read-only checklist are trusted source code included with the example. Untrusted skill instructions and resources can carry prompt injection; reads are not inherently harmless.
- The read-only rule matches tool names. Do not register unrelated tools named `load_skill` or `read_skill_resource` and assume they remain protected.
- Skill descriptions, instructions, checklist ordering, and output keywords **do not enforce authorization**. The approval-required tool plus the host's explicit decision gates this agent's invocation path. Directly calling a shared method outside that path is not protected.
- Progressive disclosure is not access control: the provider can address a configured script even if the model skips loading the skill first. The runtime approval boundary still applies.
- The typed script executes in the application's process. This sample is **not a sandbox, a deterministic safety system, or production firmware management**. Real device control needs independent authorization, validation, and operational safeguards.

## Exercise

Add a second read-only resource describing the simulated firmware version and mention it in the procedure. Confirm that both reads are approved automatically, then reject `UpdateFirmware` and verify that the completed-update count stays at zero. Do not broaden the policy to approve scripts.

## Official sources

- [Agent Skills: tool approval and code-defined skills](https://learn.microsoft.com/agent-framework/agents/skills?pivots=programming-language-csharp#tool-approval)
- [Function tool approval](https://learn.microsoft.com/agent-framework/agents/tools/tool-approval?pivots=programming-language-csharp)
- [AgentSkillsProvider, release dotnet-1.26.0](https://github.com/microsoft/agent-framework/blob/dotnet-1.26.0/dotnet/src/Microsoft.Agents.AI/Skills/AgentSkillsProvider.cs)
- [AgentInlineSkill, release dotnet-1.26.0](https://github.com/microsoft/agent-framework/blob/dotnet-1.26.0/dotnet/src/Microsoft.Agents.AI/Skills/Programmatic/AgentInlineSkill.cs)
- [ToolApprovalAgentOptions, release dotnet-1.26.0](https://github.com/microsoft/agent-framework/blob/dotnet-1.26.0/dotnet/src/Microsoft.Agents.AI/Harness/ToolApproval/ToolApprovalAgentOptions.cs)
