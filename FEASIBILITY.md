# AiP integration feasibility study

**31 December 2026 UTC · Windows / Steam · Study complete**

> **Historical study.** [AiP has reopened as an offline planner](README.md). Live BTD6 integration remains suspended. The proposals below describe the original investigation. All benchmark inputs were synthetic.

**Original recommendation.** Keep the planner outside the game for the next experiment. Test how it handles missing, wrong and stale information on synthetic rounds. If live access is authorized, favor a small in-game observer feeding the external planner. The strongest reason is access to reliable state. A separate process was fast enough in a small offline test. Whether an observer can supply valid, timely observations is still open.

AiP’s **hybrid intelligence** combines rules with learned scores. All three integrations can use that design. **Hybrid integration** means the game supplies structured observations and a second process makes decisions. Neither choice by itself gives AiP the ability to complete maps.

## What each approach buys

| Decision point | Internal mod | External observation | Hybrid |
| --- | --- | --- | --- |
| Location | Observer and planner live in the game process. | A separate program interprets visible information. | A minimal observer sends state to a separate planner. |
| Round, lives, cash | Direct getters and events. Verify timing, rounding and player index. | Visible numbers only. Transitions, scaling and obstruction cause misses or plausible errors. | Same potential precision as internal, plus a risk of receiving an older state. |
| Towers and prices | Best access to tower objects and the active match model. Still needs current costs and valid targets. | Hidden upgrade paths and discounts may need a selected panel or confirmed history. Overlaps make identification harder. | Export stable tower descriptions and price context. Any omitted detail is also missing from the planner. |
| Placement and outcomes | Can potentially observe actual changes and leak events. Test helpers can skip normal checks. | A clear-looking spot cannot prove legality. A life total alone cannot establish that no leak occurred. | Link observations to a specific decision and confirm the result from a newer observation. |
| Failure impact | A slow callback or exception can affect the game. | An observer crash is isolated. A bad reading can still teach the wrong lesson. | Planner failures can be isolated if the observer never waits. Both sides must handle disconnects. |
| Maintenance | Recheck game, loader, helper and runtime after updates. | Recheck resolution, UI layout, text, effects and localization. | Maintain the mod plus a versioned message format, reconnect logic and state validation. |
| Best fit | A small, tightly integrated feature in a sanctioned environment. | Advice on visible information with a human resolving unknowns. | Longer-term replay, analysis and learning if structured observations are permitted and reliable. |

**Control is a separate decision.** An observer can describe a board without knowing which purchases are legal. An external controller would also depend on focus, coordinates and confirmation of each change. An internal controller would still need the normal rules and confirmation of success. A two-process controller adds the risk that a once-valid action arrives too late. This study tested none of those live control paths.

## Deployment constraints

