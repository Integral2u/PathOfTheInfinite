# Path of the Infinite — design doc (v2)

Renamed from the earlier "Procedural Gamebook Engine" draft; supersedes it. Multi-agent
architecture confirmed as the direction (see prior draft's rationale — every single-agent
failure traced back to task-compounding, and the tool-fabrication experiments during
`BuildToolRules` debugging independently confirmed the same root cause: tool *presence*,
not wording, is what pushes a small model toward fabricated/simulated tool behavior). This
doc folds in project-review feedback; cohort/party system deferred — see Future
Considerations.

## Solution structure

Three projects, mirroring SharpMind's own library-plus-thin-clients shape:

- **Core (DLL)** — `StoryEngine`, `ToolDispatcher`, agent orchestration, save/load,
  character persistence. All engine logic; no UI.
- **Sandbox (Console)** — the "nail it down" harness. Manual single-run testing, the
  batch `CorpusGenerator` tooling, prompt/agent-behavior iteration. This is allowed to be
  scrappy — it's a workbench, not a deliverable.
- **Path of the Infinite (WPF)** — the actual end-user application.

UI: **WPF.** This is a turn-based, choice-and-text-driven experience, not a real-time
rendered one — WPF's data-binding/XAML model fits panels, stat bars, choice buttons, and
a scrolling story pane well, and nothing here needs a game-loop/frame-rendering
architecture. Windows-only is a real, one-way tradeoff worth confirming is acceptable;
**Avalonia** is the direct cross-platform equivalent if that ever changes, and a thin web
UI over `SharpMind.Server`'s existing API remains an option too — neither needed now.

## Core principle (unchanged, load-bearing)

Harness computes, model narrates. Multi-agent adds a dispatch layer on top of this, it
doesn't relax it — the orchestrator, not any agent, decides which agent runs next.

## Agent roster

| Agent | Job | Tools |
|---|---|---|
| **Story Arc Writer** | Scene-setting prose, pacing | *none* |
| **Dungeon Master** | Decision points, deciding when a check/combat/beat is needed | `present_choices`, `begin_combat`, `update_inventory`, `update_stats`, `check_flag`, `set_flag`, `end_adventure` |
| **Check Narrator** | One narration pass over an already-resolved skill check | *none* |
| **Battle Narrator** | One narration pass over an already-resolved combat outcome | *none* |

`resolve_check` moves off the Dungeon Master's list to the harness-resolved pattern below,
matching how combat already worked in the prior draft — no reason checks should be the odd
one out still narrated inline.

## Confirmed design principles

**Choices are never open-ended.** The player only ever selects from harness-generated
`ChoiceOption`s — never free-text into an agent's context. This isn't just an
anti-derailment measure; it's the actual defense against prompt injection. If the only
input surface is a fixed set of harness-produced options, there's no channel for
"ignore previous instructions" to land on. Worth treating as a permanent security
property, not just a UX choice.

**Agents stay as slim as possible — this is now an empirically confirmed requirement,
not a style preference.** The tool-fabrication testing showed a real, small model
reliably answering a creative request cleanly with zero tools registered, and reliably
fabricating a nonexistent tool for the identical request the moment *any* tools were
present — even tools with no relevance to the request. Minimal tools per agent isn't
just cleaner architecture; it's the actual fix for a real, reproduced bug class.

**Models load once; only KV caches are per-agent.** `ChatSessionFactory.CreateChatSession`
takes an already-loaded `Transformer`/`Tokenizer` — spinning up a fresh agent session
means a new cache and a new narrowly-scoped `AgentBuilder`, not reloading model weights.
This was already true of the architecture; worth stating as a confirmed property. Follows
naturally: different agents *can* run different models (a cheap model for Check
Narrator, a stronger one for Dungeon Master) if that turns out to matter — not needed for
v1, but the architecture doesn't block it.

**Full prompt history: reserved, not implemented.** Saved for reference/debugging later.
Connects directly to work already done — per-agent cache save/restore for load/unload is
the same shape of problem as `IInferenceEngine.ExportCache`/`ImportCache` from the GPU
inference design, one level up (multiple short-lived agent sessions instead of one
long-running one). Worth reusing that serialization approach rather than inventing a new
one when this gets built.

## User experience

**Load story / new story** at launch.

**New story → character creation (UI-driven, no AI involved yet):** class selection,
each class with set base stats plus a point pool to distribute freely. Character record
persists across stories.

**Between stories:** completing a story grants new points to distribute on the saved
character — characters are a persistent, evolving asset, not single-use.

**Prologue structure**, split into two tiers:
- **World prologue** — permanent, campaign-level background, generated once by Story Arc
  Writer, stored on the character record, reusable across stories.
- **Story prologue** — per-adventure, appended each time a new story starts, seeded partly
  from the world prologue and (once more than one story exists) a summarized history of
  past adventures. Same principle as `StoryState.Summary`'s compact-beat-log, applied one
  level up — across stories instead of within one.

This structure also sets up **sequel suggestions**: past story summaries feeding into
Story Arc Writer's generation for the next adventure, so playing the same character
repeatedly builds an actual continuity, not disconnected one-shots.

## Future considerations (v2.x+, explicitly out of scope now)

**Cohort/party system** — multiple simultaneous characters, party-based battles, companion-
specific skills, optional sub-stories, unique agent interactions per companion, without
bloating the main story's KV cache. Genuinely interesting, deliberately deferred: it's a
second axis of complexity stacked on an architecture that hasn't been validated even once
with a single protagonist yet. Revisit once the single-character multi-agent loop is
built, tested, and solid.

## Everything unchanged from the prior draft

Handoff is harness-decided, never agent-narrated. State passing via `StoryState.Summary`
and `CharacterSheet`, not full transcript replay. Combat/checks resolved deterministically
by the harness, narrated in a single pass after the fact. Training remains an optional
reliability upgrade layer (`CorpusGenerator`/`QualityFilter`), not a requirement — the
multi-agent, minimal-tool design is the thing making this work on off-the-shelf small
models in the first place.
