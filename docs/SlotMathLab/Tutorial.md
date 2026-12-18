# How Slot Maths Works: A Tutorial for New Joiners

This walks you through the mathematics of a slot machine using **Royal Vault's real configuration**, then has you check each idea yourself in the Slot Math Lab dashboard. Allow about an hour. You need no maths beyond fractions and averages.

> Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system.

Every number below comes from `MachinePresets.RoyalVault5x3()` or from the analysis of it. If a number here ever disagrees with the dashboard, the dashboard is right and this page is out of date.

---

## 1. A slot machine is a set of reel strips

Royal Vault has **5 reels** and shows **3 rows**. Each reel is a **strip**: a fixed loop of symbols. The strips are 47, 49, 49, 49 and 47 symbols long.

A spin picks one **stop** per reel, uniformly at random. The stop is the strip position shown in the top row; the next two positions fill the rows below (wrapping round the end of the loop). That 5 x 3 picture is the **window**.

So every spin is one of

> 47 x 49 x 49 x 49 x 47 = **259,886,641** equally likely stop combinations.

That count is the whole universe of base-game outcomes. Everything else is counting inside it.

**Key idea:** the odds come from the strips, not from the art or the animation. Change a strip and you change the maths.

## 2. The chance of a symbol

Reel 1 has 47 positions, and **gold bars** appear on 2 of them. So the chance that reel 1 shows gold bars in one particular row is

> 2 / 47 = 4.26%.

The chance it shows them **anywhere in its 3-row window** is higher, because three positions are visible. When a symbol never appears twice within three consecutive positions, that is 3 x 2 / 47 = 12.8%.

Reels are independent, so chances on different reels multiply.

## 3. Paylines and line pays

Royal Vault has **20 paylines**: fixed paths through the window, one row per reel. The player picks a **line bet**; the **total bet** is 20 x the line bet.

A line pays when the same symbol runs from reel 1 to the right, three or more long. Wilds stand in for regular symbols. Pays are **multiples of the line bet**. For gold bars they are 85, 290 and 1,400 for 3, 4 and 5 in a row.

**Worked example: five gold bars on one line, no wilds.** Each reel has 2 gold bars:

> (2/47) x (2/49) x (2/49) x (2/49) x (2/47) = 32 / 259,886,641, about 1 in 8.1 million.

It pays 1,400 line bets. Its **contribution** to the return is probability x pay = 0.000172 line bets per line, per spin.

Do that for every symbol, every length, every line (and with wilds counted properly), add it all up, and you have the **line RTP**. The lab does exactly this, by counting every combination: **68.50%** of the total bet.

## 4. Scatters

A **scatter** pays wherever it lands, not on a line. Royal Vault's scatter is the **vault seal**: one on each strip, so each reel shows it with chance 3/47 or 3/49.

Counting seals across the five reels gives:

| Seals | Chance | Pays (total bets) | Free spins |
|---|---:|---:|---:|
| 3 | 0.2122% | 2 | 8 |
| 4 | 0.00704% | 10 | 12 |
| 5 | 0.0000935% | 50 | 20 |

**Scatter RTP** = 0.2122% x 2 + 0.00704% x 10 + 0.0000935% x 50 = **0.50%**.

Three or more seals land about **1 in 456** spins, and that also starts free spins.

## 5. RTP: return to player

**RTP** is the average share of the bet the game pays back over a very long run.

> RTP = expected pay per spin / total bet

If the RTP is 95%, then on average every 100 credits bet return 95. The other 5% is the **house edge**. One session can be far above or below that; RTP only describes the long run.

**Royal Vault's base game alone returns 69.00%** (68.50% lines + 0.50% scatter). That looks low, but it is deliberate: the features pay the rest.

| Contribution | RTP | Kind |
|---|---:|---|
| Base game (lines + scatter) | 69.003% | Exact |
| Random wilds | 8.767% | Simulated (too many cases to count) |
| Treasury (after wilds that cancel it) | 4.305% | Exact |
| Free spins | 9.975% | Exact |
| **Total without jackpots** | **92.050%** | 95%: 92.010% to 92.090% |
| Progressive jackpots (long run) | 3.175% to 3.177% | Analytical |
| **Total** | **about 95.23%** | |

Two rules make this table honest:

- **One denominator.** Every row is credits paid per *paid* spin divided by that spin's total bet. Free spins cost nothing, so they never add to the bets; their pay is credited to the paid spin that triggered them.
- **Nothing counted twice.** Each credit of pay belongs to exactly one row. For example, random wilds only count the *extra* pay they create on spins that would otherwise have lost.

## 6. Hit frequency and volatility

RTP says *how much* comes back. It says nothing about *how* it comes back.

- **Hit frequency**: the share of spins that pay anything. Royal Vault's base game pays on about **27%** of spins.
- **Volatility** (standard deviation): how spread out the pays are. Royal Vault's base game has a standard deviation of about **2.1 total bets** per spin; with features included it is much higher, because rare free spin rounds and jackpots pay big.

Two games with the same 95% RTP can feel completely different: one pays small amounts often (low volatility), the other pays nothing for long stretches then something large (high volatility).

## 7. The features

