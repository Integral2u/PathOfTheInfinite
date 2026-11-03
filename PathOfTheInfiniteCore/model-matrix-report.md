# Model compatibility report — 2026-11-02

Build under test: Path of the Infinite + SharpMind with tool-call recovery
(`ToolCallRecovery = Lenient`), app choice parsing (including comma-joined entry
recovery), and greedy DM sampling (`SamplingConfig.ToolCalling`, temperature 0.0,
clamped to 0.2 for saved settings).

## Game-run matrix

Config: 1 book, 5 agent turns, 128 new tokens, minimal prompts, 12-minute cap
unless noted.

| Model | Loads | Tool format | Agent turns | Tool calls | Fallback choice sets | Result |
|---|---|---|---|---|---|---|
| Qwen3.5-0.8B_Q8_0 | yes | QwenXml | 1 | 0 | 0 | timed out on the choice turn |
| Qwen3.5-0.8B_Q4_K_S | yes | QwenXml | 1 | 0 | 0 | timed out on the choice turn |
| MiniCPM-V-4_6-Q8_0 | yes | QwenXml | 2 | 0 | 1 | model narrated instead of calling |
| Qwen3-0.6B-Q4_K_M | yes | Qwen | 4 | 2 | **0** | best low-end result |
| Qwen2.5-1.5B-Q8_0 | yes | Qwen | 23 | **7** | **0** | 90-min run: 5 parsed choice sets |
| Qwen2.5-3B-Q8_0 | yes | Qwen | 5 | 3 | **0** | 45-min run: 2 parsed choice sets |

Earlier baseline (no recovery), Qwen3-0.6B: 3 tool calls but **2 fallback
choice sets** — the calls were recognized but the arguments did not parse.

### Qwen2.5-1.5B full game

Config: 1 book, 6-turn cap, 256 new tokens, minimal prompts, greedy DM,
90-minute cap.

Result: timed out at 90 minutes with 23 agent turns, 7 tool calls
(5× `present_choices`, 2× `begin_combat`), 5 parsed choice sets, and
**0 fallback choice sets**. The log contains no rejected options and no empty
choice payloads. All 12 displayed options were enabled and covered Story, Check,
and Chance:

```
[CHOICE] Choose your next action
  - Follow the old man [Story]
  - Leave without saying anything [Check]
[CHOICE] Continue
  - Continue [Story]
  - Stay with Sim [Story]
  - Leave Sim alone [Check]
[CHOICE] Choose an option
  - Stay silent and observe [Check]
  - Approach him cautiously [Chance]
[CHOICE] Choose your next action.
  - Follow the old man closely. [Story]
  - Stay silent and observe. [Check]
[CHOICE] Continue
  - Continue [Story]
  - Stay Silent [Story]
  - Approach Elara [Check]
```

Both `begin_combat` calls ran full battle-narration sequences and returned to
choice presentation. The 90-minute cap stopped the run before the book ended;
the simulator's `TotalBattles` counter only counts player-chosen battles, so it
reads 0 even though two story-forced combats ran.

### Qwen2.5-3B short game

Config: 1 book, 3-turn cap, 128 new tokens, minimal prompts, greedy DM,
45-minute cap.

Result: timed out at 45 minutes with 5 agent turns, 3 tool calls, 2 parsed
choice sets, and **0 fallback choice sets**. No rejected options or empty
payloads were logged. The first choice set contained only one option (the model
under-produced), the second contained two:

```
[CHOICE] Sim, you hear a low growl. What do you do next?
  - Follow the sound [Story]
[CHOICE] What would you like to do next?
  - Stay still and listen [Story]
  - Check your surroundings [Check]
```

The 3B calls the tool reliably but is 2–4× slower than the 1.5B on this CPU and
produced a thinner first choice set, so the 1.5B remains the recommendation.

A later Qwen3-0.6B run (3 turns, 96 tokens, 15-minute cap) showed the small-model
failure mode clearly:

```
present_choices {"prompt":"What is your next action?","choices":["id|label|actionType|detail"]}
```

