# Path of the Infinite

A turn-based, text-and-choice fantasy gamebook built on WPF and the SharpMind
inference stack. The harness owns the rules (checks, combat, shops, chance
games); the agents narrate.

## Solution layout

| Project | Purpose |
|---|---|
| `PathOfTheInfinite` | WPF client: menus, pages, controls, audio, presentation |
| `PathOfTheInfiniteCore` | Engine, agents, interaction state, save/load, story flow |
| `PathOfTheInfiniteSimulator` | Headless autonomous book runner for logic/balance and model evaluation |

The solution also references four **SharpMind** projects. They are intentionally
outside this repository and are expected to be cloned alongside it until the
NuGet transition:

```
source/repos/
  SharpMind/
  Path of the Infinite/
    PathOfTheInfinite/
    PathOfTheInfiniteCore/
    Path of the Infinite.slnx
```

The current project references use `..\..\SharpMind\...`, so a fresh clone of
this repository will not build until SharpMind is cloned next to it. This keeps
SharpMind source out of this repository's history. Before this repository is
made public, those project references will be replaced with NuGet package
references and the SharpMind solution entries removed.

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- Visual Studio 2022+ (WPF workload) or the `dotnet` CLI
- A local SharpMind checkout (version 1.0.9.0 during development)

## Build and run

```powershell
dotnet build "Path of the Infinite.slnx"
dotnet run --project PathOfTheInfinite/PathOfTheInfinite.csproj
```

Alternatively, open `Path of the Infinite.slnx` in Visual Studio and run the
`PathOfTheInfinite` project.

## Autonomous simulation

The simulator runs the engine without a UI, selects choices automatically, and
plays through multiple books. It is useful for regression testing the rules,
checking win/loss balance, and comparing models before choosing a default.

```powershell
# Scripted DesignMode content: fast, deterministic, no model loading
dotnet run --project PathOfTheInfiniteSimulator -- --books 3 --seed 42 --strategy balanced --out sim-design.json

# Real model: every agent uses the supplied model
dotnet run --project PathOfTheInfiniteSimulator -- --books 3 --model C:\Users\you\SharpMind\Models\qwen2.5-3b-instruct-q8_0.gguf --out sim-model.json
```

Useful options: `--strategy balanced|random|first|last|safe|combat`, `--class`,
`--luck`, `--shop-buy`, `--max-choices`, and `--timeout-minutes`. Simulation
saves are suppressed so runs do not overwrite the player's autosave.

DesignMode uses scripted DM outcomes, so use it for flow/logic regression. Use a
real model for story pacing and difficulty balance; the JSON report records each
book's outcome, turns, choices, battles, chances, shops, and final stats.

## Design mode

`GameEngine.DesignMode` is enabled during UI work. In design mode no models are
loaded and the agent sessions are scripted, so the full choice/check/battle/
shop/chance flow can be exercised without inference. Set it to `false` to use
real models.

## Local data

Runtime data is stored outside the repository:

- Settings: `%UserProfile%\PathOfTheInfinite\AppSettings.json`
- Save games: `%UserProfile%\PathOfTheInfinite\SaveGame\`
- Models: `%UserProfile%\SharpMind\Models\`

Models (`.gguf`, `.smm`) and save files are intentionally ignored by Git.

## Repository notes

- The old `Sandbox` placeholder has been replaced by `PathOfTheInfiniteSimulator`.
- The older `GamebookEngine` prototype lives outside this repository.
- CI is deferred until the SharpMind NuGet transition.
- This repository is private. No license is granted at this time.
