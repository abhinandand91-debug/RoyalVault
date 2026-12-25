# Coding standards

## C# style

### 1. Brace Style

- Always use Allman brace style.
- Opening braces `{` must be on a new line.
- Closing braces `}` must be on a separate line.
- Always use curly braces for `if`, `else`, `else if`, `for`, `foreach`, `while`, and other control flow statements.
- Never omit braces, even for single-line statements.

### 2. Statement Formatting

- Write only one statement per line.
- Never combine multiple statements on a single line.
- Keep method calls, assignments, declarations, and return statements on separate lines.
- Avoid overly compressed or condensed code.
- Attributes go on their own line, with the declaration they mark on the next line:
  `[SerializeField, Tooltip("Centre, left, right")]` then `private Image[] plaques = new Image[0];`.

### 3. Conditional Statements

Always write:

```csharp
if (condition)
{
    ExecuteAction();
}
else
{
    HandleAlternative();
}
```

Never write:

```csharp
if (condition) ExecuteAction();
```

### 4. Methods and Classes

- Use Allman style for class, method, property, and namespace declarations.
- Keep method bodies properly indented.
- Separate logical code sections with blank lines.
- Keep methods focused and readable.

### 5. General Guidelines

- Use 4 spaces for indentation.
- Avoid unnecessary one-line methods and expressions.
- Prefer readability and maintainability over fewer lines of code.
- Follow consistent naming conventions: PascalCase for classes and methods, camelCase for local variables and private fields.
- Do not reformat unrelated files unless explicitly requested.

### 6. Naming and Types

- PascalCase for namespaces, types, methods, properties, events and enum members; interfaces start with `I`.
- Names say what something is in the game (`spinRequest`, not `data`, `manager` or `temp`); booleans read naturally (`isReady`, `canSpin`).
- `private` by default; expose the smallest API needed; properties instead of public mutable fields.
- `readonly` for references set once, `const` for compile-time constants; no unexplained magic numbers.
- Prefer early returns to deep nesting, and composition to inheritance.
- Add interfaces only at real seams (saving, randomness, clock, replaceable rules), not for every class.
- Use `TryGet...` / `TryParse...` for expected failures; no exceptions for ordinary branching, no empty `catch`.
- No `async void` outside Unity event boundaries.

### 7. Enforcement

`.editorconfig` and `CodingStandardsTests` enforce the brace and line rules.

## Performance

The game will keep growing, so every runtime feature is written to scale from the start.

### 1. Animation

- Use PrimeTween for all timed animation: fades, moves, scales, colours, delays and chains.
- Use a PrimeTween `Sequence` instead of a coroutine when the timing is fixed.
- Use a coroutine only when the code waits on the player or on game state (a tap, a reel landing, a scene load).
- Keep the `Tween` or `Sequence` handle in a field and call `Stop()` on it when the animation is cancelled.
- Common animations go through GameKit's `UiMotion` (fade, pop, punch, breathe, pulse, spin); a component keeps the
  tweens it starts in a `TweenGroup` and stops them all when it hides or is disabled.
- Tunable animations are `MotionPreset` assets (steps of fade, scale, move and rotate), played with `UiMotion.Play`.
- Wait in coroutines with `Waits.Seconds(x)`, which shares one `WaitForSeconds` per duration.

### 2. No Allocations in Hot Paths

- Hot paths are `Update`, `LateUpdate`, coroutine loops, tween callbacks and anything that runs every spin.
- Do not create classes, arrays, lists or delegates there; reuse fields instead.
- Do not use LINQ there.
- Do not build strings there; update text only when its value changes.
- Tween callbacks must not capture locals or `this`: use the target overload, for example
  `Tween.Custom(this, 0f, 1f, duration, (view, value) => view.SetGlow(value))`.
- Cache `WaitForSeconds` and other yield instructions in fields.

### 3. Assigned References

- Runtime code never looks anything up: no `GetComponent` (or its `InChildren`, `InParent` and `Try` forms),
  `GameObject.Find`, `transform.Find`, `FindObjectOfType`, `FindFirstObjectByType` or `Camera.main`, anywhere.
- Every reference is a serialized field set when the object is built: the builder passes it through a `Setup` method,
  or an `Attach` helper adds a component and points it at its target (`CountingText.Attach(label)`).
- Code that adds a component at runtime keeps the instance `AddComponent` returns.
- Tests and Editor tools may look things up. `CodingStandardsTests.RuntimeCodeNeverLooksUpComponents` enforces this.

### 3b. Frame Methods

- `Update`, `LateUpdate` and `FixedUpdate` only call named methods; reading the frame's time first is allowed.
- Continuous motion (pulses, breathing, turning) is a looping tween from `UiMotion`, started on show and stopped on
  hide through a `TweenGroup`, not a sine in `Update`. `CodingStandardsTests.FrameMethodsOnlyCallNamedMethods` enforces this.

### 4. Object Pooling

- Pool what is spawned often (win effects, coins, popups) instead of `Instantiate` and `Destroy`; one-off objects need no pool.
- A pooled object resets all its state on reuse (tweens, coroutines, colours, subscriptions), and every pool has a size limit.
- Use Unity's `UnityEngine.Pool.ObjectPool<T>`; `SymbolFxLayer` and `UiVfx` are the reference examples.

### 4b. Dialogs and Post-spin Moments

- Every popup, overlay and toast is a `DialogView` shown through the `DialogManager`; none fades or orders itself.
- A dialog's layer, queue policy (queue, replace, stack), priority, entry and exit motion and backdrop live in its
  `DialogDefinition` asset; its own code only fills content (`OnOpening`, `Content`, `OnClosed`).
- A dialog keeps its public coroutine (`ShowWin`, `Play`, `Tell`): it stores the request and yields on `Present()`.
- Each moment after a spin's wins is an `IPresentationStep` (`Applies`, `Run`) added in `GameBootstrap`;
  `RoundController.Finish` runs the steps in order and holds only flow control.
- Buttons that should press in use `UiFactory.PressButton`; full-screen tap areas do not.

### 5. UI

- Turn off `raycastTarget` on every graphic that is not clickable.
- Put frequently changing UI (counters, effects) on its own nested `Canvas` so the whole screen does not rebuild.
- Avoid layout groups on animated content; position elements directly.
- Fade groups with `CanvasGroup.alpha` rather than toggling many objects.

### 6. Events and Lifetime

- Unsubscribe from events on longer-lived objects in `OnDestroy`.
- Stop tweens and coroutines that a view owns when it is disabled or destroyed.

### 7. Textures, Audio and Draw Calls

- `TextureBudget` (run by Build Everything) sets every game texture to BC7 on desktop and ASTC on mobile, without mipmaps or readable copies; never leave art uncompressed.
- Texture sizes must be multiples of 4 so they can compress; pad new art with transparent pixels if needed.
- Reel symbols are 504 px and packed by `SpriteAtlases` into one atlas for stills and one for motion blur, so the reels batch.
- Moving or fading parts of the screen live on their own nested `Canvas` (`UiFactory.NestedCanvas`); overlays that fade out use `CanvasAutoHide`.
- Particles in UI use `UiParticleEmitter`, which draws all particles as one mesh.

### 8. Measure

- Run `PerformanceProbeTests` (set `ROYALVAULT_PERF` to an output file) before and after performance work and compare the numbers.

- Profile with the Unity Profiler before micro-optimising; fix what the profiler shows first.