The model echoed the schema placeholder as its only choice. The parser correctly
rejected it and the playability invariant inserted `Continue`, so the player was
never left with zero controls. The tool description now carries a concrete valid
example instead of the bare placeholder, which removes this trap.

## Single-prompt tool probe

`GgufSmokeProbe toolprobe <model> <maxTokens> [temps=...] [reps=...]` registers
one `present_choices` tool (same shape as the game, including the example
description), sends one prompt, and prints the resolved format, raw turn, and
parsed call. `temps=` sweeps several temperatures with one model load.

### Qwen3.5-0.8B_Q4_K_S, 64 tokens

```
<function=present_choices>
<parameter=prompt>
example
</parameter>
```

parsed: `present_choices {"prompt":"example"}` — call recognized, `choices` missing.

At 192 tokens it echoes the tool definition JSON and system prompt; the JSON is
malformed, so recovery refuses and `tool=none`. Fallback Continue.

### MiniCPM-V-4_6, 64 tokens

"I'm preparing for my next turn ... I'll call the present_choices tool ..." —
no call, `tool=none`.

### Qwen3-0.6B-Q4_K_M, 64 tokens

```
{"name": "present_choices", "arguments": {"prompt": "now", "choices": ["story_choice", "battle_choice"]}}
```

parsed: `present_choices {"prompt":"now","choices":[...]}` — the array `choices`
shape is coerced into two usable Story options.

### Qwen2.5-1.5B-Q8_0, 64 tokens, 3 reps per temperature

| Temperature | Tool calls parsed | Choice shape |
|---|---|---|
| 0.0 | **3/3** | clean `\n`-separated `id|label|actionType|detail` |
| 0.2 | **3/3** | one rep comma-joined the two entries onto one line |
| 0.4 | **3/3** | two reps comma-joined or dropped a separator |
| 0.6 | 2/3 | one rep produced `tool=none`; the rest were comma-joined |

At 0.0 the model produced the same clean two-choice payload every time:

```
{"name":"present_choices","arguments":{"prompt":"Welcome to the dungeon.",
 "choices":"1|Enter the cave|story|You step into the dark\n
           2|Fight the monster|battle|The beast roars as you fight"}}
```

### Qwen2.5-3B-Q8_0, 64 tokens, 2 reps per temperature

| Temperature | Tool calls parsed | Choice shape |
|---|---|---|
| 0.0 | **2/2** | clean `\n`-separated entries |
| 0.2 | **2/2** | clean `\n`-separated entries |
| 0.4 | **2/2** | one rep used `.|` between entries (one option survives) |

The 3B always called the tool; its only defect was the occasional separator
choice. It is also markedly slower than the 1.5B on this CPU.

### Qwen2-0.5B-Instruct-Q8_0 (original Qwen2)

Its chat template has no tool section (`format=Qwen` is resolved from the
architecture), but the agent prompt teaches the JSON shape and the model follows
it.

Single-prompt probe, 96 tokens, temperature 0.0, 2 reps: **2/2 calls parsed**.
It emits `present_choices` with `prompt` + array `choices`, plus an extra
`required` argument that the binder ignores.

Game runs, seed 42, 4-turn cap, 128 new tokens, minimal prompts:

| Mode | Sampling | Agent turns | Tool calls | Choice sets | Fallbacks | Result |
|---|---|---|---|---|---|---|
| Lenient | creative story / greedy DM | 17 | 6 | 4 | **0** | completed the book in 16.3 min, 2 battles won |
| Loose | creative story / greedy DM | 28 | 5 | 4 | 2 | hit a machine-sleep gap (8.3 h elapsed); not comparable |
| Lenient | all greedy (`--deterministic`) | 11 | 0 | 4 | 4 | model narrated instead of calling; degenerate |

The two Loose fallbacks were `tool=none` after-action turns — the model omitted
`present_choices` entirely. Neither Lenient nor Loose can repair a missing call
(prose is deliberately never mined), so the fallback difference is model/story
variance, not recovery. The creative story sampler made the two runs follow
different prologues before the DM ever produced a call. Forcing every agent
greedy removed the calls altogether, so it is not a useful A/B for recovery.