| Feature | When | What the maths does |
|---|---|---|
| **Random wilds** | 20 in 1,000 base spins that would have lost | 2 or 3 wilds land on random cells and the lines are judged again. There are too many placements to count for Royal Vault, so the lab samples them. |
| **Treasury** | A vault key on reels 1, 3 and 5: about **1 in 501** spins | 12 urns: credits, 2 eyes, 1 shield, 1 multiplier. The player opens urns until an unshielded eye. The lab walks every possible pick order exactly. |
| **Free spins** | 3+ seals: about **1 in 456** spins | 8, 12 or 20 free spins, which can retrigger. Wald's identity turns "rounds of random length" into an exact average. A random *relic* symbol also expands across reels. |
| **Jackpots** | 3, 4 or 5 crowns anywhere | MINOR, MAJOR, GRAND. 1.5% of every paid bet feeds the pools. In the long run all of that is paid back, plus the seed the operator puts in after each win, which is why jackpots are worth about 3.18%. |
| **Gamble** | Optional, after a win | Double or nothing at fair odds, so it changes volatility and leaves RTP unchanged. |

## 8. Exact, analytical, estimated, simulated

Every figure in the lab carries a badge. Learn these four words; they are the most important habit in slot maths.

| Badge | Meaning | Example |
|---|---|---|
| **Exact** | Counted over every outcome, as a fraction, no rounding | Base-game RTP 69.0027% |
| **Analytical** | A proven formula with a stated assumption | Jackpot long-run RTP |
| **Estimated** | Calculated from a sample, with a stated error | Standard error of a mean |
| **Simulated** | Measured by playing many random spins | Whole-game volatility |

Never present a simulated number as exact.

## 9. Monte Carlo: checking by playing

When counting is impossible, play the game millions of times with a fixed **seed** (the same seed always replays the same spins) and average. The result comes with a **95% confidence interval**: a range that, in 95 of 100 runs, contains the true value.

The interval shrinks with the square root of the number of spins: four times the spins halve it. For Royal Vault:

- 1,000,000 base-game spins give about +-0.4 percentage points.
- 500,000 whole-game spins give about +-1.3 points, because rare free spin rounds and jackpots add a lot of spread.

The lab cross-checks itself this way: the exact analysis, its own simulator and SlotKit's real spin code must all agree within their error.

---

## 10. Hands-on: check it yourself

Open **Royal Vault > Slot Math Lab**. Royal Vault is selected by default.

1. **Overview.** Find the stop combinations (259,886,641) and the base-game RTP (69.0027%). Note each badge.
2. **Reel Analyzer.** On reel 1, find gold bars: count 2, Probability 4.26% (one row), Visible 12.77% (anywhere in the window). Drag the stop slider and watch the window change.
3. **Paytable Analyzer.** Find gold bars' 5-of-a-kind pay (1,400) and its share of RTP. Which symbol contributes most? Is it the one that pays most?
4. **Theoretical RTP.** Find each row of the table in section 5. Check they add up to the total.
5. **Bonus Features.** Find the Treasury trigger (about 1 in 501) and the free spin trigger (about 1 in 456).
6. **Simulation.** Run a base-game simulation of 1,000,000 spins with seed 1. Is the exact RTP (69.0027%) inside the 95% interval? Run it again with seed 1: you get identical numbers. Try seed 2: slightly different numbers, same conclusion.
7. **Simulation, full game.** Switch the mode to *Full game* and run 500,000 spins. Compare its RTP with 92.05%.
8. **Volatility.** Compare the base-game standard deviation with the whole-game one from your full-game run. Why is the whole game wider?
9. **Jackpot Analysis.** Change the line bet in the sidebar. Which figures change and which do not?
10. **Reports.** Generate the feature report and skim it. This is what a maths review reads.

## 11. Common mistakes

- **Judging RTP from one session.** A thousand spins tell you almost nothing; see the interval sizes in section 9.
- **Counting free spins as bets.** They are free. Their pay belongs to the paid spin that triggered them.
- **Adding a feature twice.** If wilds turn a loss into a Treasury, the Treasury pay is not also a wild pay.
- **Editing a strip and trusting the old numbers.** Any change to strips, pays, paylines or feature rules needs the analysis re-run (press *Reload machines*).
- **Calling a simulated number exact.** Check the badge.

## 12. Glossary

| Term | Meaning |
|---|---|
| Strip | The fixed loop of symbols on one reel |
| Stop | The strip position a reel lands on |
| Window | The symbols visible after a spin (5 x 3) |
| Payline | A fixed path through the window that can pay |
| Line bet / total bet | Bet per line; total bet = line bet x 20 lines |
| Scatter | A symbol that pays anywhere, not on a line |
| Wild | A symbol that stands in for regular symbols |
| RTP | Long-run share of bets paid back |
| House edge | 100% minus RTP |
| Hit frequency | Share of spins that pay anything |
| Volatility | How spread out the pays are (standard deviation) |
| Seed | The number that fixes a simulation's random spins |
| Confidence interval | The range a sampled figure's true value is likely in |

## Next

- [Usage guide](UsageGuide.md): every dashboard section.
- [Mathematical model](MathematicalModel.md) and [RTP calculation](RTPCalculation.md): the formulas in full.
- [Feature analysis](FeatureAnalysis.md): how each feature is modelled and validated.
