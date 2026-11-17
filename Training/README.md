# Path of the Infinite — SFT / LoRA corpus

This folder builds `pif_sft.jsonl`, a supervised fine-tuning corpus that teaches a
small local model the two things the game actually asks of it:

1. **The PIF tool contract** — `present_choices`, `relay_summary`, `begin_combat`,
   `start_chance`, `end_adventure`, in the raw JSON shape that
   `ToolCallFormat.Qwen` teaches (`{"name":...,"arguments":{...}}`, no wrapper).
2. **The house prose style** — 70–100-word scenes, one-sentence battle beats, and
   80-word prologues in the terse second-person voice of the Fighting Fantasy
   books in `..\..\Path of the Infinite\Sample Books` (style only; nothing is
   copied from them).

Training is the *last* resort. The app works untrained; this corpus exists to make
a 0.6B-class model stop producing one-option choice sets and bloated scenes.

## Files

| File | What it is |
| --- | --- |
| `pif_sft_data.py` | Hand-written content banks: 40 choice scenes, 20 post-action scenes, 15 battles, 15 dice contests, 25 relay outcomes, 10 endings, 20 story scenes, 8 prologues, 40 battle lines. Original prose. |
| `generate_pif_sft.py` | Assembles the banks into conversations, self-checks its prompt templates against the dumped references, writes `pif_sft.jsonl`, then validates every record. |
| `pif_sft.jsonl` | The generated corpus — 350 records, 2.1M characters, one JSON object per line. |
| `prompts/<hero>/` | The exact system prompts and sample turn prompts the game sends, dumped from the real agent builders. |

## Why the prompts are dumped, not copied

The DM prompt is ~6.6k characters and is assembled at runtime from the hero, the
monster image list, and the tool list. Hand-copying it into a Python string would
drift the moment a rule changes. Instead:

```
PathOfTheInfiniteSimulator --dump-prompts <dir> --hero-name <Hero>
```

writes `dm_system_prompt.txt`, `story_system_prompt.txt`,
`prologue_system_prompt.txt`, `battle_system_prompt.txt`,
`prologue_first_prompt.txt`, plus `choose_sample.txt`, `consequence_sample.txt`
and `scene_sample.txt`. The sample turn prompts are produced by `StoryEngine`'s
real private builders via reflection, so they are byte-for-byte what a turn
looks like. No model is loaded and no story is played.

`PromptDumper` also mirrors `ChatSession`: for a GGUF with a Jinja chat template
the template renders the tool schemas, so `ToolListInPrompt` is false and the
agent prompt lists only the tool *names*. The corpus therefore matches what the
model sees in the app, not a richer training-only prompt.

## Regenerate

```powershell
# 1. Dump the live prompts for each hero the generator knows about.
$root = 'Training\prompts'
foreach ($h in 'Kaelen','Mira','Tor','Sel') {
    dotnet run --project PathOfTheInfiniteSimulator -- --dump-prompts "$root\$($h.ToLower())" --hero-name $h
}

# 2. Build and validate the corpus (`py` is the Windows launcher; `python` elsewhere).
py Training\generate_pif_sft.py

# 3. Validate an existing file without rewriting it.
py Training\generate_pif_sft.py --check
```

Step 2 fails loudly if a template no longer matches the dumped sample, so a
changed rule in `StoryEngine` cannot silently poison the data. Re-run the dumps
first, then fix the template, then regenerate.

The generator shuffles with a fixed seed (`20261117`), so the file is
reproducible.

## What the corpus contains

| Target | Records | Prompt |
| --- | --- | --- |
| `present_choices` | 120 | `[PHASE:CHOOSE]` and `[PHASE:AFTER]` |
| `relay_summary` | 50 | `[PHASE:CONSEQUENCE]` |
| `begin_combat` | 30 | `[PHASE:CONSEQUENCE]` |
| `start_chance` | 30 | `[PHASE:CONSEQUENCE]` |
| `end_adventure` | 20 | `[PHASE:CONSEQUENCE]` |
| prose (scenes, prologues, battle beats) | 100 | `[PHASE:SCENE]`, prologue, `[PHASE:BATTLE]` |

Every record is a three-message conversation in the `messages` layout
(`system`, `user`, `assistant`) that Studio's `SftJsonlSource` auto-detects, so
`ConversationTokenizer` masks exactly the assistant span and nothing else.

Choice sets are deliberately varied: mostly three options, sometimes two,
sometimes four, always at least one non-combat route, never a single option,
never only a battle. Post-action sets always start with Continue and add at
least two concrete alternatives. Every `begin_combat` carries an `intro`
sentence, because the app shows it before the battle page.

The validator enforces all of that mechanically: option counts and action
types, detail shapes per action type, monster images against the real asset
list, chance kinds, ending outcomes, scene/prologue word ceilings, and no
`[PHASE:` echoes or "as an AI" disclaimers in prose.

## Validate against the trainer

Checked with Studio's own pipeline (`SftJsonlSource` + `ConversationTokenizer` +
the Qwen3-0.6B tokenizer and Jinja template):

```
SftJsonlSource  records=350 skipped=0 files=1
formatter       JinjaTemplateFormatter
tokens          avg=1438 max=1863 over-3072=0
assistant mask  avg=57 records-without-mask=0
```

That is: every record parses, every record fits a 3072-token sequence, and every
record has a non-empty loss mask.

## Studio recipe

Import `Training\pif_sft.jsonl` as an SFT JSONL source, pick the target model
(`Qwen3-0.6B-Q8_0` is the smallest model that can DM at all — the 0.5B and
270M models were measured below the usable floor), and start from this LoRA
configuration:

| Setting | Value |
| --- | --- |
| Method | LoRA SFT |
| Rank | 8–16 (start at 8) |
| Alpha | 16–32 (2× rank) |
| Target modules | `q_proj k_proj v_proj o_proj` |
| Sequence length | 3072 |
| Steps | 50–200 for a smoke test, 200–500+ for a real run |
| Learning rate | Studio default, then halve if loss oscillates |

Fast iteration matters more than a perfect first run: do a 50–100 step pass,
merge, and play two turns in the app. A useful checkpoint fixes the single-option
choice sets immediately; if it has not by 200 steps, the data or the rank is
wrong, not the step count.

## Known limits

- The corpus is 350 records — enough to shape format and length, not to teach
  prose range. It will make a small model *reliable*, not *varied*.
- `ConversationTokenizer` does not pass tool schemas to the formatter, so the
  training prompt omits the template's `<tools>` block. The schemas are still
  demonstrated in every tool-call target and restated in the DM rules, so the
  model learns the call shape from the targets.
- The dumps are Knight-archetype heroes; only the name and the prompt's hero
  fields differ between the four dumps.
- Regenerate after any change to `AgentBuilders`, `DungeonMasterTools`, or the
  phase prompt builders in `StoryEngine`. The template self-check catches prompt
  drift; it cannot catch a stale dump of an unchanged template.
