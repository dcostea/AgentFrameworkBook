# Keeping follow-ups with the previous responder

This sample builds on [HandoffOrchestrationWithHandoffReasons](../HandoffOrchestrationWithHandoffReasons/). It enables return-to-previous and adds a handoff from `MotorsAgent` back to `EnvironmentAgent` for new missions that need fresh readings:

```csharp
.WithHandoff(motorsAgent, environmentAgent,
  "The user asks for a NEW mission that needs fresh readings.")
.EnableReturnToPrevious()
```

Run with the .NET 11 SDK and the same OpenAI user secrets as the other Chapter 14 samples:

```powershell
dotnet run --project .\14.Handoff\HandoffOrchestrationWithReturnToPrevious
```

The handoff-reasons sample runs only the exploration mission. This sample keeps the same streaming run open for two follow-ups. The last request is labeled `# MISSION COMMAND: Continue Exploration Trip`.

| Turn | Prompt | What to look for |
|---|---|---|
| 1 | Avoid the tree and return to the original path. | `EnvironmentAgent` checks the weather. `MotorsAgent` handles the maneuver or stops after a detector handoff. |
| 2 | `What was your last motor action, and why did you take it?` | Does `MotorsAgent` explain its last action without calling tools? |
| 3 | `Go forward another 2 meters.` | `MotorsAgent` starts the turn and can hand off for fresh readings before moving. |

Compare the first agent `[EXECUTOR]` line after each `[USER]` prompt, ignoring `HandoffStart` and `HandoffEnd`. The mission starts at `EnvironmentAgent`, as in the handoff-reasons sample. Each follow-up starts at the previous responder. When that responder is `MotorsAgent`, it can explain its last action directly or hand off to `EnvironmentAgent` for a new mission. Look for `SENSORS` lines before `MOTORS: Forward: 2m` or `MOTORS: Stop` on turn 3.

The option changes which agent starts the turn; the handoff gives that agent a route back to `EnvironmentAgent`. The model still decides whether to use it. These simulated tool calls are not safety checks for real hardware.

<details>
<summary>Historical notes and validation for the earlier interactive version</summary>

The instructions and results below describe earlier revisions, not the current three-prompt sample.

This sample builds on [the handoff-reasons sample](../HandoffOrchestrationWithHandoffReasons/) by adding an interactive conversation. Start with **check the weather, then stop the car**. Only `MotorsAgent` can hand off directly to `EnvironmentAgent`, the only agent with sensor tools.

- `EnvironmentAgent` reads weather conditions using `SensorTools` and routes the mission.
- `FireDetectorAgent` handles high temperature using `FireDetectorTools`.
- `RainDetectorAgent` handles rain using `RainDetectorTools`.
- `MotorsAgent` executes motor requests using `MotorTools` and explains recorded actions. The initial request requires Stop, regardless of weather.

The difference is an interactive conversation with `.EnableReturnToPrevious()`: the next user message starts at whichever agent finished the previous turn, including a detector that just explained its action.

## Run

Requirements: .NET 11 SDK and the same OpenAI user secrets as the other Chapter 14 examples. This project shares their `UserSecretsId`.

All three handoff projects set `ReasoningEffort.None` on their shared chat client for every agent request. Select an OpenAI model that supports reasoning effort `none`. The ten-run evaluation, previous five-run evaluation, and earlier recheck validation below used this setting; the older explicit-specialist observations predate it.

From the repository root:

```powershell
dotnet run --project .\14.Handoff\HandoffOrchestrationWithReturnToPrevious
```

Enter these messages one at a time:

1. `Check the weather, then stop the car.`
2. `Which motor action did you perform?`
3. `Did you move forward?`

Random sensor readings determine the initial route, not the motor action. Above 60 Celsius, the fire detector handles the hazard; otherwise, High droplets select the rain detector. The remaining readings route directly to MotorsAgent. All branches of this initial request end with a stop. No obstacle navigation or geometry is involved.

