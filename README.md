# AiP · Autonomous Intelligence Planner

**Development has resumed on the offline planner. Live BTD6 integration remains suspended for single-player and multiplayer.**

AiP recommends one action at a time from a scenario you supply. It checks your budget and eligibility rules, then ranks the remaining choices using outcomes from previous attempts. You review the recommendation and record the result. AiP never executes the action.

## Current scope

- **Available today** — Run the synthetic demo, compare candidate actions in a JSON scenario and record outcomes locally.
- **Research direction** — Test how the planner handles missing information, learns from similar scenarios and weighs future rounds. An independent simulator is a possible training environment. These capabilities remain proposals.
- **Suspended** — Live screen capture, game-state extraction, mod integration and automated gameplay. The existing `probe` command checks files on disk only. The planner runs without game files or modding tools.

See [AGENTS.md](AGENTS.md) for the branch, testing and draft review workflow. Merging requires explicit human approval.

## Run the demo

Double-click **Run.cmd** on Windows, or open a terminal beside `AiP.csproj` and run `dotnet run`. The only requirement is the .NET 10 SDK. There are no third-party packages.

On the synthetic example, both eligible options start at 50%. The cheaper `upgrade-center` wins the tie. After a simulated leak and a clean round, `place-west` leads at 67%. The other two options remain blocked. The demo saves no outcomes.

## Try a decision

Copy the example before editing it. These PowerShell commands demonstrate two separate attempts from the same starting position.

```powershell
Copy-Item example.json practice.json
dotnet run -- plan practice.json
dotnet run -- record practice.json upgrade-center leak
dotnet run -- record practice.json place-west clean
dotnet run -- plan practice.json
```

For your own case, edit these fields in the copy.

| Field | What to enter |
| --- | --- |
| `map`, `mode` | Stable names including difficulty and any rule modifiers. |
| `round`, `cash`, `lives` | The upcoming round as displayed, available cash and current lives before the decision. |
| `board` | A repeatable description of tower positions and upgrades in fixed order. Use `empty` for a fresh map. |
| `reserve` | Cash to keep after a purchase. |
| `options` | Give each action a unique ID, its current cost and a `verified` flag. Set this true only after confirming the placement or upgrade is legal. Include a verified zero-cost wait option if saving should compete with buying. |

**Rules** exclude unverified actions, overspending and purchases that dip into the reserve. With no eligible action, AiP suggests holding.

**Learning** ranks eligible actions by `(clean rounds + 1) / (attempts + 2)`. Ties favor lower cost, then ID. The score measures one round using the recorded sample. Record `clean` for a completed round without leaks and `leak` for a leak or defeat. Skip restarts and incomplete trials.

Each `record` appends one result to a sibling file such as `practice.results.jsonl`. The planner only reuses results matching all six state fields, the exact action ID and price. Keep spelling consistent. Change the case filename to start a separate history. This conservative baseline cannot generalize to unseen layouts or plan multiple rounds ahead.

## Why live integration remains suspended

The original Autonomous Intelligent Player aimed to complete Bloons TD 6 maps on its own. It needed both game-state collection and autonomous control. We found no authorization for that combination on Steam.

- **Private play.** The [Ninja Kiwi EULA](https://store.steampowered.com/eula/960090_eula_0) describes tolerance for modified clients in private single-player and private co-op, with account risk. Its limited license separately requires express written consent for activities including autoplay, bots and data capture. Private play alone did not establish permission for AiP.
- **Public and competitive play.** The same terms require unmodified clients for public co-op and competitive activities. [Ninja Kiwi support](https://support.ninjakiwi.com/hc/en-us/articles/8174850681745-Account-Flagged-for-Hacking) explains how account flags can restrict online participation.
- **Steam.** [Section 4 of the Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/?l=english#4) independently restricts automated interaction with games. Moving the planner outside the game would still leave autonomous control subject to those rules.

The original study ended before live testing. Its findings inform the offline research below.

### Findings from the original study

| Approach | Finding | Limitation |
| --- | --- | --- |
| Internal mod | Source review identified round events, tower information, cash and health. | The test placement helper skips normal checks by default. The installed game lacked the required mod components. |
| External observation | Windows OCR read 24 of 30 unobstructed 32 px samples correctly. | With the left edge obscured, 11 of 30 readings were wrong but still numeric. An obscured `475` repeatedly became `75`. |
| Hybrid | With a separate planner process, 95% of 2,000 measured round trips finished within 0.1941 ms. | The test used a 327-byte synthetic scenario. Live synchronization, compatibility and action confirmation remained untested. |

The planner combines eligibility rules with scores learned from prior outcomes. It relies on the caller to verify each action. Changing cash from 500 to 501 prevented both earlier outcomes from matching and changed the recommendation. That sensitivity limits what the planner can transfer between similar situations.

See the [feasibility study](FEASIBILITY.md) for the methods and limitations, [reproduction instructions](study/Reproduce.md) for the offline tests and [recorded results](study/results/) for the measurements.
