# Same mission, different orchestration

Compare this app with [`14.Handoff\HandoffOrchestration\Program.cs`](../../14.Handoff/HandoffOrchestration/Program.cs), the **single-mission** example. Robby gets the same exploration prompt, reads the same sensors, and uses the same routing rules and ten specialist actions. Here the instructions name skills to load rather than agents to hand off to.

| Chapter 14 | What the port does instead |
| --- | --- |
| `EnvironmentAgent` starts with the weather tools and the first-matching rule. | `RobotCarAgent` starts with the same sensor tools and uses the same rule to choose its first skill. |
| An allowed handoff transfers control to `FireDetectorAgent` or `RainDetectorAgent`. | The **same** agent loads `fire-detector` or `rain-detector`. Each exposes the corresponding detector's methods as skill scripts. |
| Both detector agents can hand off only to `MotorsAgent`. Environment can also hand off directly to motors. | Each detector skill tells Robby to load `motors` to stop. When `motors` is the first skill loaded, Robby carries out the mission instead. |
| A handoff changes the active participant and its tools. | A skill load returns instructions and script descriptions. It neither transfers control nor restricts the next `load_skill` or `run_skill_script` call to a graph edge. |

[Program.cs](Program.cs) defines the three `AgentInlineSkill` instances and registers one `AgentSkillsProvider` through `AIContextProviders`. Robby reads the sensors directly, then uses `load_skill` to load the instructions for the skill it chooses. Even the distinction between a registered tool and a permitted move survives: the original tool set includes `backward`, but the motor instructions do not permit it.

Compare [the handoff graph (Figure 15.5)](../figures/handoff-mission.png) with [the skills version (Figure 15.6)](../figures/CH15_03.svg). In the recorded fire run (67°C, Low droplets), the mocks printed an alarm, a sprinkler start, and a stop. `Program.cs` registers `SoundAlarm` and `StartWaterSprinkle` on `fire-detector`, but `Stop` on `motors`. The console confirms which mocks ran, not when their instructions were loaded.

## Run and compare

From the repository root, with .NET 11 and the chapter's [shared OpenAI settings](../README.md#requirements-and-run-commands):

```powershell
dotnet run --project .\15.AISkills\HandoffMigratedToSkills
```

There are no command-line options. The shared tools print their own readings and actions; skill loads are not logged. Compare the `SENSORS` lines with the actions that follow. Each run incurs model usage.

| Readings | Expected console output |
| --- | --- |
| Above 60°C, any droplet level | `FIRE DETECTOR` prints the alarm and sprinkler actions, followed by one `MOTORS: Stop`; no wipers or detour. |
| At or below 60°C, High | `RAIN DETECTOR` prints the wiper action with level `High`, followed by one `MOTORS: Stop`; no fire actions or detour. |
| At or below 60°C, not High | `MOTORS` prints the distances and turns; no detector actions. Reconstruct the path before accepting a claim that Robby returned to the original line. |

In one no-argument run, the readings were 39°C and `None`. The motor actions were: forward 40 m, left 90°, forward 5 m, right 90°, forward 20 m, right 90°, forward 5 m, left 90°. On paper that ends 60 m ahead on the original line, facing the original direction. The motor instructions do not require an extra `Stop` after a direct mission.

The shared mocks report simulated calls, not a cleared hazard or verified physical position. Approval is disabled only for this local simulation. For turn boundaries, discussion, and fresh readings on a subsequent mission, use the [multi-turn inline sample](../AgentWithInlineSkills/README.md).
