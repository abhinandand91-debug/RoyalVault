# Slot Math Lab: Simulation Methodology

Simulation measures the game; it does not prove it. Every simulated figure is labelled Simulated and comes with a 95% interval and the seed that reproduces it.

## Random source

- `SeededRandomSource`: SplitMix64, with unbiased bounded integers by rejection.
- The same seed always gives the same run. Runs are not cryptographic and make no security claim. `UnityEngine.Random` is never used.
- Tests that drive SlotKit's own `SpinFlow` use SlotKit's `SeededRandom` (System.Random), as the game does.

## Samplers

| Sampler | What it plays | Gives |
|---|---|---|
| `MonteCarloBaseGame.Run(machine, spins, seed, control)` | Independent uniform reel stops, line and scatter pays | RTP, hit rate, SD, maximum win, the observed pay distribution, convergence checkpoints |
| `FeatureGameSimulator.Run(machine, features, lineBetIndex, paidSpins, seed, control)` | The feature state model step by step: random wilds, Treasury draw, free spin rounds with retriggers and relic, jackpot pools in hundredths of a credit | RTP without jackpots, per-feature shares, trigger counts, jackpot hits |
| `RandomWildAnalyzer` (Monte Carlo mode) | A conditional estimator: the exact trigger chance times one random placement per eligible spin | Random wild RTP and the Treasury rounds the wilds cancel |

## Intervals

- **RTP:** a normal interval, mean +- 1.96 standard errors (central limit theorem). It warns that outcomes rarer than about 1 in n spins are probably missing from the sample, and when a single win supplies over 1% of all pay.
- **Hit rate:** a Wilson score interval.
- **Free-spin cycles:** a paid spin and every free spin it leads to form one sample, so the interval accounts for the correlation inside a round.

## Convergence

The base-game sampler records the running RTP and its 95% band at log-spaced checkpoints. The dashboard draws them against the exact RTP.

## Progress and cancellation

- `SimulationControl` is optional. Every 4,096 spins it publishes the number of completed spins, and it throws `OperationCanceledException` once cancellation is requested.
- With a control or without one, the same seed gives identical results (`DashboardTests.Progress_Reaches_Total_And_Does_Not_Change_Results`).

## Comparing with theory

The dashboard's run table puts each run beside the figure it estimates and says whether that figure lies inside the run's 95% interval:

- the exact base-game RTP, for base-game runs;
- the RTP without jackpots, for full-game runs.

Tests use 4.5 standard errors, so a correct model fails less than about 1 time in 100,000.

## Statistical checks in the test suite

| Check | Samples |
|---|---|
| Royal Vault base game vs exact RTP | 1,000,000 spins |
| Treasury: game's draw vs exact walk | 200,000 rounds |
| Random wilds: sampled vs enumerated (fixture) | Seeded sample |
| Whole game: SlotKit `SpinFlow` and Math Lab state model vs analysis (fixtures, Classic, Royal Vault) | 300,000 to 1,000,000 paid spins |
| Free spin rounds and jackpot hits per tier vs expected counts | Poisson spread, floor of 3 |
| Jackpot pools: game vs long-run range | 400,000 spins per line bet |
