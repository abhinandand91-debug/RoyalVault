# GameKit hybrid UI

GameKit supports UI Toolkit next to uGUI, in one draw and input order. This page lists only what is implemented.

| Drawn with | Screens |
|---|---|
| UI Toolkit | Console HUD, jackpot plaques, message toast, pay table |
| uGUI | Reels and machine, guardians, effects, spin button, gamble offer, seal meter, loading screen and every other dialog |

GameKit knows nothing about slots or Royal Vault. Sections marked "(Royal Vault)" describe how this game uses it.

## Pieces

| Piece | Where | What it does |
|---|---|---|
| `UiLayers` | `GameKit/Runtime/Hybrid` | Sort orders shared by canvases and panel settings: Background 0, Machine 100, Hud 200, Fx 300, Overlay 400, Modal 500, Toast 600. An element just above its layer uses the layer + 1. |
| `PanelSlotAnchor` | `GameKit/Runtime/Hybrid` | Keeps a uGUI `RectTransform` over a UI Toolkit element every frame. It sets the element's anchors and size. |
| `UiSkin` | `GameKit/Runtime/Hybrid` | One look's shared styling: the palette, the four TextMeshPro fonts and the look's UI Toolkit stylesheet. |
| `GameKit.uss` | `GameKit/UI` | Neutral defaults for the `--gk-*` colour variables, and the base styles of the Toolkit controls (press and disabled states). |
| `CreditReadout` | `GameKit/Runtime/Toolkit` | A caption over a credit value. `Set(amount, seconds)` rolls from what is shown; `Roll(from, to, seconds)` starts from `from`. Linear, like `CountingText`. |
| `BetStepper` | `GameKit/Runtime/Toolkit` | Minus and plus around a caption and a value. Raises `DownPressed` / `UpPressed`; `SetLimits(down, up, enabled)` disables a side. It never changes a bet itself. |
| `PillButton` | `GameKit/Runtime/Toolkit` | A label and an optional icon. Raises `Clicked`. |
| `IconButton` | `GameKit/Runtime/Toolkit` | A round button with an icon. Raises `Clicked`; `Dimmed` fades the icon to 35%. |
| `JackpotPlaque` | `GameKit/Runtime/Toolkit` | A prize's name and live value (a `CreditReadout`) on a plaque with an optional edge and icon. `Pulse()` swells it to 1.08 and back four times; `Finish()` stops at rest. |
| `ToolkitToast` | `GameKit/Runtime/Toolkit` | A message on a pill (`Text`). It never takes a click. `MessageToast` shows it. |
| `ToolkitMotion` | `GameKit/Runtime/Toolkit` | `Play(preset, element)` plays a `MotionPreset` on a UI Toolkit element: fade, scale, move and rotate, with the same directions as uGUI. `Fade` fades one element. |
| `ToolkitDialogView` | `GameKit/Runtime/Dialogs` | Base class for a dialog drawn in its own panel. A subclass supplies `Element`; opening, motions, order and closing work as for any `DialogView`. |
| `ToolkitPanel` | `GameKit/Runtime/Toolkit` | `Attach(document, element)` adds a view's element to a `UIDocument`. Call it from `OnEnable` and `Start`: the document may have no root at the first call. |
| `ToolkitPress` | `GameKit/Runtime/Toolkit` | Makes an element clickable and gives it the `gk-pressable` class: pressed scale 0.93 and darker tint, dimmed when disabled, as `UiFactory.PressButton`. |
| `GameKitTheme.tss` | `GameKit/UI` | The theme for GameKit panel settings: Unity's default theme plus `GameKit.uss`. |
| `ArtDeco.uss`, `Emerald.uss`, `Noir.uss` | `RoyalVault/UI` | Each look's `--gk-*` colours (on `.gk-skin`) and its typefaces (`.gk-font-display`, `-heading`, `-label`, `-body`). |

### `PanelSlotAnchor` usage

```csharp
PanelSlotAnchor anchor = PanelSlotAnchor.Attach(spinButton, canvas);
anchor.Follow(slot);
```

