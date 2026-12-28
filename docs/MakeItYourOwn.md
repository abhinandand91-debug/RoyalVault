# Make it your own

How to turn Royal Vault into a different slot game. Each step leaves you with a playable game.

## 1. Replace the art

Keep the file names, then run **Royal Vault > Build Everything**.

| What | Noir Riviera look | Emerald look | Art Deco look |
|---|---|---|---|
| Symbols | `Art/Noir/Symbols` | `Art/Emerald/Symbols` | `Art/Symbols` |
| Motion-blurred symbols | `Art/Noir/Symbols/Blur` | `Art/Emerald/Symbols/Blur` | `Art/Symbols/Blur` |
| Background and frame | `Art/Noir/Environment` | `Art/Emerald/Environment` | `Art/Machine` |
| Coins, gems and panels | `Art/Noir/UI` | `Art/Emerald/UI` | `Art/UI` |

All folders are under `Assets/RoyalVault`. The builder draws the files in `Art/Generated`, so change its code rather than
those pictures. Texture sizes must be multiples of 4 to compress.

The Noir Riviera pictures are drawn by code: change `Tools/NoirArt/*.mjs`, then run `node Tools/NoirArt/build.mjs`. It
needs Google Chrome.

## 2. Change the colours and fonts

- **Console, jackpots, pay table and toast:** edit the stylesheets in `Assets/RoyalVault/UI`.
- **Everything else:** change the theme and skin values in `Editor/RoyalVaultBuilder*.cs`. Each build writes those
  assets again, so edits made to them in the Inspector are lost.

## 3. Change the machine

`Data/RoyalVault_5x3.asset` holds the symbols, pays, reel strips, paylines, scatter awards and jackpots. Builds keep your
edits. If you add or rename a symbol id, update `SymbolArts` in the builder too, so it can find the art.

After any change:

1. Simulate the machine from its Inspector to see the return to player (RTP).
2. Study hit rate and volatility in **Royal Vault > Slot Math Lab**.
3. Run the EditMode tests. They hold the shipped machines to a target RTP, so move the target if you meant to change it.

## 4. Add sound

Put audio files in `Assets/RoyalVault/Art.Private/Audio`, named after their moment (`ReelStop_01`, `BigWin`,
`Music_Base`), and build. The names are listed in [Features](Features.md#sound).

## 5. Add a feature

Implement `ISlotFeature` and add it to the pipeline in `GameBootstrap`.
`FlowTests.NewFeature_PlugsInWithoutChangingTheFlow` is a small working example.

## Before you release

- **Backend:** the device decides and saves results, credits and jackpots, so a player can tamper with them. Purchases or
  shared jackpots need a server that decides the result.
- **Real money:** this is not a certified gambling product. It would need server-side results, a certified random number
  generator, lab-tested maths and a licence in every market.
- **Testing aids:** turn off *Showcase Wins* on `GameBootstrap`. It lands chosen results.
- **Not included:** accounts, purchases, analytics, ads and localisation.
