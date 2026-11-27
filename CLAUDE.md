# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

ModifiedValues is a C# library for Unity (buff/stat/modifier system), distributed as a UPM package `com.improxgames.modifiedvalues`. The Unity project (editor 2021.3.22f1; package minimum Unity 2021.2 for C# 9 / netstandard2.1) exists only to develop and test the package.

- The package is everything under `Assets/ModifiedValues/` (users install via git URL `?path=/Assets/ModifiedValues`).
- **Bump the patch version (the last number, e.g. 1.3.0 → 1.3.1) in `Assets/ModifiedValues/package.json` with every change to the package**, even for new API or behavior changes. Never bump minor or major yourself; the user does that. Bump once per task (each fix/feature the user asks for), not once per edit. Always bump for a new task, even if the version was already bumped since the last commit you know of: the user commits in between tasks.
- `README.md` is the user documentation and is extensive; update it when public API or behavior changes.
- `Images/` holds README screenshots only.
- Root `.csproj`/`.sln` files are Unity-generated; don't edit them.
- Keep `.meta` files in sync when adding/moving/deleting assets (Unity generates them; never hand-delete one without its asset).
- Don't use `perl -i` here: this machine's Git Bash perl leaves `<file>.bak` copies, which Unity then imports (with `.bak.meta`) into the package. Use the Edit tool, or `sed -i`. Source files use CRLF; `awk` output drops the CRs.

## Building and testing

### Runtime test suite (run after every Runtime change)

`Tests/` (repo root, outside `Assets/` so Unity ignores it) is a standalone .NET console project that compiles `Assets/ModifiedValues/Runtime/**/*.cs` as plain C# 9 (with `UnityStubs.cs` stubbing `SerializeField`/`HideInInspector`) and runs ~50 assertion tests in `Tests/Tests.cs`:

```
cd Tests && dotnet run
```

Exit code 0 = all pass. It covers calculation order/layers/priority, dirty flag & `BecameDirty`, attach/detach, dependencies & `*Dynamic` refcounting, Preview, `ModifierGroup`, bool ops, integer rounding/clamping, double/decimal, generic `ModifiedValue<T>`. It also proves Runtime compiles without Unity.

- Add a test for every bug fix or new API. Use `Run(name, () => ...)` with `T.Eq`/`T.True`/`T.Throws`.
- `Known(name, ...)` marks a test for a known, unfixed bug: reported as KNOWN, doesn't fail the run, and *does* fail once it starts passing (then switch it to `Run`).
- Generated files are compiled as they are on disk, so regenerate (`dotnet run -- --generate`) after template changes; a test checks they're up to date.
- Editor drawers and Samples are not covered (they need Unity).

### Unity Editor

The user usually has the Unity Editor open on this project, so batchmode CLI (`Unity.exe -batchmode -projectPath ...`) fails on the project lock; don't use it. Instead, after editing files under `Assets/`, Unity auto-recompiles when its window gets focus; check `%LOCALAPPDATA%/Unity/Editor/Editor.log` (tail it, grep `error CS`) for compile errors in Editor/Dev/Samples code, or ask the user to focus Unity.

### Manual tests

- "Tests" in `Assets/ModifiedValues/Dev/Tests/` are MonoBehaviours that log via `Debug.Log` when placed in a scene and played; `TestingProgram.cs` is a console-style walkthrough. There are no NUnit tests.
- `Dev` assembly is Editor-only; it references Runtime and Samples.

## Assemblies

| asmdef | Folder | Notes |
|---|---|---|
| `ImproxGames.ModifiedValues` | `Runtime/` | Core library, no references. Namespace `ModifiedValues`. |
| `ImproxGames.ModifiedValues.Editor` | `Editor/` | Property drawers + `Settings` (inspector `ShowLatestValue` mode). |
| `ImproxGames.ModifiedValues.Samples` | `Samples/` | RPG sample (`Person`, `Buff`, `RPGSample`). |
| `ImproxGames.ModifiedValues.Dev` | `Dev/` | Editor-only: code generator and manual tests. |