- `Attach` is called once, when the object is built.
- `Follow(slot)` is called at run time with the slot element. Pass null to stop following.
- It measures with `Canvas.pixelRect`, not `Screen`. In the Editor, `Screen` can report a different size outside the player loop.
- The panel and the canvas must cover the same screen.

### Palette roles

The palette uses role names, so another game can use them.

| `UiSkin` field | USS variable | Royal Vault name (`ThemeDefinition`) |
|---|---|---|
| `primary` | `--gk-primary` | `gold` |
| `highlight` | `--gk-highlight` | `paleGold` |
| `text` | `--gk-text` | `ivory` |
| `mutedText` | `--gk-muted-text` | `dimGold` |
| `background` | `--gk-background` | `ink` |
| `surface` | `--gk-surface` | `surface` |
| `accent` | `--gk-accent` | `accent` |

## Royal Vault wiring

- **Build Everything** makes one skin per look and points the theme at it:
  - `Data/RoyalVault_Skin.asset` for Art Deco
  - `Data/RoyalVault_Emerald_Skin.asset` for Emerald
  - `Data/RoyalVault_Noir_Skin.asset` for Noir Riviera
- The skin owns the colours and fonts. `ThemeDefinition`'s old names (`gold`, `paleGold`, `ivory`, `dimGold`, `ink`, `surface`, `accent`, `displayFont`, `headingFont`, `labelFont`, `bodyFont`) still exist, but only forward to `theme.skin`, so existing code is unchanged. New code reads `theme.skin`.
- A theme without a skin throws an error that says to run Build Everything for that look.
- `HybridUiTests.EachLookStylesheetMatchesItsSkin` (PlayMode) checks that each look's stylesheet resolves to the skin's colours, and to the same TTF as each TextMeshPro font. When you change a colour in the builder, change the look's `.uss` too.

## Toolkit controls

- Each control is a `[UxmlElement]` that builds and owns its children; nothing looks children up by name.
- They take plain values (`long`, `string`, `bool`) and raise C# events. None knows about slots or Royal Vault.
- USS class names follow `gk-<control>__<part>` (for example `gk-bet-stepper__minus`). The game's stylesheets size and place the parts and give them art.
- Which typeface a control part uses is up to the skin stylesheet: Royal Vault maps `gk-credit-readout__value`, `gk-bet-stepper__value` and `gk-pill-button__label` to the heading font, and the two captions to the label font.

## Draw order

| Order | What |
|---|---|
| 0 (root canvas) | Background, machine, guardians, logo |
| 200 (`UiLayers.Hud`) | HUD panel: console and jackpots |
| 201 | Console canvas: spin, gamble offer, seal meter |
| 300 (`UiLayers.Fx`) | Flame clash, guardian fire, Emerald win strip |
| 499 and up | Dialog backdrop, then dialogs |
| 600 (`UiLayers.Toast`) | Message toast panel |

- When a dialog opens, `DialogManager` places it two above the topmost open dialog (500 for the first), and puts the backdrop's canvas one below the topmost dialog with a backdrop. It does the same for canvases and panels.
- A uGUI dialog is ordered only when the builder calls `DialogView.SetupSorting(canvas)`, and the backdrop only after `DialogManager.SetupSorting(backdropSortingCanvas, firstDialogOrder)`. Without those calls, dialogs stack by sibling order.

## The console HUD (Royal Vault)