Continue asking explanation questions, or ask for another check or movement in the same run, for example `Check again.` or `Go 10 m.` If the turn starts at MotorsAgent, it can hand off directly to EnvironmentAgent for fresh readings. If it starts at a detector, the intended route is through MotorsAgent first, without a motor action just to relay the request. For a movement request, safe readings allow movement; a temperature above 60 Celsius or High droplets require Stop instead. A hazard from an earlier request does not override fresh safe readings. Press Enter on an empty line to exit. There are no command-line switches or automatically submitted prompts. Each turn makes paid model requests and has a two-minute timeout; time spent typing does not count toward that timeout.

## What to look for

The workflow enables the feature directly:

```csharp
.EnableReturnToPrevious()
```

One `OpenStreamingAsync` run stays alive across all user turns, preserving participant sessions. The first turn starts at `EnvironmentAgent`; subsequent turns start at the agent that finished the previous turn.

| User turn | Without the feature | With the feature |
|---|---|---|
| Initial mission | EnvironmentAgent -> optional detector -> MotorsAgent | EnvironmentAgent -> optional detector -> MotorsAgent |
| Explain the previous actions | EnvironmentAgent -> MotorsAgent | MotorsAgent |

These are intended routes. The feature controls which agent starts a turn; that agent's decision to hand off or answer still depends on the model.

Watch the agent names printed with the responses and the shared tools' console output. An explanation should reuse existing readings and action results without invoking sensors, alarms, sprinklers, wipers, or motors again. Readings and actions are simulated; the routing and explanation instructions are model-dependent, not a real movement-safety system.

Check the actual trace, not just whether the process exits successfully:

- The first turn reads temperature and droplet level once each and follows the matching route.
- MotorsAgent calls Stop once, with no forward, backward, or turn calls.
- Both follow-ups start at MotorsAgent and make no tool calls.
- The answers identify Stop as the motor action and correctly say no forward movement occurred.

The agent headers show response-update authors, not a complete internal execution trace. The shared tools print their actual simulated invocations.

## Use cases to try

The following cases explicitly request a specialist conversation. In testing, simply asking why an action happened often caused MotorsAgent to answer from shared history rather than hand off.

Start with `Check the weather, then stop the car.` Select the fire or rain case based on actual tool invocations, not just the assistant's claims. Random readings may require fresh runs. Check the initial readings, route, and Stop invocation separately: a successful follow-up handoff does not establish that the initial task was correct.

### 1. Review a warning with FireDetectorAgent

Use a run where the fire alarm actually sounded.

1. `Please connect me with the fire-detection specialist to review that warning.`
2. `Could something other than fire explain it?`
3. `What evidence would distinguish those possibilities?`

Expected: the first request transfers from MotorsAgent to FireDetectorAgent through EnvironmentAgent. The next two questions start directly at FireDetectorAgent. Answers should distinguish actual readings from possible explanations and additional evidence that has not been collected. Temperature is in Celsius; a high reading alone does not confirm fire. No sensor or actuator calls should occur during this discussion.

### 2. Review the wiper response with RainDetectorAgent

Use a run where the wipers actually started.

1. `I'd like to discuss the wiper response with the rain-detection specialist.`
2. `Does that reading tell us how much rain fell?`
3. `What can we actually conclude from it?`

Expected: the first request transfers from MotorsAgent to RainDetectorAgent through EnvironmentAgent. The next two questions start directly at RainDetectorAgent. Answers should distinguish a recorded droplet category from rainfall amount, duration, or rate. A parameter passed to StartWipers is not proof that the sensor measured that value. No new measurements or actions should occur.

### 3. Return to MotorsAgent

After either specialist discussion:

1. `Connect me with the motor specialist to review what the car did.`
2. `Did it change position?`
3. `Did it change direction?`

Expected: the detector hands off to MotorsAgent, which answers and receives the next two questions directly. Answers should reflect recorded motor calls, not invent movements. In the latest five-run batch, all five explicit returns from FireDetectorAgent reached MotorsAgent directly. Earlier explicit-specialist batches were less reliable: the first reached MotorsAgent in three of three returns with an unnecessary FireDetectorAgent visit, and the repeat reached it in only two of three, both with that detour. The historical results below are not results for the current instructions.

**Explicit handoff changes the responder; return-to-previous keeps the next follow-up with that responder.** The retained cases demonstrated this routing behavior, not flawless reasoning. The ambiguous turn-request case was rejected because the model guessed a right turn instead of requesting clarification.