The [BTD6 EULA](https://store.steampowered.com/eula/960090_eula_0) discusses tolerance of modified clients for private play under *Eligibility and Use*, with account risk. Its *Limited License* section separately requires express written consent for activities including data capture, bots and autoplay. [Ninja Kiwi support](https://support.ninjakiwi.com/hc/en-us/articles/8174850681745-Account-Flagged-for-Hacking) warns that even mods with limited gameplay effects can trigger account restrictions.

[Steam Subscriber Agreement §4](https://store.steampowered.com/subscriber_agreement/?l=english#4) separately restricts unauthorized process interaction and automation. Private play, using another account or moving logic outside the game does not establish permission. I found no clear authorization for AiP to analyze live game data by optical character recognition (OCR), export match state or control this Steam installation.

The [official v58 Mod Editor](https://www.reddit.com/r/btd6/comments/1yahs1q/bloons_td_6_v580_update_notes/) covers custom game content. [Ninja Kiwi’s Open Data API overview](https://support.ninjakiwi.com/hc/en-us/articles/13438499873937-Open-Data-API) describes profile and event information. Neither source establishes a supported live board feed or player-control interface. The full API reference was inaccessible during review, so an unpublished or newly added interface remains an open question.

## Evidence from the test environment

- Steam reports build `27219645` in `appmanifest_960090.acf`. [SteamDB records the build](https://steamdb.info/patchnotes/27219645/) without official patch notes. The helper source declares support for 58.2. Compatibility with the installed game remains unverified.
- The starter probe found all ten selected declarations in the local Mod Helper 3.6.15 ZIP. Its source snapshot has commit prefix `1ba9e4e`. The [published release](https://github.com/gurrenm3/BTD-Mod-Helper/releases/tag/3.6.15) points to `11f2020`. The shared version label alone cannot prove identical code.
- The Steam installation has the executable and lacks `MelonLoader.dll`, `0Harmony.dll`, generated `Assembly-CSharp.dll` and `Btd6ModHelper.dll` at the paths in `btd6.targets` (lines 11–74). The source ZIP does not supply a ready installation.
- The helper project targets `net6.0`. AiP targets `net10.0`. A direct reference to the newer project from that older target would be [incompatible](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1201). Internal integration would require a compatible planner build. Separate processes can exchange simple values while keeping their own runtimes.
- Windows reported [graphics capture support](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture). That checks the platform only. No screen was captured, game launched, mod installed or account accessed.

### Three traps in the supplied helper source

Paths below are relative to `BloonsTD6 Mod Helper/` inside the excluded Mod Helper ZIP. `Extensions/InGameExt.cs` exposes the match model, towers, cash and health (lines 45, 67, 212–218 and 245). The cash accessor defaults to index zero. Restrict any first experiment to one player. `BloonsTD6Mod.cs` provides match, tower, round and defeat callbacks (lines 297–343, 478–541 and 581–599).

1. **Round timing.** The hint patch adds one to the bridge round in `Patches/InGame/InGame_GetRoundHint.cs:14`. Confirm the upcoming round separately at each decision boundary. `OnRoundStart` happens after the round begins and can be too late for a pre-round purchase.
2. **Labels.** `Patches/Sim/Simulation_RoundEnd.cs:10–11` calls the end hook and then clears the leak list. An observer would need to preserve the result before that reset. Verify defeat, victory and restart paths independently. Avoid duplicate or invented outcomes.
3. **Legality.** `Api/Testing/ModTest.cs:463–480` relies on the game's test environment. The placement helper at lines 511–535 defaults to ignoring inventory and placement checks. A successful test placement cannot establish normal legality. AiP's `Verified` flag currently trusts the caller.

## Offline experiments

I verified that the local planner, example and project files match the starter ZIP. These measurements use synthetic inputs on this computer. They exclude live game timing, visual effects, game-thread load and action execution.

### Can text recognition be trusted?

I rendered the same 30 numbers at two sizes, then obscured a 17-pixel strip at the left of each larger number. [Windows OCR](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine?view=winrt-26100) read one field at a time in English. Each input was a 240 × 72 pixel image using Segoe UI Bold on a dark background.

| Condition | Exact | Wrong but all digits | Blank or nonnumeric |
| --- | ---: | ---: | ---: |
| 32 px | 24/30 | 0 | 6 |
| 16 px | 25/30 | 0 | 5 |
| 32 px, left edge obscured | 0/30 | 11 | 19 |

**The dangerous errors looked valid.** An obscured `475` became `75` and `1785` became `785`. A second pass returned the same text for every image. Checking for digits or agreement between repeated frames would accept these errors. Detect panel obstruction, compare against independent evidence and withhold a recommendation when a required value is uncertain. These samples test a failure mode. They cannot estimate BTD6 accuracy or establish which font size works best.

### Is the process boundary expensive?

A .NET 10 Release test used the starter's four options, two prior outcomes and a 327-byte JSON scenario. Two local processes exchanged requests over a [Windows named pipe](https://learn.microsoft.com/en-us/dotnet/standard/io/how-to-use-named-pipes-for-network-interprocess-communication). Each reply had to match both the request sequence and expected recommendation. The 95th percentile is the time within which 95% of measured calls finished.

| Work measured | Calls after warm-up | Median | 95th percentile |
| --- | ---: | ---: | ---: |
| Planner in memory, 2 results | 2,000 | 0.0020 ms | 0.0056 ms |
| Serialize, send, plan and reply, 2 results | 2,000 | 0.0996 ms | 0.1941 ms |
| Planner in memory, 10,000 results | 200 | 0.3981 ms | 0.4096 ms |
| Reopen and parse 10,000 JSON lines, then plan | 100 | 8.5757 ms | 26.4038 ms |

The small local exchange looks practical for between-round decisions. Repeatedly parsing a growing log cost much more here. Maintain summary counts in memory if the planner becomes a service. Both test processes used .NET 10. The test omitted process startup, real tower lists, cross-runtime compatibility and disconnect recovery. The sandbox blocked local pipe access, so the successful run used the normal Windows account.

### Will better data make AiP autonomous?

With the supplied example and two outcomes, the planner chose `place-west`. Changing cash alone from 500 to 501 prevented both prior outcomes from matching and restored the cheaper `upgrade-center` choice. The stored history remained intact. In a separate no-history test, incorrectly marking `place-east` verified made it win immediately.

Every integration therefore needs two further capabilities. First, generate and independently verify candidate actions. Second, learn across similar situations while keeping exact affordability checks. Track map completion and later consequences alongside clean rounds. A policy that favors the next clean round can spend funds needed several rounds later.

## Proposed criteria at the time of the study

| Decision | Proposed evidence before proceeding |
| --- | --- |
| Start with external advice | In a permitted dataset, compare against independently labeled round, cash, lives and board state. Require at least 90% coverage on unobstructed cases. Withhold advice on unknown or obscured required fields. |
| Prefer hybrid observation | If authorized, check three complete round transitions against manual labels, then include restart, reload, defeat and reconnect cases. Prefer hybrid when it resolves otherwise hidden state and adds no duplicate outcomes or stale advice. |
| Prefer an internal planner | Consider it if authorized, the compatible build is demonstrated, and measured process delays materially affect decisions despite caching. Verify that planning stays within the host's measured frame budget. |
| Enable autonomous control | Require separate authorization for control, verified legal actions, outcome confirmation and a stop on state disagreement. No live path cleared this bar in the study. |

**Unimplemented experiment.** Use independent synthetic scenarios to test a shared observation format with match ID, sequence, round phase, timestamp, per-field validity and verified action candidates. Include late replies, missing fields, duplicates and resets. Require zero wrong accepted critical values, zero stale recommendations and exactly one label per completed trial in the test set. Report how often AiP abstained so that refusing every decision cannot count as success. These proposed targets apply only to the test set.
