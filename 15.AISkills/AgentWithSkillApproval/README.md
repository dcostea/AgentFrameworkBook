# Approving a skill load and a script call

“Back up 2 meters” requests a move; it doesn’t authorize it. [Chapter 6](../../06.Tools/AgentWithFunctionApproval/Program.cs) put approval on the `backward` function itself. This sample separates two decisions: may Robby read the `motors` instructions, and may it run the proposed `backward` script?

## Run

From the repository root, using the [chapter settings](../README.md#requirements-and-run-commands):

```powershell
dotnet run --project .\15.AISkills\AgentWithSkillApproval
```

Inspect each `[PENDING]` line before answering. The first prompt is for `load_skill` (`motors`). If approved, the next prompt is for `run_skill_script` (`motors`, `backward`, 2 meters).

| Answers | Expected result |
| --- | --- |
| `N` | The host reports the rejected load and does not offer a script approval. |
| `Y`, then `N` | Robby loads the skill, but no `MOTORS: Backward:` line appears. |
| `Y`, then `Y` | The motor mock prints `MOTORS: Backward: 2m`. No physical car moves. |

`approvalSteps` lists the two calls in order: load the skill, then run the script. For each step, the loop checks the pending call, asks the operator, and sends the decision back in the **same session**. Only `Y` or `y` approves a call, and that approval applies only to that call.

The [provider options](../README.md#choosing-which-skill-calls-need-approval) require approval for loading and running. The host enforces the order: it stops on an out-of-order request and ends the approval flow after a rejection or the script decision.

[Figure 15.4: Approving a skill load and its follow-up calls](../figures/CH15_07.svg) also shows how a later resource read can have its own approval. This sample follows only the script branch: `motors` has no resource, and resource-read approval is disabled.

**Exercise:** Run with `N`, then run again with `Y` followed by `N`. Which approval prompt appears only on the second run? Verify that neither run prints a motor movement.
