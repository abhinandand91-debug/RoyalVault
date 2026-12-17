# Slot Math Lab: Known Limitations

> **Status.** Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system, and its results are not a regulatory submission or certification.

This analysis is a calculation from the game's configuration, checked by independent methods and by simulation. It is **not** a mathematical certification, a regulatory submission or a statement of production readiness. Passing tests show that the implementation agrees with its checks, not that the checks cover every case.

## Mathematics

| Limitation | Effect | Mitigation |
|---|---|---|
| Royal Vault's random wilds are sampled (its 2.6e8 stop combinations, times wild counts and placements, exceed the 10^8 evaluation limit) | Their RTP is Simulated, with a 95% interval of about +-0.03 percentage points (2,000,000 samples) | Raise the sample count; exact enumeration is used automatically for small machines |
| Whole-game payout variance (a compound distribution over random-length free spin rounds) is not computed | No exact whole-game SD or volatility | Base-game volatility is exact (Classic) or simulated (Royal Vault); whole-game spread is measured by simulation |
| Royal Vault's base-game hit frequency, SD and pay distribution are not exact | Too many outcomes (2.6e8 x 20 lines) to enumerate under the default limit | Monte Carlo with intervals; Classic is exact |
| Progressive jackpot RTP is long-run, at a constant bet | One session's jackpot return depends on the pools' starting values | Reported as an Analytical range, per line bet |
| Shared (networked) jackpots | Not analysed | Needs network-wide data |
| Jackpot RTP assumes one player at one constant line bet | Mixed-bet play changes the effective rate | Reported per line bet |
| Gamble assumed fair | Correct for SlotKit's `GambleSession` | Re-check if the gamble rules change |
| The Royal Vault Treasury (12 urns) is not exhaustively enumerated through the game's draw (12! orders) | The exact walk is checked exhaustively on smaller urn sets, and statistically on the real one | — |
| The relic pays across non-adjacent reels | Matches the code as it stands | If the design intends adjacent reels only, the game and the analysis must both change |

| Shared jackpots are not simulated | Returns including jackpots are not reported for a machine with a shared tier | A network model would be needed |
| Whole-game statistics are Simulated | Rare long rounds dominate; the interval is approximate | Run more paid spins; compare seeds |

## Engineering

| Limitation | Effect |
|---|---|
| Math Lab compiles into `SlotKit.Core`, so its code is included in player builds | Measured: Math Lab is 228 KB of the 246 KB `SlotKit.Core.dll` (about 86% of its IL). The code is never called at runtime; how much a player build keeps depends on stripping, and a player build was not measured. See the migration plan in Architecture.md. |
| The dashboard's default analysis samples 1,000,000 random-wild placements | Opening Royal Vault was observed to finish within about 25 seconds on this Mac (one observation, not a benchmark), on a background thread; the Editor stays responsive |
| Simulation summaries survive a domain reload; their charts do not | A restored run says it needs a new run for charts |
| `SampleMoments` keeps exact BigInteger sums | Correct at any size, at some allocation and CPU cost per sample |
| The line evaluator is not documented as thread-safe | Each background job builds its own model; nothing is shared |
| Machine assets are found with `AssetDatabase` in the Editor only | The dashboard needs the Editor; the engine itself does not |

## What was not verified

- Player builds on device, or the effect of Math Lab on build size and stripping.
- The dashboard at very small window sizes, and with UI scaling other than the default.
- Behaviour with a machine asset edited while an analysis runs (the analysis uses the snapshot taken when it started; press Reload machines).