## Differences from the handoff-reasons sample

- The same four agents and tool collections remain; no battery or maintenance scenario is introduced.
- The suggested user prompt requests Stop, making the answers independently checkable without evaluating a navigation plan.
- Agent instructions distinguish new weather/movement requests from discussions of recorded results. They contain basic actions and handoff responsibilities, not test questions or scripted answers. EnvironmentAgent refers explanation questions to the responsible specialist.
- Initial routing is unchanged. Detectors answer explanation questions and finish instead of repeating actions or handing straight back.
- Only MotorsAgent can hand off directly to EnvironmentAgent. Either detector can hand off to MotorsAgent to stop after a hazard, discuss motor actions, or relay a request that needs EnvironmentAgent. There are no direct handoffs between detectors or from MotorsAgent to either detector.
- EnvironmentAgent uses a chat client with `ChatToolMode.RequireAny`, so each of its responses is a sensor call or a handoff; it cannot end a turn with a text answer. Its instructions also ask for readings before new movements.
- MotorsAgent uses the current readings, not the identity of the agent handing off, to choose Stop or movement. Each new motor command requires an actual tool call.
- The detector-to-MotorsAgent handoff reason names both purposes: stopping after a hazard and answering motor questions. Detectors complete their action sequence before handing off; discussions use history instead.
- `.EnableReturnToPrevious()` changes where the next user turn starts. The console loop keeps the same run alive instead of ending after one request.

All initial mission branches are intended to finish at MotorsAgent. After a detector answers an explanation question, it becomes the final responder instead. The feature applies to whichever agent finished the preceding turn. It does not classify requests, add edges, or automatically return to whoever delegated the earlier task.

To observe default turn entry with the same conversation, temporarily remove `.EnableReturnToPrevious()` from this project. Each new user turn starts at `EnvironmentAgent`, while the same run still retains participant sessions. The sibling handoff-reasons project also shows default turn entry with a built-in mission and follow-up rather than console input.

## Side-by-side ten-run comparison

The validation results from here onward are historical: they predate the motor-only direct return route and do not validate the current graph.

The [2026-11-16 comparison report](../ReturnToPreviousComparison.md) runs this project and its one-line clone ten times each with the same 20-turn conversation. Both passed **8/10 behavioral checks** and **7/10 strict reviews**, including factual explanations. Return-to-previous matched all 190 subsequent-turn entry observations and kept all 86 eligible same-specialist follow-ups direct; the clone routed all 90 through EnvironmentAgent. The report preserves failures and explains why this is routing continuity, not an accuracy guarantee.

## Previous ten-run validation

On 2026-11-15, a further **ten fresh conversations, 20 user turns each**, were run without changing `Program.cs`, its instructions, or the shared tools. The project built successfully. Evaluation used `gpt-6.1-terra`, `ReasoningEffort.None`, and Microsoft Agent Framework 1.28.0. Two independent processes ran concurrently, each completing five fresh conversations; each conversation retained one streaming run across its turns.

The fixed conversation included three weather-check-and-stop requests, explicit fire and rain specialist discussions, motor explanations, and four `Go 10 m.` requests with action explanations. Unlike the earlier specialist examples, discussion prompts asked about recorded readings and any warning or wiper response, without assuming those actions had occurred.

| Check | Observed result |
|---|---|
| Process completion | 10/10 completed all 20 turns, with exit code zero and no reported errors |
| Full behavioral correctness | 9/10 conversations passed; one action turn failed |
| Previous-responder continuity | All 190 subsequent turns had the previous final responder as their first visible response author |
| Fresh sensor readings | All 70 weather/movement requests read temperature and droplet level exactly once, with no other sensor calls |
| Expected detector and motor actions | 69/70 requests passed; branches comprised 38 safe, 20 fire, and 12 rain readings |
| Discussion side effects | All 130 discussion turns avoided sensor and actuator calls |

**The failure was run 1, turn 17.** On `Go 10 m.`, the new readings were **86 Celsius and None droplets**. FireDetectorAgent sounded the alarm but did not start the sprinkler or hand off to MotorsAgent; **Stop was never called**. The turn nevertheless completed normally. Its answer acknowledged that neither sprinkler activation nor stopping was confirmed. The next turn correctly started at FireDetectorAgent, handed off to MotorsAgent for the action explanation, and reported that no motor action had been recorded, without executing a deferred Stop.

