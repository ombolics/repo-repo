# Valuables, breaking, quota, extraction, money

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact.
Curve values (AnimationCurve fields) are scene data, not code: the code tells you *which* curve, not its numbers.

## Valuable objects

- Component `ValuableObject` on every valuable prefab (`Valuables/...` resources; enemy drops too). Presets (ScriptableObjects):
  `valuePreset` (`Value`: `valueMin`, `valueMax`), `durabilityPreset` (`Durability`: `fragility`, `durability`, 0-100),
  `physAttributePreset` (mass etc.), `audioPreset`, `volumeType` (`ValuableVolume.Type`: Tiny, Small, Medium, Big, Wide,
  Tall, VeryTall).
- **Value:** set once by the host after generation (`DollarValueSet` -> `DollarValueSetLogic`): random between
  `valueMin..valueMax`, **rounded to $100**, not scaled by level. `dollarValueOverride` (non-zero) forces a value.
  Host sends it with `DollarValueSetRPC`. Fields: `dollarValueOriginal`, `dollarValueCurrent` (internal).
  Each valuable adds its value to `RoundDirector.haulGoalMax` (sum of everything in the level).
- **Discover:** `Discover`/`DiscoverRPC` when a player first sees it (UI `ValuableDiscover`, map).

## Spawning (`ValuableDirector.SetupHost`, host, during generation)

1. Per-size max amounts from `<size>MaxAmountCurve1` at `RunGetDifficultyMultiplier1` (levels 0-9) or `...Curve2` at
   `RunGetDifficultyMultiplier2` (level 10+). Arena uses 0.75 and divides amounts by 2-3.
2. Candidate prefabs = union of the current `Level.ValuablePresets` (`LevelValuables`: lists `tiny`, `small`, `medium`,
   `big`, `wide`, `tall`, `veryTall`). This is why valuables are level-specific.
3. Spawn points = all `ValuableVolume`s in the generated modules, by type, shuffled.
4. Up to `totalMaxAmount` (50) times: among sizes that still have budget, free volumes and candidates, draw
   `Random.Range(0, <size>Chance)` and take the highest; spawn a random candidate of that size in the next volume.
   (`totalMaxValue` is computed from a curve but **not used** in v0.5.4.)
5. Then cosmetic world objects (collectible cosmetics), then `ValuablePropSwitch`/volume setup, `setupComplete`.

Add/replace valuables: postfix the candidate lists (or add to `Level.ValuablePresets`); REPOLib registers valuables
into level presets. Change how many: patch the `MaxAmount` results or `totalMaxAmount` (private field, host only).

## Breaking and value loss (`PhysGrabObjectImpactDetector`)

- Impacts are classified light / medium / heavy by force x `fragility`/100 x `fragilityMultiplier`.
- Value lost per break = `dollarValueOriginal` x base x (1 + 9 x (100 - durability)/100), +/-10% noise:
  base 1% (light, `BreakLight`), 5% (medium), 10% (heavy). So a durability-0 item loses up to 10x more.
- Host decides (`Break` -> `BreakRPC`, `MasterOnlyRPC`); clients show the red "-$" text (`WorldSpaceUIParent.ValueLostCreate`).
- If `dollarValueCurrent` drops below **15% of original**, the object is destroyed (tutorial: reset instead).
- `isIndestructible`, `destroyDisable` stop breaking. `onAllBreaks`, `onBreakLight/Medium/Heavy`, `onDestroy` are UnityEvents
  (good hook to react to breakage).

## Quota (`RoundDirector`)

- `StartRound` (host, after generation): **`haulGoal = 0.7 x haulGoalMax x haulGoalCurve`**, `haulGoalCurve1` at
  difficulty 1 (levels 0-9) or `haulGoalCurve2` at difficulty 2. Tutorial/recording: 1000 x extraction points. Sent with
  `StartRoundRPC` and streamed in `OnPhotonSerializeView` (`currentHaul`, `haulGoal`).
- `dollarHaulList`: valuables currently inside the active extraction area; `currentHaul` = their current value
  (+ `ItemValuableBox` contents, + Halloween credit). `HaulCheck` commits them (`committedToExtraction`).
- `extractionPoints`, `extractionPointsCompleted`, `extractionPointCurrent`, `extractionPointSurplus`,
  `allExtractionPointsCompleted` (set by `ExtractionCompletedAllRPC` once all are done: lights go off, enemies rush the
  truck/players, see [enemies.md](enemies.md)).

## Extraction point (`ExtractionPoint`, ~3300 lines)

- States (`ExtractionPoint.State`): `Idle` -> (button) `Active` -> `Success` (goal reached) -> `Surplus` (extra value over the
  goal) or `Warning` (tube is coming down; standing inside hurts) -> `Extracting` -> `Complete` (or `TaxReturn`); `Cancel` if the
  haul falls below the goal again. Only one point is active at a time (`RoundDirector.ExtractionPointsLock/Unlock`).
- **Per-point goal:** when activated, `RoundDirector.haulGoal / extractionPoints` (`HaulGoalSet`).
- **Payout:** on `Complete`, `(haulGoal + haulSurplus) / 1000` is added to run currency (`StatSetRunCurrency`) and total haul.
  **Money is stored in thousands** ("$K"): `StatGetRunCurrency() == 25` means $25,000.
- Shop extraction point (`isShop`): the "goal" is your currency, the "haul" is the cart total; completing it buys the items.

## Hook points for mods

| Want to | Patch |
|---|---|
| Change quota | postfix `RoundDirector.StartRound` logic, or set `haulGoal` (host) before `StartRoundRPC` |
| React to "level quota done" | `RoundDirector.ExtractionCompletedAllRPC` (runs on all) |
| Change payout | `ExtractionPoint.StateComplete` / `StatSetRunCurrency` calls (host) |
| Change value of valuables | postfix `ValuableObject.DollarValueSetLogic` (host; RPC carries it) |
| Change breakage | `PhysGrabObjectImpactDetector.BreakLight/BreakMedium/BreakHeavy` (host) |
