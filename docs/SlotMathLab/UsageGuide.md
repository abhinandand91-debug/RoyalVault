# Slot Math Lab: Usage Guide

> **Status.** Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system, and its results are not a regulatory submission or certification.

New to slot maths? Read the [tutorial](Tutorial.md) first.

## Open the dashboard

**Royal Vault > Slot Math Lab.**

- The window lists every `MachineDefinitionAsset` in the project. The machine the game prefab plays is listed first and is selected by default.
- Analysis runs on a background thread. The header says "analysing..." until it is ready.
- After editing a machine asset, press **Reload machines**.

## Sections

| Section | Shows |
|---|---|
| Overview | Reels, rows, paylines, total reel positions, stop combinations, base-game RTP, RTP without jackpots, total RTP at the selected line bet, hit frequency, volatility, the last simulation. Each figure has a badge: Exact, Analytical, Estimated or Simulated. |
| Machine Inspector | Symbols and roles, paylines, scatter awards, the line rule, the feature state model, rules not in the base model |
| Reel Analyzer | A stop slider with the visible window, each strip, symbol counts, row and visible probabilities |
| Paytable Analyzer | 3, 4 and 5 of a kind pays (whatever lengths the table uses) and each symbol's exact RTP share |
| Theoretical RTP | Every contribution with its method, kind and range, a chart by feature group, and what is not exact and why |
| Simulation | Mode (base game or full game), paid spins, seed, Start, Cancel, progress, the run comparison table, an RTP convergence chart |
| Volatility | The exact (small machines) or simulated profile, a payout histogram, a tier distribution, and P(pay >= x) |
| Bonus Features | Free spins and awards, relic table, Treasury, random wilds |
| Jackpot Analysis | Per tier: kind, award condition, seed, contribution, odds, growth, long-run RTP, average award, liability |
| Reports | Markdown reel, base-game RTP and feature reports, with Copy and Save as... |

The **Line bet** picker in the sidebar changes jackpot figures and the bet used by full-game simulations.

## Running simulations

1. Open **Simulation**. Choose a mode, the number of paid spins (100 to 1,000,000,000) and a seed.
2. Press **Start**. The Editor stays usable; the progress bar updates live.
3. **Cancel** stops the run within a few thousand spins.
4. Each finished run is added to the comparison table, with its 95% interval, the exact figure it estimates, and whether that figure lies inside the interval.

The same seed and settings always reproduce the same run.

## Whole-game volatility

After a **Full game** run, the Volatility section shows the whole game per paid spin, excluding and including progressive jackpots: RTP, average payout, hit frequency, average win, variance, standard deviation, maximum payout and a payout histogram. These are simulated. A machine with a shared jackpot shows why returns including jackpots are not reported.

## Using the engine from code

```csharp
MachineDefinition definition = MachinePresets.RoyalVault5x3();
MachineModel machine = new SlotKitMachineSource(definition).Describe();
FeatureRules rules = new SlotKitFeatureSource(definition).DescribeFeatures();
FeatureGameAnalysis analysis = FeatureGameAnalyzer.Analyze(machine, rules, new FeatureAnalysisSettings(100000000, 1000000, 20261217));
string report = FeatureReport.Write(machine, analysis, null);
```

`MachineTheory.Build(entry, TheorySettings.Default())` runs everything the dashboard shows and never throws for a bad machine; read its `Problems`.

## Adding another machine

- Create one with **Assets > Create > Royal Vault > Machine Definition**, or use the builder.
- Mechanics outside SlotKit's `MachineDefinition` need their own adapter: implement `IMachineMathSource` and `IFeatureRulesSource`.

## Invalid configurations

The dashboard lists every problem the game's own `Validate()` and Math Lab's validation find, instead of a result. Fix the asset and press **Reload machines**.

## Tests

The Math Lab tests are in `Assets/RoyalVault/Tests/EditMode/MathLab`. Run them in the Test Runner (EditMode) or in batch mode with Unity closed.