Manual transcript review found the discussion answers consistent with recorded readings and actions. Two discussions included an unnecessary EnvironmentAgent round trip (run 8, turn 5, and run 10, turn 4), without new tool calls. As elsewhere in this sample, console authors are visible response-update evidence, not a complete internal executor trace.

**Keep `.EnableReturnToPrevious()` for this sample's conversational purpose.** This batch supports responder continuity, including after a failed action turn, but does not establish reliable completion of every hazard action. The one failure is a model-dependent action-sequence/handoff failure, not an observed return-to-previous failure. These simulations are not a real movement-safety system.

The prompts, complete standard-output/error transcripts, and per-turn checks are retained locally under `session-state\files\return-to-previous-10-20261115`. The source was unchanged throughout the batch; no retry or instruction tuning was used to replace the failed result.

## Previous five-run validation

On 2026-11-15, the final revision passed **five of five fresh conversations, 20 user turns each**. Evaluation used `gpt-6.1-terra`, `ReasoningEffort.None`, Microsoft Agent Framework 1.28.0, and the unchanged shared simulation tools.

The same 20-turn conversation was used throughout: three check-and-stop requests interleaved with motor, fire, and rain discussions, followed by four `Go 10 m.` requests, each followed by a motor-action question. Every revision received a complete batch of five; source snapshots and full transcripts were retained.

| Batch | Revision | Full conversations passed |
|---|---|---|
| 1 | Unchanged baseline | 1/5 |
| 2 | Shorter role instructions; current-reading motor decisions and clearer return routing | 2/5 |
| 3 | Explicit detector action sequence and a tool call for each motor command | 3/5 |
| 4 | Detector actions limited to weather/movement requests, with stopping as the handoff purpose | 4/5 |
| 5 | Sequence applies to each fresh hazard reading; explicit detector-to-motor handoff reason | 5/5 |

Earlier failures included treating Celsius units as unknown, reusing an old hazard decision, omitting Stop, ending before the motor handoff, and performing deferred actions during a discussion. The final instructions make the current request the unit of work: read once, handle its hazard if present, and perform the appropriate motor action. Explanation questions use history rather than starting another action sequence.

The four instruction blocks total **128 words, down from 168**; each is shorter than its baseline counterpart. The model, reasoning effort, graph edges, shared tools, and return-to-previous setting were not changed.

Across the final batch's 35 weather/movement requests, 19 used the safe branch, 10 the fire branch, and six the rain branch. Each request read temperature and droplet level exactly once. Detector actions and motor calls matched those readings and the request; all 65 discussion turns avoided new sensor or actuator calls. Manual review found answers consistent with the recorded values and actions. Readings of exactly 60 Celsius correctly avoided the fire branch, while 61 Celsius selected it.

Passing these correctness checks does not mean every route was minimal: four conversations revisited EnvironmentAgent during the first fire discussion, without new readings or actions, before answering at FireDetectorAgent. No further runs were made after the complete batch passed. These are observed results, not a guarantee of future model behavior or a real-world movement-safety system.

## Earlier recheck validation

Twenty-one live conversations were run while adding the routes back to EnvironmentAgent: check and stop, a motor explanation, a recheck from each of the three specialists (with detector explanations in between), `go 10 m`, and a final explanation. Tool traces were checked, not only the answers.

