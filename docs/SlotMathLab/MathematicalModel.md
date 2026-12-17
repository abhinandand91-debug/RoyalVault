# Slot Math Lab: Mathematical Model

> **Status.** Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system, and its results are not a regulatory submission or certification.

## Probability space

- **A paid spin:** each reel stops independently at one of its L positions, all equally likely. The space is the product of the strip lengths: 18,928 for Classic 3x3, 47 x 49 x 49 x 49 x 47 = 259,886,641 for Royal Vault 5x3.
- **The window:** a reel stopped at position s shows positions s, s+1, ..., s+rows-1, wrapping at the end of the strip.
- **Random choices after the stop:** random wild placement, the Treasury shuffle, credit urn values and the relic draw are modelled with the distributions the game's code uses, read from the configuration.

## The feature state model

One paid spin is a small state machine. Each credit it pays belongs to exactly one contribution, so contributions add up to the RTP by linearity of expectation, without double counting.

1. Pay the total bet. Every progressive pool grows by its rate (in hundredths of a credit, rounded half to even, as `JackpotPool` does).
2. Stop the reels. Judge the line pays (SlotKit's rule), the scatter award and the jackpot tier on the stopped grid.
3. **Random wilds:** only on a base spin whose grid paid nothing and awarded no free spins. With chance c/1000, place k wilds (k uniform in [min, max]) on distinct regular cells chosen uniformly, then judge the lines again.
4. **Treasury:** on base spins, opens when the key symbol shows on every key reel of the final grid. Wilds placed in step 3 can cover a key, so the step-3 contribution includes the Treasury rounds it cancels (a negative term).
5. **Jackpot:** the highest tier whose symbol count is reached is paid and reset to its seed, on base and free spins alike.
6. **Free spins:** if the base grid awarded free spins, play them on the base reels at the machine's multiplier. Retriggers add spins. There are no random wilds and no Treasury during free spins. With an expanding relic, one regular symbol is drawn uniformly at the start of the round.
7. **Gamble:** optional and fair, so it adds exactly 0 to the RTP.

No state carries over between paid spins except the jackpot pools, so paid spins are independent apart from pool size. The long-run jackpot analysis handles that dependence (see RTPCalculation.md).

## Result kinds

| Kind | Meaning |
|---|---|
| Exact | Exact rational arithmetic over the whole probability space |
| Analytical | A formula under stated modelling assumptions (a long-run average), or a rounded irrational (a square root) |
| Estimated | Approximated from part of the space, with an error estimate where known |
| Simulated | Measured from simulated play, with sampling error |

A combined result takes the least certain kind of its inputs and keeps all their assumptions.

## Precision

- Probabilities, expected values and variances are exact `Rational` values.
- Credits are `long` through `CreditMath`; overflow throws.
- Streamed sample sums roll from `long` into `BigInteger` before they could overflow.
- Standard deviations, standard errors and display values are `double`, taken from exact variances.

## Wager basis

- RTP is per total bet: line bet x paylines.
- Line pays are in line bets. Scatter pays are in total bets.
- Jackpot RTP depends on the line bet, because pool growth is rounded per spin. It is reported per line bet.
