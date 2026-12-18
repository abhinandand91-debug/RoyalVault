# Slot Math Lab: Architecture

> **Status.** Slot Math Lab is an analysis and design tool. It is not a certified real-money gaming system, and its results are not a regulatory submission or certification.

## Purpose

Slot Math Lab analyses a slot machine's mathematics from its own configuration: reel probabilities, line and scatter pays, RTP, hit frequency, volatility, free spins, the Treasury, random wilds and progressive jackpots. It reads the game. It never changes the game.

## Where the code lives

| Part | Folder | Assembly | Depends on |
|---|---|---|---|
| Engine (analysis, statistics, reports) | `Assets/SlotKit/Core/MathLab` (namespace `SlotMathLab`) | `SlotKit.Core` (`noEngineReferences`) | .NET only |
| Adapters | `Assets/SlotKit/Core/MathLab/Adapters` | `SlotKit.Core` | SlotKit `MachineDefinition`, `PaylineRule` |
| Dashboard data and view model | `Assets/SlotKit/Core/MathLab/Dashboard` | `SlotKit.Core` | Engine only |
| Editor window | `Assets/RoyalVault/Editor/MathLab` (namespace `RoyalVault.EditorTools.MathLab`) | `RoyalVault.Editor` (Editor only) | Engine, dashboard, `MachineDefinitionAsset`, UI Toolkit |
| Tests | `Assets/RoyalVault/Tests/EditMode/MathLab` | `RoyalVault.Tests` | Engine, SlotKit, `RoyalVault.Core` presets |

No new assembly definitions were added: the project keeps code as plain source in its existing assemblies.

## Dependency direction

```mermaid
graph LR
    Window[Editor window<br/>RoyalVault.Editor] --> VM[DashboardViewModel<br/>DashboardData]
    Window --> Asset[MachineDefinitionAsset<br/>RoyalVault.Unity]
    VM --> Engine[Analysis engine<br/>SlotMathLab]
    Adapters[Adapters] --> Engine
    Adapters --> SlotKit[SlotKit engine types]
    Window --> Adapters
    Tests --> Engine
    Tests --> Adapters
    Tests --> SlotKit
```

- Only `Adapters/` may name SlotKit types. `NumericsTests.TheEngineDependsOnNothingButItself` enforces this by scanning the source.
- Game code (`RoyalVault.Unity`, `RoyalVault.Core`, SlotKit's engine) never references Math Lab, so the analysis cannot change gameplay.
- There are no cycles. `SlotKit.Core` references nothing. `RoyalVault.Editor` sits at the top and nothing references it.

## Assemblies

No asmdefs and no DLLs: by the owner's rule, Math Lab stays plain source inside `SlotKit.Core`. The folder boundary is kept by convention and by `NumericsTests.TheEngineDependsOnNothingButItself`. Only `Adapters/` names SlotKit types, and no gameplay code references `SlotMathLab`.

Size, measured on 2026-12-18 by compiling the source with Unity's bundled compiler in a scratch folder (nothing added to the project): Math Lab is about 228 KB of the 252 KB `SlotKit.Core.dll`. It is never called at runtime. A player build was not measured.

## Layers

1. **Model.** `MachineModel` and `FeatureRules` are read-only copies of a machine, built by an `IMachineMathSource` / `IFeatureRulesSource`. They validate on construction and list every problem in a `MathInputException`.
2. **Analysis.** Stateless static analyzers (`ReelAnalyzer`, `PaylineAnalyzer`, `ScatterAnalyzer`, `BaseGameRtp`, `FullOutcomeEnumerator`, `VolatilityAnalyzer`, `FreeSpinAnalyzer`, `TreasuryAnalyzer`, `RandomWildAnalyzer`, `JackpotAnalyzer`, `FeatureGameAnalyzer`). They take a model and return immutable results.
3. **Results.** Every figure is a `MathResult<T>` with a `Provenance`: formula, inputs, probability space, assumptions, precision and `ResultKind` (Exact, Analytical, Estimated, Simulated).
4. **Sampling.** `MonteCarloBaseGame` and `FeatureGameSimulator` use a seeded SplitMix64 `SeededRandomSource`. An optional `SimulationControl` reports progress and accepts cancellation from another thread.
5. **Reporting.** Markdown reports (`ReelReport`, `BaseGameRtpReport`, `VolatilityReport`, `FeatureReport`).
6. **Presentation (MVVM).**
   - `MachineTheory` builds every analysis once, off the main thread.
   - `DashboardData` turns results into display rows and chart series without computing new mathematics.
   - `DashboardViewModel` holds state and commands and runs background work.
   - The window lays rows out and forwards commands.

## Design decisions

| Decision | Alternatives | Why |
|---|---|---|
| Engine inside `SlotKit.Core`, no asmdef | A new asmdef | The project forbids new asmdefs. `noEngineReferences` still keeps the engine Unity-free. |
| Adapters instead of re-implementing rules | Own line rule | Line pays call SlotKit's `PaylineRule.BestRun`, so the analysis cannot drift from the game. Feature rules are read from `MachineDefinition`. |
| Exact `Rational` (BigInteger) | `double`, `decimal` | Probabilities over 2.6e8 stop combinations and sums of squares past 9.2e18 must stay exact. |
| MVVM with a plain C# view model | IMGUI with logic in callbacks | The view model and row builders are testable in EditMode without a window, and UI callbacks contain no mathematics. |
| Worker threads (`Task.Run`) polled from `EditorApplication.update` | Coroutines, `EditorUtility.DisplayProgressBar` | Long analyses and simulations do not block the Editor. Results are applied on the main thread. |
| A fresh `MachineModel` per background job | One shared model | The SlotKit line evaluator is not documented as thread-safe, so nothing is shared between threads. |

## Editor lifecycle

- **Menu:** `Royal Vault > Slot Math Lab` opens the window.
- **Machines:** machines are every `MachineDefinitionAsset` in the project. The one the game prefab plays comes first. Each asset is copied to a `MachineDefinition` on the main thread, then described on a worker thread.
- **Domain reload:** `AssemblyReloadEvents.beforeAssemblyReload` cancels any running simulation and saves run summaries. Selection, section, line bet, spin count, seed and mode live in serialized fields, so they survive the reload. Charts need a new run, and a restored run says so.
- **Cleanup:** `OnDisable` unsubscribes from every event and stops polling.

## SpinFlow transaction

`SpinFlow.RequestSpin` is all-or-nothing:

1. `OnSpinRequested`: features may set the cost, mark a free spin or reject. They must not change state.
2. The wager is validated: a paid spin must cost more than 0 and the wallet must cover it.
3. The wallet is debited (free spins are not charged).
4. `OnSpinCommitted`: features commit state for the accepted spin. The free spin is used, jackpot pools take their contribution, auto play counts down.
5. The outcome is drawn.

A rejected request changes nothing. `SpinTransactionTests` covers insufficient balance, zero or negative wagers, rejection by a feature, free spins, single contribution and countdown, and retry after rejection.

## Error handling

- Invalid configurations become a list of problems, shown in the window. `MachineTheory.Build` never throws for a bad machine: it catches `MathInputException` and a narrow set of argument and state exceptions.
- Overflow throws: `CreditMath`, and the `Combinatorics` checked paths. It never wraps.
- A cancelled simulation stops with `OperationCanceledException` and is shown as Cancelled. A failed one shows its message.
