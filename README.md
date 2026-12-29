# Path of the Infinite

![Path of the Infinite](PathOfTheInfinite/Assets/Cover.png)

*An open-ended, turn-based fantasy gamebook powered by local LLM agents and the SharpMind inference stack.*

> **What this is:** Path of the Infinite is a game, but it is not being promoted as a polished commercial release. Its primary purpose is an experiment: can an inference stack like **SharpMind** drive a game with **indefinite replayability**, where every book, scene, and choice is generated on the fly?
>
> It is playable — just slow on the hardware it was developed on. Development and testing happened on a 2-core AMD Ryzen 3 2200U laptop, where local generation takes 1–3+ minutes per agent turn. On a modern high-spec machine it should feel much more responsive.

The rules engine handles the game; the AI agents handle the storytelling.

## What's inside

- **AI-driven storybooks** — prologue, scenes, choices, consequences, and endings are generated fresh for each run.
- **Rules-owned gameplay** — stat checks, turn-based battles, chance games, shops, inventory, abilities, levelling, health/stamina/luck, and death are enforced by code, not guessed by the model.
- **Multiple agent roles** — a Story Arc Writer narrates scenes, a Dungeon Master calls structured tools to present choices and resolve outcomes, a Battle Narrator calls each exchange, and a Compactor keeps long-term memory manageable.
- **Indefinite books** — finish a book, carry your hero into the next, and keep going. Every run gets different scenes and encounters.
- **Local inference** — runs on your own machine through SharpMind with GGUF/SMM models. No cloud API is required.
- **Deterministic guardrails** — small models are kept on the page: sentence-boundary word limits, repeated-text suppression, prompt-echo filtering, and playable choice-set repair.
- **A WPF storybook front end** — two-page spread, burning-ink text reveal, selectable/copyable lore text, battle/chance/shop pages, ambient audio, and a model browser with a default download.

## Game art

The interface and assets are inked fantasy art bundled with the client:

| | |
|---|---|
| ![Companions](PathOfTheInfinite/Assets/Art/Art01.png) | ![Market](PathOfTheInfinite/Assets/Art/Market.png) |
| ![Tavern](PathOfTheInfinite/Assets/Art/Tavern.png) | ![Chest](PathOfTheInfinite/Assets/Art/Chest.png) |

## How a turn works

1. The **Story Arc Writer** streams the next scene, limited to complete sentences that fit the page.
2. The **Dungeon Master** inspects the scene and calls `present_choices` with 2–4 distinct options (non-combat options are always kept available).
3. The player picks one. Story and check actions resolve in the rules engine; battles, chance contests, shops, and endings open their own pages.
4. The **Dungeon Master** resolves consequences with structured tools such as `relay_summary`, `start_chance`, `begin_combat`, and `end_adventure`.
5. The next scene starts from that result — and the book continues until victory, death, or the hero abandons the run.

A forced battle always gets a short lead-in on the page before combat starts. A post-battle choice set keeps `Continue` plus at least two concrete alternatives.

## Models

