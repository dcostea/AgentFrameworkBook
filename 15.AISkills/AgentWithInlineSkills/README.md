# One agent, three turns

Does “why did you stop?” need a sensor reading? Does “go forward another 2 meters”? [Program.cs](Program.cs) sends both questions after the tree mission, using the **same `AgentSession`**. Compare this with the [single-mission example](../HandoffMigratedToSkills/README.md).

`Program.cs` defines three `AgentInlineSkill` instances and registers one `AgentSkillsProvider` through `AIContextProviders`. The agent reads the shared sensors directly and uses those readings to choose a skill. The skill instructions say what to do next. The detector scripts reuse `FireDetectorTools` and `RainDetectorTools`; `movement-rules` holds the driving details for the shared `MotorTools` methods.

| Turn | What to look for |
| --- | --- |
| Avoid the tree | Fresh temperature and droplet readings. Above 60°C, fire takes priority. Otherwise High droplets mean rain. A detector response ends in a stop; a clear route means carrying out the detour and then stopping. |
| Explain the last motor action | An answer grounded in turn 1, with no new sensor readings or actions printed. |
| Go forward another 2 meters | Both sensors are read again. Only this turn's readings decide whether Robby moves or responds to a hazard. |

## Run

From the repository root, using the [chapter settings](../README.md#requirements-and-run-commands):

```powershell
dotnet run --project .\15.AISkills\AgentWithInlineSkills
```

The shared tools print their own readings and actions. A `SENSORS:` line comes from a direct tool: Robby doesn't need a skill to read the temperature. `[SKILL LOADED] movement` means the provider returned the movement instructions; it doesn't mean a motor ran. `MOTORS: Stop` comes from the motor mock itself. At 60°C/High expect wipers and a stop; above 60°C with High droplets expect the alarm, sprinkler, and a stop, without wipers. Both routes can end with the same motor line. For a detour, reconstruct the path from the printed distances and turns; there is no position sensor.

**Exercise: Count skill loads by turn.** Count the `[SKILL LOADED]` lines under each `[TURN n]` heading, including repeat loads of the same skill. Can Robby explain its last stop without loading anything? Does it load `movement` again for the new trip? Compare two runs rather than assuming a fixed count.

The load audit is optional; skills work without it. As in Chapter 10, [Program.cs](Program.cs) registers a named agent function-call middleware method: `.Use(AgentFunctionCallings.AuditAgentSkillLoadCalls)`. The method in [AgentFunctionCallings.cs](AgentFunctionCallings.cs) awaits `next` and logs only `AgentSkillsProvider.LoadSkillToolName` (`load_skill`). In the pinned version, the provider returns an `Error:` string for an unknown skill; that gets a failure line, not a load. A successful call prints the requested `skillName`, not the instructions. Reading `movement-rules` or running `Stop` adds no load line.

These are local mocks. Loading a skill exposes instructions; it does not authorize real motor operations or enforce the routing rules.
