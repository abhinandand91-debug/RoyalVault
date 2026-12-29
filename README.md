# Royal Vault

A 5-reel, 20-payline slot game for Unity 6, with free spins, a pick bonus, a gamble and three progressive jackpots.
The rules are plain C#, separate from the presentation, so you can reskin it or change the maths without touching the
game flow.

**[Play it in the browser](https://xstonecold.itch.io/royal-vault)**

![Royal Vault, Emerald look](docs/screenshots/emerald_idle.jpg)

| Big win | Treasury bonus | Pay table |
|---|---|---|
| ![Big win](docs/screenshots/emerald_big_win.jpg) | ![Treasury bonus](docs/screenshots/emerald_treasury.jpg) | ![Pay table](docs/screenshots/emerald_paytable.jpg) |

> The Anubis guardian in these pictures and the game's sounds are licensed, so they are not in this repository. The game
> runs without them. See the [credits](docs/Credits.md).

## Run it

1. Open the project in Unity **6000.3.10f1**.
2. Open `Assets/RoyalVault/Scenes/Boot.unity` and press Play.

`Game_Classic3x3.unity` plays a 3 x 3 machine with the same code. **Royal Vault > Build Everything** rebuilds the game in
the Noir Riviera look. **Build Everything (Emerald look)** and **Build Everything (Art Deco look)** rebuild it in the
other two.

## What's in it

- **Two machines and three looks** from the same code.
- **Features:** expanding-symbol free spins, random wilds, a Treasury pick bonus, a gamble and three jackpots.
- **About 95.5% RTP** on the 5 x 3 machine, checked by simulation in the tests.
- **Slot Math Lab:** an editor window for hit rate, volatility and RTP by feature.
- **UI Toolkit and uGUI together:** the console and pay table use UI Toolkit; the reels and effects use uGUI.

## Reusable parts

| Folder | What it does | Depends on |
|---|---|---|
| `Assets/SlotKit` | Slot rules, sessions, jackpots and maths analysis | Nothing, not even UnityEngine |
| `Assets/GameKit` | Dialogs, motion, UI Toolkit controls and skins | uGUI, TextMeshPro, PrimeTween |
| `Assets/RoyalVault` | This game | Both of the above |

## Documentation

- [Make it your own](docs/MakeItYourOwn.md): change the art, maths, sound and features
- [Architecture](docs/Architecture.md)
- [Features in detail](docs/Features.md)
- [Game maths](docs/Maths.md) and [Slot Math Lab](docs/SlotMathLab.md)
- [GameKit UI](docs/GameKitUi.md)
- [Coding standards](docs/CodingStandards.md)

## Using it for a real game

Royal Vault suits a social casino game once you add your own art, backend and store setup. It is not a certified
real-money product, because the device decides the results. The [guide](docs/MakeItYourOwn.md#before-you-release) lists
what is missing.

## Licence

Code: [MIT](LICENSE). Fonts: SIL Open Font License. Art and audio sources are in the [credits](docs/Credits.md).
