# Slot Math Lab

New to slot maths? Start with the [tutorial](SlotMathLab/Tutorial.md).

Detailed documents: [Architecture](SlotMathLab/Architecture.md), [Mathematical model](SlotMathLab/MathematicalModel.md), [RTP calculation](SlotMathLab/RTPCalculation.md), [Reel probability](SlotMathLab/ReelProbability.md), [Simulation methodology](SlotMathLab/SimulationMethodology.md), [Feature analysis](SlotMathLab/FeatureAnalysis.md), [Known limitations](SlotMathLab/KnownLimitations.md), [Usage guide](SlotMathLab/UsageGuide.md).

A reusable analysis engine for slot-game mathematics, built as plain C# in `Assets/SlotKit/Core/MathLab` (namespace `SlotMathLab`). It compiles into `SlotKit.Core`, which has `noEngineReferences`, so the engine cannot use UnityEngine. A test (`NumericsTests.TheEngineDependsOnNothingButItself`) keeps it free of Royal Vault and of SlotKit engine types; only the `Adapters/` folder may reference SlotKit.

## Layout

| Folder | Holds |
|---|---|
| `Results/` | `ResultKind`, `Provenance`, `MathResult<T>`: every result carries its formula, inputs, probability space, assumptions, precision and kind |
| `Numerics/` | `Rational` (exact `BigInteger` fractions), `CreditMath` (overflow-checked whole credits) |
| `Validation/` | `MathValidation` (returns every problem found), `MathInputException` |
| `Probability/` | `Combinatorics`, `ProbabilityMath` (equally likely events, complement, independent and/or, conditional, binomial, hypergeometric), `DiscreteDistribution` (exact distributions, convolution, scaling) |
| `Statistics/` | `DistributionStatistics` (mean, variance, SD of a distribution), `SampleMoments` (exact streaming moments of whole-credit values) |
| `ExpectedValues/` | `ExpectedValues` (EV, linear sums, profit, RTP, feature reward, jackpot contribution and long-run jackpot return) |
| `Model/` | `MachineModel` (a read-only copy of strips, rows, paylines and symbol roles, plus the rules it does not describe), `IMachineMathSource`, `MachineValidation` |
| `Adapters/` | `SlotKitMachineSource`: turns a SlotKit `MachineDefinition` into a `MachineModel`; the only SlotKit-aware code |
| `Reels/` | `ReelAnalyzer` (per-reel tables), `MultiReelAnalyzer` (rows, windows, lines, runs, counts across reels), `SymbolSet`, `StopEnumerator` (guarded exhaustive enumeration) |
| `Lines/` | `PaylineAnalyzer` (exact line pays by symbol-state aggregation), `ScatterAnalyzer` (exact scatter odds by convolution), `BaseGameSpin`, `FullOutcomeEnumerator` (exact spin statistics for small machines) |
| `Rtp/` | `BaseGameRtp`: line and scatter contributions added by linearity, with computational cost |
| `Sampling/` | `SeededRandomSource` (SplitMix64, unbiased bounds), `MonteCarloBaseGame` (labelled estimates with standard error) |
| `Volatility/` | `PayoutTierSet` (documented pay bands), `VolatilityScale` (SD bands, a stated convention), `VolatilityAnalyzer` / `VolatilityProfile` (hit frequency, tiers, average win, EV, variance, SD, CV, maximum, large-payout odds, volatility index), `ChartData` (histogram, tier, win-frequency and simulation-comparison data; renders nothing) |
| `Model/FeatureRules.cs`, `Adapters/SlotKitFeatureSource.cs` | Free spin, relic, random wild, Treasury, jackpot (local / shared / fixed) and gamble rules, read from SlotKit's `MachineDefinition` |
| `Features/` | `TreasuryAnalyzer` (exact pick-by-pick walk), `FreeSpinAnalyzer` (retriggers, relic), `RandomWildAnalyzer` (exact enumeration or conditional Monte Carlo), `JackpotAnalyzer` (odds, long-run RTP range, growth, liability), `FeatureGameAnalyzer` (the feature state model and its contributions) |
| `Sampling/FeatureGameSimulator.cs` | Seeded whole-game run of the state model, used to check the analysis |
| `Reporting/FeatureReport.cs` | Feature-by-feature expected-value report |
| `Sampling/SimulationControl.cs` | Thread-safe progress and cancellation for long runs |
| `Dashboard/` | `MachineTheory` (every analysis built once, never throws for a bad machine), `DashboardData` (display rows and chart series, no new maths), `DashboardViewModel` (state, commands, background jobs), `SimulationRun` / `SimulationJob` |
| `Assets/RoyalVault/Editor/MathLab/` | The UI Toolkit window (Royal Vault > Slot Math Lab), its charts and stylesheet, and the machine asset source |
| `Reporting/` | `ReelReport` (strip visuals, probability tables, explanations), `BaseGameRtpReport` (wager basis, contributions, breakdowns, cost, assumptions, unmodelled mechanics) |

## Result kinds

| Kind | Meaning |
|---|---|
| Exact | Exact arithmetic over the whole probability space; no rounding |
| Analytical | Derived by formula; may rest on stated modelling assumptions (a long-run average) or be rounded (a square root) |
| Estimated | Approximated from part of the space; carries an error estimate where one is known |
| Simulated | Measured from simulated play; carries sampling error |

A result built from others takes the least certain kind among them and keeps all their assumptions.

## Numeric precision

