# Slot Math Lab: RTP Calculation

> **Status.** Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system, and its results are not a regulatory submission or certification.

RTP = expected pay per paid spin / total bet. The total bet is line bet x paylines. Expected values add by linearity even when the parts are correlated, so the RTP is the sum of separately computed contributions. The feature state model (MathematicalModel.md) assigns every credit to exactly one contribution.

## Contributions

| Contribution | How | Kind |
|---|---|---|
| Base-game line pays | For each payline, group each reel's stops by the symbol shown on the line, run SlotKit's `PaylineRule.BestRun` once per symbol tuple, weight by combinations. Paylines share per-reel odds, so all lines share one distribution. | Exact |
| Scatter pays | Distribution of scatters anywhere = convolution of per-reel window counts; the highest award reached pays. | Exact |
| Random wilds | What the changed grid pays on an eligible (zero-pay, no free spin) spin. Enumerated over every stop, wild count and placement when affordable, otherwise conditional Monte Carlo. | Exact or Simulated |
| Treasury | P(keys on the stopped grid) x E[round pay] | Exact |
| Treasury cancelled by random wilds | Rounds whose keys a placed wild covers, a negative term in the same estimator as the wilds | Exact or Simulated |
| Free spins | Rounds per paid spin x expected round pay (Wald's identity, FeatureAnalysis.md) | Exact |
| Gamble | Fair: exactly 0 | Exact |
| Progressive jackpots | Long run at a constant bet: rounded rate + hits per paid spin x seed / total bet, a range (below) | Analytical |
| Fixed jackpots | Hits per paid spin x fixed amount / total bet | Exact |
| Shared jackpots | Need network data | Not analysed |

## Progressive jackpot accounting

Per paid spin, the pool grows by round-half-even(total bet x rate) hundredths of a credit. A win pays the pool's whole credits and resets it to the seed, dropping any part credit. In the long run, at a constant bet:

- Upper bound: everything contributed comes back, plus the seed on every hit. RTP = growth per spin / total bet + hits per paid spin x seed / total bet.
- Lower bound: the same, less up to 99/100 of a credit dropped on each hit.
- Hits per paid spin = P(tier) x (1 + free spins per paid spin), because jackpots also pay during free spins.
- Outstanding liability (the expected pool above seed) = growth x (1 - p) / p, with p bounded by P(tier) <= p <= hits per paid spin.

This is long-run behaviour, labelled Analytical: one session's jackpot pay depends on where the pools stood when it began.

## Royal Vault results (default line bet 5, from the Phase 7 analysis)

| Contribution | RTP |
|---|---:|
| Base-game line pays (exact) | 68.5032% |
| Scatter pays (exact) | 0.4996% |
| Random wilds (Monte Carlo, 2,000,000 samples) | 8.7953% (95%: 8.7665% to 8.8241%) |
| Treasury on the stopped reels (exact) | 4.3303% |
| Treasury rounds cancelled by wilds (Monte Carlo) | -0.0265% |
| Free spins (exact) | 9.9755% |
| Gamble | 0% |
| Total without jackpots | 92.0773% (95%: 92.0485% to 92.1061%) |
| Jackpots (long run, analytical range) | 3.1748% to 3.177% |
| Total | 95.2521% to 95.2543% |

The total depends on the line bet, through the jackpot seeds: 101.95% at line bet 1, 93.66% at line bet 100. The README's "about 95.5%" is not confirmed by this analysis at any single bet.

The Total RTP is a calculation from the configuration. It is not a certification. See KnownLimitations.md.

## Same denominator, counted once

Every contribution is credits returned per paid spin divided by the total bet of that paid spin. Free spin, Treasury and jackpot pays are attributed to the paid spin that led to them, so free spins never add to the denominator. `FullGameTests.WholeGameStatisticsRestateTheRunsOwnTallies` checks that the simulated series equals the sum of the feature tallies over the amount wagered and that jackpot pay appears only in the series including jackpots.

## Multi-seed reconciliation

`FeatureTests.RoyalVaultReconcilesAcrossIndependentSeeds` compares the analysis with four seeds of Math Lab's state model (500,000 paid spins each) and three seeds of SlotKit's real spin flow (300,000 each). Every run and the inverse-variance pooled result must lie within 4.5 standard errors of the analysed RTP without jackpots. Its table is printed to the test log. Jackpot pay in finite runs is not compared with the long-run range, because the pools start at their seeds.

## Validation

| Check | Result |
|---|---|
| Classic 3x3: analytical line and scatter RTP vs all 18,928 combinations | Equal, exactly |
| Every Classic spin, and 20,000 sampled Royal Vault spins: Math Lab pay vs SlotKit `WinEvaluator` | Equal |
| Royal Vault base game: 1,000,000-spin Monte Carlo vs the exact RTP | Inside the 95% interval |
| Royal Vault whole game: SlotKit's real `SpinFlow` (1,000,000 paid spins) and the Math Lab state model vs the analysis | Within 4.5 standard errors (test), and inside the 95% interval in the recorded run |
| Jackpot fixture: SlotKit's real pools over 400,000 spins at line bets 1 and 3 vs the analysed range | Within 4.5 standard errors of the range (`ValidationTests`) |
| Dashboard: RTP rows add to the total with no row counted twice | Equal (`DashboardTests`) |
