---
name: skc-ai-debug-attack-queue
description: Inspect Symphony Kill Chord gameplay as JSON, record combat and stability evidence, operate UI buttons, and queue precise rhythm attacks for the repository QA sheets. Editor-only; distinguish assisted QA from physical device verification.
---

# AI debug attack queue

Use the bundled script to register an entire attack sequence in one call. Timing-critical work runs inside the Unity Editor; do not approximate just timing with repeated CLI sleeps or individual LLM tool calls.

This implementation is shared across agents. Read `references/qa-coverage.md` before selecting a QA case and `references/json-api.md` for response semantics.

Run from the same project checkout opened in Unity. Every request checks `Application.dataPath`. Calls go through the project's own Unity CLI commands (`unity command skc_qa <name>`, defined in `AIDebugQaCliCommands.cs`; they need the project's `com.unity.pipeline`); these scripts never install it or launch Unity. Open the Editor with `unity open <project>` and wait with `unity status --until-ready` first. If `unity` is not on PATH, set `UNITY_CLI_EXECUTABLE` to its executable.

## JSON state and bounded observations

```powershell
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs snapshot
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs snapshot --no-ui
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs run --qa CBT:12-3 --seconds 900
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs run --qa CBT:4-3 --seconds 120 --repeat 2 --queue "purple:1,blue:1,cyan:1,green:1,yellow:1,orange:1"
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs run --qa CBT:12-3 --seconds 60 --expect "sections.player.available==true,sections.debugStates.value.usedInThisPlay==false"
```

Snapshots include scene/frame/time, HP, rhythm history, targets, mission progress, loaded save data and active UI. Uninitialized sections are `available: false`. Current timing windows are not past input judgments. Start a monitor to capture actual attack judgments, weapon hits, skill IDs and damage events.

`run` writes request.json, observations.jsonl and summary.json under `.ai-debug-qa/runs/<runId>/`. Every attack queue is primed. It stops on duration, repeat limit, mission end, Unity error, interruption or Ctrl+C. Without --queue it only observes; ordinary gameplay/input must be provided separately. The --qa value labels evidence; it is not an executable assertion. `--expect` compares the last snapshot with conditions and records expected, actual and `Met` / `NotMet` / `Missing` in `summary.expectations`; any result other than `Met` exits nonzero. qaVerdict remains Unverified even when every condition is met. Inspect the evidence and fill the original QA sheet separately.

`monitor-start --run-id <UUID> --seconds 900`, `monitor-status`, and `monitor-stop --run-id <UUID>` expose observation without the JS loop. Export evidence before starting another monitor, which resets bounded history. The monitor and attack queue each enforce deadlines even if JS disconnects.

## Debug states

Keep a session alive or set up a boundary case without playing toward it. Needs PlayMode with a living player:

```powershell
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs state --player-invincible on --player-attack-multiplier 3
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs state --enemy-invincible on
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs state --player-health 10 --player-barrier 20
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs state --clear
```

Options are applied in order as separate calls, so a rejected one leaves the earlier ones applied. `--clear` removes invincibility and the multiplier, not HP or barrier changes. Player states belong to the current player: apply them again after a stage reload. Every snapshot reports them in `sections.debugStates`. `usedInThisPlay: true` means the play was assisted; never use its damage, survival or clear results as a QA pass.

## UI operations

Get `sections.ui.value.buttons` from a fresh snapshot and pass its `entityId` (a decimal string) as `--id`:

```powershell
node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-qa.mjs button --id 4294967298 --path "<exact path from snapshot>"
```

This dispatches Button.onClick. Poll a new snapshot to verify completion. It does not prove pointer hit testing, keyboard navigation, visibility or hardware input. Use screenshots and real input for those checks. Destructive UI operations such as save reset require authorization for that scenario.

## Workflow

1. Ensure Unity is in PlayMode and gameplay has started. Resume if PlayMode is paused.
2. Enqueue attacks:

   ```powershell
   node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-attacks.mjs enqueue --queue "green:4,orange:8"
   ```

3. Poll status without sending additional input:

   ```powershell
   node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-attacks.mjs status
   ```

4. Verify the gameplay objective or mission state after `state` becomes `Completed`. Read Unity errors when it becomes `Failed`.
5. Cancel a remaining queue when stopping or changing the scenario:

   ```powershell
   node .agents/skills/skc-ai-debug-attack-queue/scripts/ai-debug-attacks.mjs cancel --run-id "<runId from enqueue/status>"
   ```

The default primer attack establishes a fresh rhythm reference before the requested sequence. Pass `--no-prime` only when an extra attack would invalidate the scenario and a recent attack already provides the intended reference.

After enqueue, the Editor sends the primer at the first eligible gameplay input update; no additional LLM call or manual primer click is needed. Press/release runs within Input System gameplay updates, while Editor updates only monitor deadlines. Do not inject individual clicks between queue entries.

On failure, inspect `diagnostics`: gameplay input update count/type, whether a press was sent and awaited, player input suppression/cooldown, mouse availability, focus, pause and time scale. Failure diagnostics preserve the state before cleanup; `cleanupPending` reports current release status separately. Normal `status` polling returns only the lightweight queue counters with `environment: null`; pass `status --verbose` to read mouse/focus/input settings before a failure. If cancellation occurs outside a gameplay input update, the owned press is released at the next such update. A new queue may be enqueued while release is pending; it releases the old press at its first gameplay input update before pressing again. To recover while PlayMode stays paused, run `cancel --run-id "<runId>" --force-release`: it writes the release to the device immediately, but the attack Action may miss that release notification, so the next real click can be ignored once. PlayMode exit or assembly reload clears owned input during teardown.

The attack CLI preserves rejected/failed API responses as JSON on stderr. `cancel` prints its status on stdout and exits nonzero while release is pending. The aging runner records a follow-up status after pending cleanup and reports unconfirmed release in `cleanupErrors`.

Accepted names are `purple/One/1`, `blue/Two/2`, `cyan/Three/3`, `green/Four/4`, `yellow/Six/6`, and `orange/Eight/8`; Japanese color names are also accepted.

enqueue also accepts --run-id UUID for idempotent retries and --timeout 120 (1–3600 seconds). Maximum total queue size is 1000. Active queues are rejected rather than replaced. After an unknown transport outcome, query status and reuse the same ID; never blindly resend with a new ID.

If a killed JS process leaves `.ai-debug-qa/session.lock`, read its runId/pid and inspect monitor/attack status. Stop only owned IDs. Remove that exact lock only after confirming the owner is gone; do not take over a live run.