**Conclusion:** Qwen2-0.5B is playable with Lenient and does not need the Loose
tier: it either calls correctly or omits the call. Keep Lenient as the game
default. Loose's near-miss rescue is covered deterministically by
`ToolCallRecoveryTests` and `ToolIdentifierTests`, and remains opt-in for models
or hosts that actually misspell names or arguments.

Simulator options used for these comparisons:

```
--tool-recovery strict|lenient|loose
--deterministic            (greedy all agents; see the caveat above)
```

## Changes made from these results

- `SamplingConfig.ToolCalling` is now greedy (temperature 0.0). A tool call has
  one correct shape; sampling only added malformed JSON and joined entries.
  Story-writing agents keep their creative presets.
- `AgentOptions.MaxToolCallingTemperature` lowered 0.6 → 0.2, so a saved
  creative temperature cannot undo the reliability gain.
- `present_choices`'s `choices` description now includes a concrete valid
  example (`1|Enter the cave|story|You step into the dark`) instead of the
  `id|label|actionType|detail` placeholder that small models echoed verbatim.
- `ChoiceOptionParser` now splits comma-joined entries when the text after the
  comma starts another `id|label|actionType` entry. Commas inside a detail are
  preserved. This recovers the 0.2–0.4 failure mode where two choices collapsed
  into one.
- `GgufSmokeProbe toolprobe` gained `temp=`/`temps=`/`reps=` so pass rates can be
  measured without reloading the model, and `mode=lenient|loose|strict` to
  compare recovery policies on the same prompt.
- Tool-call recovery now has `Strict`, `Lenient` (default) and `Loose` tiers.
  Argument names match across case and separators in every mode; `Loose` adds
  unique-best fuzzy name/argument repair and refuses to guess at filesystem
  paths. The game stays on `Lenient`; the simulator exposes `--tool-recovery`
  and `--deterministic` for A/B runs.

## Conclusions

- qwen35 loads correctly now; the old `Index was outside the bounds of the array`
  failure is gone. Its tool format is detected as QwenXml and XML calls parse.
- Qwen3.5-0.8B is too weak (and, on this CPU, too slow) to be a DM: incomplete
  arguments at 64 tokens, prompt/schema echo at 192.
- MiniCPM-V 4.6 narrates tool use instead of calling. Recovery deliberately does
  not parse prose, so the player gets `Continue`.
- Qwen3-0.6B-Q4_K_M remains the viable ultra-low-end model, but it needs the
  concrete example in the schema and still loses choices to fallbacks.
- Qwen2-0.5B-Instruct Q8_0 is playable with Lenient — a full book in 16 minutes
  with 0 fallbacks — even though its template has no native tool section. Its
  failures are omitted calls (`tool=none`), not misspelled names, so Loose does
  not improve it.
- **Qwen2.5-1.5B-Instruct Q8_0 is the best small DM tested**: every probe call
  parsed, and at greedy temperature it emits clean choices. In a 90-minute game
  it produced 5 parsed choice sets, 0 fallbacks, and ran two full combats. It is
  the recommended small model for this game.
- Qwen2.5-3B-Instruct Q8_0 is equally reliable for tool calls and also produced
  0 fallbacks in a 45-minute game, but it is 2–4× slower on this hardware and
  produced a thinner first choice set. Prefer the 1.5B unless narration quality
  matters more.
- Greedy DM sampling plus the schema example and comma-split recovery removed the
  fallback choice sets entirely on Qwen2.5. The remaining gap to a full book is
  wall-clock time on this CPU, not parsing.
- Machine: Ryzen 3 2200U (2C/4T), 11.7 GB RAM. Approximate rates: Qwen3-0.6B
  ~1.5 min/turn, Qwen2.5-1.5B ~1.3 s/token (≈80 s per 64-token call),
  Qwen2.5-3B ~1.5–4 min per 64-token call, Qwen3.5-0.8B ~2.5–5 min/turn,
  MiniCPM ~8 min per 128-token turn.
