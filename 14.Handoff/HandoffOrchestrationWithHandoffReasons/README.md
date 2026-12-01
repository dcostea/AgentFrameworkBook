# Handoff orchestration with reasons

The `WithHandoff` and `WithHandoffs` descriptions tell the model when to choose a destination; the graph limits which destinations are available. The descriptions are guidance, not application-enforced rules.

Compare the `## HANDOFF CRITERIA` sections in `HandoffOrchestration` with the reasons on the handoffs here. The `## PERSONA` and `## ACTIONS` text stays with each agent. For example, sounding the alarm and starting the sprinkler are still `FireDetectorAgent` actions; the reason on the handoff to `MotorsAgent` says when Robby needs to stop. For a new mission, the router's reasons preserve the original first-match order without relying on registration order: at 66°C with High droplets, only the fire reason matches; at 60°C with High droplets, the rain reason matches.

The sample reuses the exploration mission from `HandoffOrchestration`: Robby must avoid a tree 50 meters ahead and return to the original path. `EnvironmentAgent` reads the sensors first. If it routes to a detector, that detector responds to the hazard and hands off to `MotorsAgent` to stop instead of continuing the mission.

## Run

Requirements: .NET 11 SDK and the existing Chapter 14 OpenAI user secrets. The sample makes paid model requests.

From the repository root:

```powershell
dotnet run --project .\14.Handoff\HandoffOrchestrationWithHandoffReasons
```

The program submits three prompts in the same run: the exploration mission, a question about the last motor action, and a request to move forward another two meters. Every turn starts at `EnvironmentAgent`, so even the explanation question can trigger fresh readings. The program streams workflow events and prints assistant text under `[WORKFLOW OUTPUT]`. All motor and detector actions are simulations.

On the fire branch, `FireDetectorAgent` is instructed to sound the alarm and start the sprinkler once each, then hand off to `MotorsAgent` to stop. The instructions guide the model; they do not enforce a tool-call limit.

The next sample, [HandoffOrchestrationWithReturnToPrevious](../HandoffOrchestrationWithReturnToPrevious/), starts each follow-up at the previous responder and adds a return handoff so `MotorsAgent` can request fresh readings for a new mission.

## Historical comparison: interactive version

The tables and results below describe earlier interactive revisions, not the current three-turn scenario.

| Behavior | With `EnableReturnToPrevious()` | This project |
|---|---|---|
| Next user turn starts at | The preceding turn's final responder | EnvironmentAgent |
| Motor follow-up after MotorsAgent answers | Starts at MotorsAgent | EnvironmentAgent must route back to MotorsAgent |
| Implicit fire follow-up after FireDetectorAgent answers | Starts at FireDetectorAgent | EnvironmentAgent must infer the topic from history and route to FireDetectorAgent |
| New weather/movement request | MotorsAgent can hand off directly to EnvironmentAgent; a detector needs to go through MotorsAgent | Already starts at EnvironmentAgent |
| Participant sessions and conversation history | Retained in the same run | Retained in the same run |

Watch the `ASSISTANT (EnvironmentAgent)` headers on follow-up questions. EnvironmentAgent cannot end with a text answer because it uses `ChatToolMode.RequireAny`; for a discussion, it must hand off rather than read sensors.

Removing the option does **not** erase history or recreate the workflow. The same `StreamingRun` stays alive. What disappears is automatic selection of the previous responder for the next user turn. The entry agent now has to interpret every follow-up, including questions such as "Could something other than fire explain it?" and "Does that reading tell us how much rain fell?".

The [previous-responder sample](../HandoffOrchestrationWithReturnToPrevious/) illustrates the turn-entry option. The results below describe earlier, matched interactive versions.

## Ten-run comparison

The results below are historical. Both samples then allowed all three specialists to hand off directly to EnvironmentAgent.

The [2026-11-16 side-by-side report](../ReturnToPreviousComparison.md) evaluates ten fresh 20-turn conversations per project without changing either sample. Both passed **8/10 behavioral checks** and **7/10 strict reviews**, including factual explanations. This clone started all 190 subsequent turns at EnvironmentAgent; the enabled version started them at the actual previous responder and kept all 86 eligible same-specialist follow-ups direct. The report includes failures, routing tradeoffs, and the complete conversation.

## Previous five-run comparison

On 2026-11-16, this clone passed **five of five fresh conversations, 20 user turns each**, using `gpt-6.1-terra`, `ReasoningEffort.None`, and Microsoft Agent Framework 1.28.0. The same 20-turn scenario was used as in the original project's final five-run batch: three check-and-stop requests, specialist discussions, and four movement requests with motor follow-ups.

Every turn started at EnvironmentAgent and ended at the expected specialist. The 35 weather/movement requests covered 16 safe, 12 fire, and seven rain branches. Each request read temperature and droplets once and completed the required detector and motor actions. All 65 discussion turns avoided sensor and actuator calls; manual review found answers consistent with the recorded readings and actions. No instruction changes or supplemental handoffs were needed.

| Observation across five conversations | With return-to-previous, 2026-11-15 | Without it, 2026-11-16 |
|---|---|---|
| Complete correctness passes | 5/5 | 5/5 |
| Same-specialist continuation questions | 45 started and finished at the specialist | All 45 went through EnvironmentAgent first |
| EnvironmentAgent appearances during all 65 discussion turns | 19 | 65 |
| Visible agent transitions during those discussions | 43 | 65 |

For example, `Which motor action did you perform?` after a movement needed only MotorsAgent in the original, but followed `EnvironmentAgent -> MotorsAgent` here. Likewise, an implicit rain follow-up needed only RainDetectorAgent in the original, while this clone correctly inferred the topic and routed `EnvironmentAgent -> RainDetectorAgent`.

This does not demonstrate an accuracy advantage: **both revisions passed**. It demonstrates that return-to-previous removes the entry agent's routing decision for continuing with the same specialist. Switching topics can still require handoffs. Conversely, a new weather/movement request benefits from default entry here because it already starts at the sensor-owning agent.

These counts come from console response-author headers, not a complete executor or model-call trace. Random readings were not paired between batches; exact token costs, latency savings, and future reliability are not established. The clone's batch did not sample exactly 60 or 61 Celsius. Full transcripts, source snapshots, and assessments were retained as session evidence.