| Piece | Where | What it does |
|---|---|---|
| `RoyalVaultHud` | `RoyalVault/Unity/Views` | The HUD element: Art Deco bar and spin socket, Emerald deck, balance and win readouts, divider, bet stepper, auto, menu, sound, and three empty slots (`spin-slot`, `gamble-slot`, `seal-slot`). |
| `RoyalVaultHud.uss` | `RoyalVault/UI` | Shared frame: a full-width band through the middle of the screen with an origin at its centre, so every control is placed by the same centre-relative numbers as the old uGUI console. |
| `ArtDecoHud.uss`, `EmeraldHud.uss`, `NoirHud.uss` | `RoyalVault/UI` | Each look's positions (converted 1:1 from the builder's `ConsoleLayout`) and art: pill and ring textures, 9-sliced with `-unity-slice-*`. |
| `ArtDecoTheme.tss`, `EmeraldTheme.tss`, `NoirTheme.tss` | `RoyalVault/UI` | The HUD panel's theme: Unity's default theme, `GameKit.uss`, the look's skin stylesheet, `RoyalVaultHud.uss` and the look's HUD stylesheet. |
| `RoyalVault_HudPanel.asset`, `RoyalVault_Emerald_HudPanel.asset`, `RoyalVault_Noir_HudPanel.asset` | `RoyalVault/Data` | Made by Build Everything: scale with screen size, 1920 x 1080, Expand (like the game's `CanvasScaler`), sort order `UiLayers.Hud`, the look's theme. |

- `ConsoleView` keeps its public API (events, `SetBalance`, `ShowWin`, `ClearWin`, `SetWin`, `OfferGamble`, `SetBet`, `SetFreeSpins`, `SetAuto`, `SetControls`, `SetSoundOn`, `SpinButtonRect`), so `RoundController`, `SoundDirector`, `WinPresenter`, `TreasuryStep` and `GameBootstrap` are unchanged. Only its builder-only `Setup*` methods changed.
- `ConsoleView` creates the `RoyalVaultHud` and adds it to the `Hud` object's `UIDocument` once that document has a root.
- Spin, the gamble offer and the seal meter stay uGUI, on the `Console` canvas at `UiLayers.Hud + 1`. Each has a `PanelSlotAnchor` that follows its HUD slot. They stay uGUI because of the spin label's gradient, the additive glows, and the uGUI `Button` named "Gamble" that `ShowcaseTests` and `ScreenshotTests` press.

## The jackpot plaques (Royal Vault)

- `RoyalVaultJackpots` holds three `JackpotPlaque`s: centre, left and right. It is a second element in the HUD's panel, so there is still one panel.
- `JackpotPanelView` keeps `Bind`, `Celebrate` and `TopPlaque`. Only its builder-only `Setup` changed.
- `TopPlaque` is an empty uGUI rect that a `PanelSlotAnchor` keeps over the centre plaque, because the first-visit coach mark points at a `RectTransform`.
- Positions, text sizes, tints and art are in `ArtDecoHud.uss` and `EmeraldHud.uss`, not in the builder. `ThemeDefinition`'s `jackpotGrand`, `jackpotMinor`, `jackpotTints`, `consoleBar`, `iconMenu`, `iconSound` and `iconClose` are still set by the builder, but nothing reads them any more.

## The message toast

- `MessageToast` (GameKit) is still a `DialogView`: `Show(message, seconds)`, its `DialogDefinition` (Toast layer, Replace policy) and its motion presets are unchanged. It draws a `ToolkitToast` instead of a TextMeshPro label.
- The toast has its own panel (`Data/RoyalVault_ToastPanel.asset`, `Data/RoyalVault_Emerald_ToastPanel.asset`) at `UiLayers.Toast`, with the same theme as the HUD. It stays above every dialog, including one opened after it.
- Its size and place are in `RoyalVaultHud.uss`; its pill art is in `ArtDecoHud.uss` and `EmeraldHud.uss`.

## Dialogs drawn with UI Toolkit

- `MessageToast` and `PaytableView` derive from `ToolkitDialogView`. The builder calls `SetupDocument(document, opensAboveOthers)` and the usual `SetupDialog(...)`.
- `opensAboveOthers` on (pay table): the dialog copies its panel settings when it wakes, and `DialogManager` orders that copy among the open dialogs. The asset is never edited. Off (toast): it always draws at its panel's own order.
- `DialogManager` orders dialogs through `DialogView.SortsByOrder` and `SortingOrder`, so canvases and panels stack together.
- `DialogView` has two overridable methods: `Animate(preset)` plays a motion on what the dialog draws, and `Conceal()` hides it at once. The defaults use its rect and `CanvasGroup`.
- A closed Toolkit dialog has `display: none`. An element that is only transparent would still take clicks.

## The pay table (Royal Vault)

- `PaytableView` keeps `Build`, `Open`, `Close`, `ShowPage` and `IsOpen`, so `GameBootstrap` and `RoundController` are unchanged.
- `RoyalVaultPaytable` is the window: title, close `IconButton`, a `PillButton` per tab and an empty page per tab. `PaytableSymbolsPage`, `PaytableFeaturesPage` and `PaytableLinesPage` fill the pages from the machine.
- Layout is in `RoyalVaultPaytable.uss`; the panel, card, tab and ring art is in `ArtDecoHud.uss` and `EmeraldHud.uss`. Symbol sprites come from the theme at run time.
- Its panel is `Data/RoyalVault_PaytablePanel.asset` or `Data/RoyalVault_Emerald_PaytablePanel.asset`.
- The glows behind the symbols used an additive material. They are now blended normally; no difference shows in the before and after screenshots.

## How to change things

**A colour.** Change it in the builder (`RoyalVaultBuilder`, through the theme's colour names) and in the look's `ArtDeco.uss` or `Emerald.uss`, then run Build Everything for that look. Colours edited in the skin's Inspector are overwritten by the next build. The exceptions are Art Deco's `surface` and `accent`: the builder does not set them, so change those in the skin asset.

**The place, size or art of a UI Toolkit part.** Edit the `.uss` in `RoyalVault/UI`. No C# or build is needed.

**A new control.** Follow `PillButton`: a `[UxmlElement]` class that builds its own children, takes plain values, raises C# events and names its parts `gk-<control>__<part>`. Put its neutral states in `GameKit.uss`, and add a PlayMode test beside those in `ToolkitHudTests`.

**Moving a dialog to UI Toolkit.** Follow `PaytableView`:

1. Derive the view from `ToolkitDialogView` and return its element from `Element`. An `OnOpening` override must call `base.OnOpening()`, which shows the element.
2. Give the window the default picking mode, and its layout-only children `PickingMode.Ignore`. Clicks outside the window then reach the shared backdrop.
3. In the builder, add a `UIDocument` with `LookPanelSettings(look, name, UiLayers.Modal)`, then call `SetupDocument(document, true)` and `SetupDialog(...)`. Take the view out of the `SortAboveHud` list, which is for canvases.
4. If it has its own stylesheet, import it in every look's `.tss` file.

## Tests

| Tests (PlayMode) | What they cover |
|---|---|
| `HybridUiTests` | Slot anchors, input order across canvases and panels, skins and their stylesheets |
| `ToolkitHudTests` | The controls, the console HUD and the jackpots, and an open dialog covering the HUD |
| `ToolkitToastTests` | Motion on elements, the toast's timing, order and click-through |
| `ToolkitPaytableTests` | Pays at the current bet, tabs and close button, backdrop tap, order among dialogs |
| `ScreenshotTests` | Opt-in: captures every screen when `ROYALVAULT_SHOTS` names a folder |

`ScreenshotTests` completes in the Emerald and Noir Riviera looks. In Art Deco it stops at the free spins step, which expects the `BonusActivationView` that Art Deco does not have; the pay table comes after that step, so it is not captured.

## UI Toolkit rules

- Give layout-only UI Toolkit containers `picking-mode="Ignore"`. A full-screen container with the default picking mode takes every click meant for the canvases below it.
- Set fonts in USS with `-unity-font-definition`. The default theme overrides `-unity-font`.
- `letter-spacing` in USS behaves like TextMeshPro's character spacing in Unity 6.3 (value x font size / 100), not like pixels. Use the TMP number.
- UI Toolkit sometimes applies the font's kerning and sometimes does not, for the same text in different runs (seen with PAY TABLE: about 20 px narrower when kerned). Our TextMeshPro fonts have no kerning. Do not tune `letter-spacing` to hide it, and leave room for both widths.
- Panel settings are assets. Changing `sortingOrder` on one in Play mode in the Editor changes the asset, so a dialog that is ordered at run time uses its own copy.
- Format numbers with `NumberFormat`, which is culture-independent.

## Limits

- Not tested on a device, and the frame cost and memory of the UI Toolkit panels have not been measured.

- No safe-area handling. The HUD is placed from the screen centre, exactly as the old console; a notch can still cover the outermost buttons.
- The other dialogs (big win, relic reveal, gamble, Treasury, bonus activation, chapter card, coach marks) are still uGUI.