| Quantity | Type | Why |
|---|---|---|
| Probabilities, expected values, variances | `Rational` (BigInteger / BigInteger) | Exact and unbounded. Slot spaces are products of strip lengths (2.6e8 for Royal Vault 5x3), and sums of squared pays can pass 9.2e18, the `long` limit |
| Credits | `long` through `CreditMath` | Matches SlotKit's whole-credit convention; overflow throws instead of wrapping |
| Streamed sums of credits | `long` fast path rolled into `BigInteger` before it could overflow | Exact at any sample size without paying for BigInteger on every value |
| Standard deviation, standard error, display | `double` | A square root is irrational; it is taken from the exact variance and labelled Analytical (or Estimated) with its precision |

`decimal` is not used: its 28 to 29 significant digits cannot hold products of many exact probabilities, and it is slower than `double` without being exact.

## Reel windows

A reel stops at one of its L positions, each equally likely, and shows that position and the next rows - 1, wrapping at the end of the strip. So:

- P(symbol in any one row) = occurrences / L, the same for every row.
- The rows of one reel are adjacent strip positions, not independent draws. "Anywhere in the window" and "k times in the window" are counted over the L stops; `1 - (1 - p)^rows` is reported only as a labelled comparison.
- Reels stop independently, so events on different reels multiply and counts across reels convolve.

The analyzers are checked against exhaustive stop enumeration on a hand-built fixture, all 18,928 combinations of Classic 3x3 and all 112,847 combinations of Royal Vault reels 1-3.

## Payline and RTP mathematics

- Line pays use the game's own rule (`PaylineRule.BestRun`) through `SlotKitLineEvaluator`; nothing re-implements it.
- A payline reads one row per reel, and reels stop independently, so each reel's stops are grouped by the symbol they show on the line and the rule runs once per symbol tuple, weighted by its combinations (463,736 tuples instead of 5.2e9 evaluations for Royal Vault). Every payline sees the same per-reel odds, so all lines share one distribution.
- Paylines are correlated; their expectations are added by linearity only. Hit rate, spread and the pay distribution come from full enumeration (Classic: 18,928 combinations) or a seeded Monte Carlo estimate (Royal Vault).
- Every figure is labelled Exact analytical, Exact enumerated, Approximate analytical or Monte Carlo estimate (`CalculationMethod`).
- Checks: a hand-worked fixture, analytical = full enumeration on Classic (and the Phase 1 audit), and every Classic spin plus 20,000 sampled Royal Vault spins pay exactly what SlotKit's `WinEvaluator` pays.

## Guarantees and confidence intervals

- Every list a model or result exposes is a read-only copy (`ReadOnlyCollection`); casting it back to a list or array fails, and changing the inputs after construction does not change the model.
- Invalid input is rejected with every problem listed, never normalised: missing or duplicate symbols, unknown roles, unnamed machines, bad reel, stop, row or payline references, scatter indexes and roles, award thresholds beyond the window, duplicate awards, negative multipliers, free spins or line pays, and impossible wins reported by a line rule.
- Monte Carlo figures carry 95% intervals: a normal interval for the RTP (central limit theorem) and a Wilson score interval for the hit rate. Both list their assumptions. The RTP interval warns that outcomes rarer than about 1 in n spins are probably absent from the sample, and when one win supplies more than 1% of all pay. For rare outcomes such as top scatter awards and jackpots, use exact analysis, not the interval.

## Volatility

Volatility is measured from the payout distribution itself: the exact distribution from full enumeration, or the observed one from Monte Carlo (labelled Simulated). The standard deviation of the spin pay in total bets is the volatility measure; the Low / Medium / High / Very high bands (SD < 5, < 10, < 20, 20 and over) are this tool's convention and are printed with every classification. Two fixture games with RTP exactly 7/8 (variance 151/64 against 3087/64) test that equal RTP does not mean equal volatility. Monte Carlo runs also record the running RTP at log-spaced checkpoints for a convergence chart.

## Features

One paid spin is a small state machine: base grid, then random wilds (only when the grid paid nothing and gave no free spins), then the Treasury (judged on the final grid), jackpots on every spin, and a free spin round when the base grid awards one. Each credit is attributed to one contribution, so the contributions add up to the RTP by linearity.

- **Free spins**: free spins use the base reels, so each is an independent copy of a base spin without random wilds or Treasury. With mu = expected free spins awarded per spin (< 1), a round started with N spins plays N / (1 - mu) spins on average; Wald's identity gives the round's pay as that count times one free spin's expected pay. P(no retrigger) = (1 - P(trigger))^N.
- **Relic**: drawn uniformly from the pool and fixed for the round. The number of reels showing it is a sum of independent per-reel Bernoulli variables. It pays on top of the normal line wins. Wilds never count as the relic; the report shows what they would add if they did.
- **Treasury**: the game's shuffle-then-swap makes every order with a credit urn first equally likely, so the round is walked pick by pick, drawing without replacement. Credit sums are convolutions. Exact.
- **Random wilds**: they change the whole grid, so they need the full grid. Small machines are enumerated over every stop combination, wild count and placement. Royal Vault is sampled with a conditional estimator (the exact trigger chance times one random placement per eligible spin), which also counts the Treasury rounds whose keys the wilds burn.
- **Jackpots**: tier odds come from the jackpot symbol count and are exact. Hits per paid spin = P(tier) x (1 + free spins per paid spin). Long-run progressive RTP = rounded rate + hits x seed / bet. That is Analytical, and a range because the game drops a part credit at each win. Liability = growth x (1 - p) / p, bounded because p is only bounded. Fixed jackpots are exact. Shared pools need network data and are not analysed.
- **Gamble**: every call is fair, so it adds exactly 0.

## Not yet built

The whole-game payout variance (a compound distribution over random-length free spin rounds). See [Known limitations](SlotMathLab/KnownLimitations.md).
