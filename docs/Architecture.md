# Architecture

## How it is built

```
Assets/GameKit         reusable in any Unity game, knows nothing about slots
   GameKit               UiFactory, UiParticleEmitter, CountingText, TypewriterText, NumberFormat,
                         ButtonFeedback, Waits (UGUI, TextMeshPro and PrimeTween)
     Motion              MotionPreset (ScriptableObject), UiMotion, TweenGroup
     Dialogs             DialogDefinition (ScriptableObject), DialogView, DialogManager, DialogHandle;
                         ToolkitDialogView: a dialog drawn with UI Toolkit; MessageToast and CoachMarkView are dialogs
     Toolkit             UI Toolkit controls: CreditReadout, BetStepper, PillButton, IconButton, JackpotPlaque, ToolkitToast
     Hybrid              UiLayers (one draw order), UiSkin (a look's colours and fonts), PanelSlotAnchor
   GameKit.UIParticle    UiVfx: plays ParticleSystem prefabs inside a UI canvas, pooled (needs com.coffee.ui-particle)

Assets/SlotKit         reusable in any slot game
   SlotKit.Core          plain C#, noEngineReferences
                         MachineDefinition ─► SpinEngine ─► WinEvaluator [PaylineRule, ScatterRule, JackpotRule] ─► SpinOutcome
                         GameSession [Wallet, BetModel, JackpotPool, FreeSpinState] ◄── ISaveStore
                         SpinFlow ─► FeaturePipeline [FreeSpins, Jackpot, WinTier, AutoPlay]   (ISlotFeature plug-ins)

Assets/RoyalVault      this game
   RoyalVault.Core       the shipped machine presets (plain C#)
   RoyalVault.Unity      presentation: shows what SlotKit decided, never decides itself
                         GameBootstrap (entry point) ─► MachineView ─► ReelView ─► SymbolView, PaylineView
                         WinPresenter, BigWinView, ConsoleView, CharacterView, story, sound
   RoyalVault.Editor     Build Everything, machine inspector, art importer
```

Animation uses [PrimeTween](https://github.com/KyryloKuzyk/PrimeTween), installed from the npm registry
(see `Packages/manifest.json`), so its source is never part of this repository.

Royal Vault uses GameKit and SlotKit; neither ever references Royal Vault, so either folder can be
copied into another project as it is.

- **Data, not code.** A machine is a `MachineDefinitionAsset` (ScriptableObject): grid size, symbols, reel
  strips, paylines, pays, scatter and jackpot rules, bets. The look is a `ThemeDefinition` (ScriptableObject):
  symbol art by id, machine and UI sprites, fonts, colours and the reel area.
- **A 3 x 3 game** is a different machine asset. `MachineView` sizes the cells to the theme's reel area for any
  reels × rows and the 9-slice frame wraps the result.
- **A reskin** is a theme asset, a `UiSkin` (colours and fonts) and stylesheets in `Assets/RoyalVault/UI`. The builder
  makes the theme and skin; a few layouts and features also differ by look in its code.
- **Two UI systems, one order.** The console, jackpots, toast and pay table are UI Toolkit; the reels, effects, spin
  button and other dialogs are uGUI. `UiLayers` orders both. See [GameKit hybrid UI](GameKitUi.md).
- **New gameplay** is a new `ISlotFeature` (hooks: `OnSpinRequested`, `OnOutcome`, `OnPaid`) added to the
  pipeline in `GameBootstrap`; the engine and flow do not change. `FlowTests.NewFeature_PlugsInWithoutChangingTheFlow`
  shows a three-line example.
- **Outcomes are decided before anything moves.** `SpinEngine` picks the stops; `ReelView` only animates to them.
- **Dialogs.** The pay table, toast, celebrations, relic reveal, Ruby's Last Hand, the Treasury, chapter cards and
  coach marks are `DialogView`s run by one `DialogManager`: one per layer, queued by priority, with a shared
  backdrop. How each opens and closes is a `DialogDefinition` and `MotionPreset` assets in `Data/Dialogs` and
  `Data/Motion`, tuned in the Inspector. A caller yields on the dialog's handle; it can stop waiting without leaving
  the dialog half-shown.
- **Post-spin moments are steps.** The Treasury, free spins starting, more free spins and a round's total are
  `IPresentationStep`s that `RoundController` plays in order, like the landing steps; a new feature adds a step.
- **References are assigned, never looked up.** Runtime code has no `GetComponent` or `Find`: the builder hands
  every component its references, and `CodingStandardsTests` keeps it that way.
- **Drag and drop.** `Prefabs/RoyalVaultGame.prefab` is the whole game; drop it in a scene, set its machine and
  theme, press Play.

### Editor tools

- **Royal Vault > Build Everything** (one command per look): fonts, generated textures, presets, theme, skin, UI panels,
  prefab, Boot and Game scenes.
- **Machine asset inspector**: validates the machine and simulates 1,000,000 paid spins to report the RTP.
- **ArtImporter**: sprite settings and 9-slice borders on first import.
