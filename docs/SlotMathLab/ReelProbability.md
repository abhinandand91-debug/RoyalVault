# Slot Math Lab: Reel Probability

## Single reel

For a reel of length L on which a symbol appears n times:

- P(a given row shows the symbol) = n / L. This is the same for every row, because each stop is equally likely and the window shifts with it.
- P(the window shows it at least once) = (number of stops whose window contains it) / L. It is counted over the L stops, not computed as 1 - (1 - n/L)^rows, because a reel's rows are adjacent strip positions, not independent draws. The independent-rows figure is reported only as a labelled comparison.
- The distribution of how many times the window shows the symbol is also counted over the L stops.

## Across reels

Reels stop independently, so:

- Events on different reels multiply.
- Counts across reels (scatters anywhere, jackpot symbols anywhere) are the convolution of the per-reel count distributions.
- A payline reads one row per reel. Each reel's stops are grouped by the symbol they show on that row, so the line rule runs once per symbol tuple, weighted by its number of stop combinations.

## Validation

| Check | Method | Result |
|---|---|---|
| Hand-built fixture: two adjacent A's, an A wrapping round the strip end, a reel exactly one window long | Worked by hand | Equal (`ReelAnalyzerTests`) |
| Classic 3x3, all 18,928 combinations | Exhaustive enumeration | Equal |
| Royal Vault reels 1 to 3, all 112,847 combinations | Exhaustive enumeration | Equal |
| Royal Vault, every window | Phase 1 audit figures | Equal |

## In the dashboard

The **Reel Analyzer** section shows:

- each strip as a vertical list;
- each symbol's count, row probability and visible probability;
- a stop slider that shows the window every reel would display at that stop.