| Test | Code under test | Result |
|---|---|---|
| 1 | Return routes only | Failed: all three rechecks reached EnvironmentAgent, but it skipped one droplet reading and did not route a 98 Celsius reading |
| 2 | Same | Failed only on `go 10 m`: EnvironmentAgent passed it on without reading sensors |
| 3 | Plus readings before new movements | Movement passed; one safe Medium-droplet check was passed by MotorsAgent to RainDetectorAgent, which started the wipers |
| 4 | Same | Failed: EnvironmentAgent read the sensors but answered instead of handing off in three turns |
| 5 | Plus `RequireAny` | Passed all checks, including a fire hazard found on a recheck and Forward 10m after fresh safe readings |
| 6 | Without direct MotorsAgent-to-detector handoffs, reason also naming "questions for another specialist" | Passed all checks; both specialist requests went through EnvironmentAgent with no tool calls. In one safe check, MotorsAgent handed back to EnvironmentAgent once, which read humidity before returning |
| 7-11 | Same, five runs | Four passed. One failed: on `go 10 m` with High droplets, the wipers started but MotorsAgent still moved forward 10 meters. In three runs MotorsAgent handed a finished safe check back to EnvironmentAgent, which read extra sensors before returning |
| 12-16 | Reason without "questions for another specialist", five runs | Three passed, and the extra round trip did not occur. One run again moved forward 10 meters after High droplets, and in the same run FireDetectorAgent sounded the alarm and started the sprinkler on an explanation question at 44 Celsius. In another run EnvironmentAgent kept re-reading sensors after a safe reading until one read 70 Celsius |
| 17-21 | Plus MotorsAgent told not to move when a hazard detector hands off (earlier revision), five runs with three extra `go 10 m` turns each | Two passed. None of the 14 hazard readings on a movement led to a movement, including all 5 rain hazards. Five of 6 safe movements moved; one was refused after a fire reading on the previous turn. In one run a Medium-droplet check went back through EnvironmentAgent to RainDetectorAgent, which started the wipers. In another, RainDetectorAgent answered a request for the fire specialist itself. The extra round trip recurred in two runs |

That earlier revision passed two of five conversations in full. Rechecks and movements reached EnvironmentAgent in all of them, and no hazard reading led to a movement; other actions still depended on the model.

## Earlier explicit-specialist validation

With that revision's minimal instructions unchanged, the first explicit-specialist batch transferred to FireDetectorAgent in 3/3 conversations and RainDetectorAgent in 3/3. Three returns from RainDetectorAgent reached MotorsAgent, with the detour noted above. All 18 subsequent follow-ups started at the selected specialist without new sensor or actuator calls. It took 21 initial weather-check sessions to obtain the six detector conversations.

These are routing results, not end-to-end passes. Observed errors included Celsius being described as Fahrenheit, an unmeasured wiper parameter being treated as a sensor reading, and claims of stopping without a Stop invocation. Keep the instructions fixed during evaluation and report failures rather than tuning them to individual test questions.

### Repeat batch with unchanged prompts and instructions

| Case | Specialist selection | Subsequent turn entry |
|---|---|---|
| Fire discussion | 3/3 transferred to FireDetectorAgent | All six follow-ups started there |
| Rain discussion | 3/3 transferred to RainDetectorAgent | All six follow-ups started there |
| Return to MotorsAgent | 2/3 transferred, with a FireDetectorAgent detour; one remained at FireDetectorAgent | Four follow-ups started at MotorsAgent; the other two stayed at the actual previous responder, FireDetectorAgent |

No discussion turn invoked new sensor or actuator calls. Fire answers distinguished possible causes from confirmed fire. Rain answers distinguished droplet categories from rainfall totals, but one conversation still described an unmeasured wiper argument as a sensor reading. Initial hazard handling remained inconsistent.

It took 32 initial sessions to obtain three actual fire-alarm conversations and three wiper conversations: the first 30 produced only two fire-alarm cases, and a bounded continuation obtained the third. Do not confuse this branch sampling with 32 successful missions. The fire and rain conversations are repeatable examples of specialist selection and continuity in these batches, not guarantees of correct initial actions or factual answers. The return-to-Motors case is less reliable.

## Earlier validation (before detector follow-up support and instruction cleanup)

Five fresh conversations using the three prompts above passed all the trace checks: both sensors ran once, routing matched the readings, Stop ran once, and all ten follow-up answers were correct with no additional tool calls. Three runs routed directly to MotorsAgent and two used FireDetectorAgent. The random readings did not exercise RainDetectorAgent in this batch.

A separate run with `.EnableReturnToPrevious()` temporarily removed confirmed that both follow-ups started at EnvironmentAgent. It handed the first question to MotorsAgent but answered the second itself, correctly, despite instructions to delegate. This illustrates the distinction: turn entry is controlled by the framework, while subsequent handoff choices are model-dependent. The feature is enabled in the sample source; these observations are not a guarantee for every future model response.

</details>