The game defaults to **`Qwen3-1.7B-Q4_K_M.gguf`** and will download it into `%UserProfile%\SharpMind\Models\` if missing. You can also pick your own GGUF or SMM model from the in-game model browser.

| Model | Notes on this machine |
|---|---|
| `Qwen3-1.7B-Q4_K_M` | **Default / recommended.** Reliable tool calls, coherent prose after guardrails; a book takes roughly 20+ minutes on the dev laptop. |
| `Qwen3-1.7B-Q8_0` | Works, slightly faster first-token probe, but similar decode speed, larger file/memory, and not a clear reliability win. |
| `Qwen3-0.6B-Q8_0` | Below the usable Dungeon Master floor in testing: slow turns, weaker choice/tool reliability, and frequent guardrail intervention. |
| `Qwen2.5-0.5B` / `functiongemma-270M` | Not viable as the Dungeon Master in earlier tests. |

The guardrails in `PathOfTheInfiniteCore` exist so smaller models degrade gracefully, but the model still determines prose quality and generation speed.

## Solution layout

| Project | Purpose |
|---|---|
| `PathOfTheInfinite` | WPF client: pages, controls, art/audio assets, menus, model/settings UI |
| `PathOfTheInfiniteCore` | Engine, agents, tools, guardrails, interaction state, save/load, story flow |
| `PathOfTheInfiniteCore.Tests` | Unit tests for parsing/repair, sanitizer, narrative guardrails, and battle narration |
| `PathOfTheInfiniteSimulator` | Headless multi-book runner for rules/balance and model evaluation |
| `Training` | Experimental SFT corpus, generator, and prompt dumps (training is not required to play) |

The solution references the required **SharpMind** projects from a sibling checkout:

```text
source/repos/
  SharpMind/
  Path of the Infinite/
    PathOfTheInfinite/
    PathOfTheInfiniteCore/
    Path of the Infinite.slnx
```

The project references use `..\..\SharpMind\...`, so a fresh clone needs SharpMind cloned next to this repository. SharpMind source is intentionally kept out of this repository's history; packaged references can replace the project references later.

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- Visual Studio 2022+ with the WPF workload, or the `dotnet` CLI
- A local SharpMind checkout (tested with `v1.1.5.0`)

## Build and run

```powershell
dotnet build "Path of the Infinite.slnx"
dotnet run --project PathOfTheInfinite/PathOfTheInfinite.csproj
```

Or open `Path of the Infinite.slnx` in Visual Studio and run the `PathOfTheInfinite` project.

Run the tests with:

```powershell
dotnet test PathOfTheInfiniteCore.Tests/PathOfTheInfiniteCore.Tests.csproj
```

## Autonomous simulation

The simulator runs the whole engine without a UI, chooses options automatically, and plays through multiple books. It is the main way to check rules/balance and compare models.

```powershell
# Scripted design mode: fast, deterministic, no model loading
dotnet run --project PathOfTheInfiniteSimulator -- --books 3 --seed 42 --strategy balanced --out sim-design.json

# Real model: every agent uses the supplied model
dotnet run --project PathOfTheInfiniteSimulator -- --books 3 --seed 42 --strategy balanced --deterministic `
  --model "$env:USERPROFILE\SharpMind\Models\Qwen3-1.7B-Q4_K_M.gguf" --timeout-minutes 30 --out sim-model.json
```

Useful options:

- `--strategy balanced|random|first|last|safe|combat`
- `--class barbarian|knight|theif|wizard`
- `--deterministic` for repeatable greedy runs
- `--max-turns`, `--max-choices`, `--timeout-minutes`
- `--luck`, `--shop-buy`
- `--tool-recovery strict|lenient|loose`
- `--dump-prompts <dir>` to write the agents' exact system prompts

The JSON report records outcomes, turns, choices, battles, chances, shops, word counts, raw/pre-repair choice counts, fallbacks, retries, and the transcript.

## Design mode

`GameEngine.DesignMode` skips model loading and uses scripted agent sessions, so the full choice/check/battle/shop/chance flow can be exercised without inference. It is useful for UI work and logic regression tests.

## Local data

Runtime data lives outside the repository:

- Settings: `%UserProfile%\PathOfTheInfinite\AppSettings.json`
- Save games: `%UserProfile%\PathOfTheInfinite\SaveGame\`
- Models: `%UserProfile%\SharpMind\Models\`

Model files (`.gguf`, `.smm`) and saves are ignored by Git.

## Repository notes

- The old `Sandbox` placeholder was replaced by `PathOfTheInfiniteSimulator`.
- The earlier `GamebookEngine` prototype lives outside this repository.
- CI is deferred until the SharpMind NuGet transition.
- The training corpus in `Training/` is experimental; the model default does not depend on it.
- This repository is private. No license is granted at this time.