Runtime must stay nearly Unity-free: the only Unity dependencies are `[SerializeField]`/`[HideInInspector]` in `ModifiedValue.cs` (README promises it's usable as plain C# by deleting `Editor/` and those attributes).

## Architecture

- **`ModifiedValue`** (non-generic abstract base) holds the modifier `HashSet`, dirty flag, `BecameDirty` event, and dependency list. **`ModifiedValue<T>`** adds base value (saved value or `BaseValueGetter`), lazy `Value` calculation, `Modify*` shorthands, `Preview*` methods, `Set`/`SetDynamic`, and implicit conversions to/from `T`.
- **Value calculation** (`CalculateValue`): starting from base value, process layers in ascending order; within a layer only modifiers with the highest `Priority` apply, sorted by `Order`. Each `Modifier<T>.Operation` is `Func<T,T,T,T>(baseValue, layerStartValue, latestValue)`.
- **Dirty flag**: `Value` recomputes only when dirty (or `UpdateEveryTime`). It also compares current base value against the previous one to catch getter changes, but that path does *not* fire `BecameDirty` unless `Value` is read — hence `AddDependency`. Anything that changes the result (attach/detach, modifier property changes, base value changes) must call `SetDirty()`; recent bug fixes were exactly about missed `SetDirty` calls.
- **Modifier ↔ ModifiedValue wiring is direct**: a `Modifier` keeps a private set of the values it's attached to, updated only by `ModifiedValue.Attach`/`Detach` (via internal `AddAttachedTo`/`RemoveAttachedTo`; keep them symmetric). `DetachFromAll()`, `GetAttachedModValues()` and dependency add/remove iterate a cached, never-mutated snapshot of that set. On a property change, `OnChanged` calls `OnModifierChanged` on each attached value (invalidates caches + `SetDirty`), then raises the public `Changed` event, which is only for user code.
- **`DefaultOrders.cs`** defines the default `Order` constants for built-in operations (Set, AddFraction, Mul, Add, caps, bool gates...). Each built-in op has a static `Template<Op>` (unattached modifier), an instance `<Op>` (creates + attaches), and `<Op>Dynamic` variants that take a `ModifiedValue<T>` argument and call `AddDependency`.
- **Type check on attach**: `Attach` (and `PreviewValue`, `ModifierGroup.Attach`) go through `ThrowIfCannotAttach`, which uses the virtual `CanAttach` (`ModifiedValue<T>` accepts only `Modifier<T>`). `ModifierGroup.Attach` validates all modifiers before attaching any.
- **Cycle detection**: every path that adds a dependency edge (`AddDependency`, `Attach` of a modifier with dependencies, `Modifier.AddDependency` while attached, `ModifierGroup.Attach`) calls `ThrowIfCreatesCycle` *before* mutating state, which DFS-walks `DependsOn` and throws `CircularDependencyException`. Undeclared cycles (getter/operation reading its own value) are caught by a reentrancy limit in the `Value` getter (`MaxValueReentrancy`); small legit nesting (e.g. a `BecameDirty` handler reading `Value` mid-calculation) must keep working. New dependency paths must call the check.
- **`ModifierGroup`**: collection of modifiers for bulk attach/detach/activate (`+=`, `-=`, `ClearAndDetach`).

## Code generation (important)

Typed wrappers and all drawers are generated from templates in `Dev/Templates/` with explicit placeholders: `{{TypeName}}` (e.g. `Float` in `ModifiedFloat`) and `{{type}}` (e.g. `float`). Nothing else in a template is changed, and an unknown `{{...}}` throws. The job list (template → output path → types, plus line endings) is in `Dev/TemplateRenderer.cs`, which has no Unity dependencies.

- `ModifiedContinuous.template.txt` → `Runtime/ModifiedFloat.cs`, `ModifiedDouble.cs`, `ModifiedDecimal.cs` (CRLF).
- `ModifiedDiscrete.template.txt` → `Runtime/ModifiedInt.cs`, `ModifiedUint.cs`, `ModifiedLong.cs`, `ModifiedUlong.cs` (CRLF).
- `ModifiedPropertyDrawer.template.txt` → all 8 `Editor/Modified*PropertyDrawer.cs` (LF).
- `ModifiedBool.cs` is hand-maintained (its drawer is generated).

Every generated file starts with a "Generated from Dev/Templates/..." header. So: edit the **template**, never a generated file, then regenerate with `cd Tests && dotnet run -- --generate` (no Unity needed) or the Unity menu **Tools → ModifiedValues → Generate classes and drawers** (`Dev/Generator.cs`). The test suite fails if any generated file doesn't match its template, so run `dotnet run` again after regenerating (the `--generate` run tests the previously compiled code).

Unity property drawers can't target open generics, so `ModifiedValue<T>` for custom `T` only gets the default serialized view; each concrete wrapper needs its own drawer.
