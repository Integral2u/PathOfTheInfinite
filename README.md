# Path of the Infinite

A turn-based, text-and-choice fantasy gamebook built on WPF and the SharpMind
inference stack. The harness owns the rules (checks, combat, shops, chance
games); the agents narrate.

## Solution layout

| Project | Purpose |
|---|---|
| `PathOfTheInfinite` | WPF client: menus, pages, controls, audio, presentation |
| `PathOfTheInfiniteCore` | Engine, agents, interaction state, save/load, story flow |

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

- `Sandbox` has been removed; it only contained a placeholder console app.
- The older `GamebookEngine` prototype lives outside this repository.
- CI is deferred until the SharpMind NuGet transition.
- This repository is private. No license is granted at this time.
