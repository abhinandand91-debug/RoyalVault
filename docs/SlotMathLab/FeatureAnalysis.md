# Slot Math Lab: Feature Analysis

Features are analysed together in one state model (MathematicalModel.md), never independently: wilds feed the Treasury, free spins feed the jackpots, and each interaction is counted once.

## Free spins

- **Model:** each free spin is an independent copy of a base spin, on the base reels, at the machine's multiplier, with no random wilds and no Treasury.
- **Retriggers:** let mu = expected free spins awarded by one spin. With mu < 1, a round started with N spins plays N / (1 - mu) spins on average. By Wald's identity, its expected pay is that count times one free spin's expected pay. A machine with mu >= 1 is rejected, because its rounds would never end on average.
- **P(no retrigger) = (1 - P(trigger))^N.**
- **Free spins per paid spin** = mu / (1 - mu). Jackpots use it.
- **Relic (expanding symbol):** one regular symbol, drawn uniformly from the pool when the round starts. On each free spin it pays its line pay for the number of reels showing it, on every payline, on top of normal wins. The number of reels showing it is a sum of independent per-reel Bernoulli variables, so its distribution is exact. Wilds do not count as the relic; the report also shows what they would add if they did.

**Validated:**
- hand-worked fixture (`FeatureTests.FreeSpinsAndRelicMatchHandCounts`);
- a retrigger fixture solved by value iteration over the spins left, a method that does not assume Wald's identity, giving the same round pay 9/4 and length 27/8 (`ValidationTests.FreeSpinRoundValueMatchesADynamicProgramme`);
- SlotKit's real `SpinFlow` over 300,000 to 1,000,000 paid spins.

## Treasury

- **Trigger:** the key symbol on every key reel of the final base grid. The trigger chance before wilds is exact. Wilds that cover a key cancel a round, and that is part of the random wild estimator.
- **Round:** the game fills the urns (eyes, shields, multipliers, credit urns with weighted values), shuffles them uniformly, then swaps the first urn with a credit urn if it is not one. Urns open until an unshielded eye is found or every urn is open, and the round pays credits x (1 + multipliers found).
- **Method:** an exact pick-by-pick Markov walk, drawing without replacement. Credit sums are convolutions of the credit value distribution.
- **Outputs:** the pay distribution, expected pay, SD, maximum, P(ends on the first eye), P(ends early), P(multiplier found), P(shield found), expected credit urns opened.

**Validated:**
- hand counts;
- 200,000 draws of the game's own `TreasuryRound.Draw` for Royal Vault;
- exhaustive enumeration of every random path through `TreasuryRound.Draw` on four smaller urn sets (1,200 to 184,320 paths each): the pay and pick distributions equal the analysis exactly, fraction for fraction (`ValidationTests.TreasuryAnalysisEqualsEveryPathOfTheGamesDraw`).

## Random wilds

- **Eligibility:** a base spin whose total win is 0 and that awards no free spins. A jackpot-only spin counts as losing, as in the game.
- **Placement:** with chance c/1000, k wilds (k uniform in [min, max]) go on distinct regular cells, chosen uniformly. Lines are judged again.
- **Method:** exact enumeration over every stop, wild count and placement when the cost is under the evaluation limit. Otherwise a conditional Monte Carlo estimator: the exact trigger chance times one random placement per sampled eligible spin. Royal Vault's 259,886,641 stop combinations alone exceed the default limit of 10^8 evaluations, before wild counts and placements, so it is sampled.
- **Interaction:** the same pass counts the Treasury rounds whose keys the wilds cover.

**Validated:** sampled against enumerated on a fixture; hand counts for the wild and Treasury interaction; SlotKit's real flow.

## Progressive jackpots

- **Award:** the highest tier whose jackpot symbol count is reached, anywhere on the grid, on base and free spins.
- **Kinds:**
  - Local: this player's own pool. Royal Vault's tiers are local.
  - Fixed: an exact amount; a fixed tier with a contribution is rejected.
  - Shared: a networked pool, reported as not analysed.
- **Long-run RTP and liability:** see RTPCalculation.md.

**Validated:**
- hand counts, including the game's banker's rounding at line bet 3 (1.5 hundredths becomes 2);
- tier hit counts in the real flow;
- SlotKit's real `JackpotPool` driven through `SpinFlow` for 400,000 spins at two line bets, inside the analysed range (`ValidationTests.JackpotLongRunRtpMatchesTheGamesOwnPools`).

## Gamble

Each call is fair (even odds, double or nothing), so the expected value of gambling is exactly 0. It changes volatility, not RTP. The cap on rounds and on win size does not change a fair game's expectation.

## No double counting

- The base rows pay the grid as it stopped.
- The random wild row adds only what the changed grid pays, and only on spins that paid nothing.
- The Treasury row counts rounds on the stopped grid. The cancelled-round row removes those a wild destroys.
- Free spin rows count only spins inside rounds.
- Jackpot rows count only jackpot pay. Line rows never include it.

`DashboardTests.Rtp_Rows_Add_Up_To_The_Total_Without_Double_Counting` checks that the displayed rows add up to the total at every line bet.
