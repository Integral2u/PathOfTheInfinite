#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Build ``pif_sft.jsonl``: a SharpMind Studio SFT/LoRA corpus for Path of the Infinite.

Every record is a three-message conversation (``system``, ``user``, ``assistant``)
in the ``messages`` layout that ``SftJsonlSource`` auto-detects:

* the system message is the agent prompt dumped by
  ``PathOfTheInfiniteSimulator --dump-prompts`` (see ``Training/README.md``),
  so it is the exact text the app sends at runtime;
* the user message is the exact ``[PHASE:...]`` turn prompt;
* the assistant message is the exact output the app wants: one JSON tool call
  (raw, as ``ToolCallFormat.Qwen`` teaches) or plain prose.

The prompt templates below are checked byte-for-byte against
``prompts/<hero>/choose_sample.txt``, ``consequence_sample.txt`` and
``scene_sample.txt``, which the simulator builds with the real (private)
``StoryEngine`` methods. Run this script after regenerating the dumps; a template
drift fails loudly instead of quietly poisoning the corpus.

Usage:
    python Training/generate_pif_sft.py            # write + validate
    python Training/generate_pif_sft.py --check    # validate only
"""

from __future__ import annotations

import argparse
import json
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
PROMPTS = ROOT / "prompts"
OUTPUT = ROOT / "pif_sft.jsonl"

sys.path.insert(0, str(ROOT))
import pif_sft_data as B  # noqa: E402

TARGET_TURNS = 40
ENDING_WARNING = 5
ENDING_GRACE = 5

TOOL_NAMES = {"present_choices", "relay_summary", "begin_combat", "start_chance", "end_adventure"}
ACTION_TYPES = {"story", "check", "chance", "battle", "shop", "end"}
COMBAT_TYPES = {"battle"}


# ---------------------------------------------------------------------------
# Prompt templates (must match StoryEngine's private builders exactly).
# ---------------------------------------------------------------------------


def ending_guidance(turn: int, can_end_with_tool: bool = True) -> str:
    if turn >= TARGET_TURNS + ENDING_GRACE:
        return (
            f"[ENDING] Turn {turn}/{TARGET_TURNS}. The story must reach its conclusion now. Call end_adventure."
            if can_end_with_tool
            else f"[ENDING] Turn {turn}/{TARGET_TURNS}. Bring the story to its final conclusion now."
        )
    if turn >= TARGET_TURNS:
        return (
            f"[ENDING-WARNING] Turn {turn}/{TARGET_TURNS}. The target has been reached. "
            f"Wrap up the current arc and finish the story within {TARGET_TURNS + ENDING_GRACE - turn} more turn(s)."
        )
    if turn >= TARGET_TURNS - ENDING_WARNING:
        return (
            f"[ENDING-WARNING] Turn {turn}/{TARGET_TURNS}. The story is nearing its conclusion. "
            "Begin steering toward a final outcome."
        )
    return f"Turn {turn}/{TARGET_TURNS}."


CHOOSE_TAIL = """Present the player's choices with present_choices. Use one choice per line: id|label|actionType|detail.
Give 2-4 distinct choices, preferably 3, that follow directly from the scene.
Never present a single option, never only Continue, and never only a battle.
Include at least one non-combat option. Action types: story, check, chance, battle, shop, end.
On this turn call present_choices and nothing else: do not call begin_combat,
start_chance, relay_summary, or end_adventure. A battle belongs in the choices,
as one option among several."""

CONSEQUENCE_TAIL = """Decide the consequence. If a fight begins, call begin_combat and put
a one-sentence intro on it that shows what appears and how the
player's action led to the fight.
If a dice contest begins, call start_chance.
If the story continues, call relay_summary with a one-sentence summary.
If the story ends, call end_adventure."""

AFTER_TAIL = """Present 3 choices that follow this outcome: Continue plus at least two
concrete alternatives that fit the aftermath (for example search the area,
tend wounds, talk, take a different route, or use an ability).
Never present only Continue, and never present a single option.
Call present_choices and nothing else: do not call begin_combat,
start_chance, relay_summary, or end_adventure on this turn.
Do not narrate the next scene. A chance outcome is relayed to the story writer."""

SCENE_TAIL = """Write the next scene in 1-2 short paragraphs (about 70-100 words,
never more than 120 words). Start where the last result left off and
show what happens next because of the player's action; do not recap.
End at a decision point, but do not write the player's choice or the
scene that follows it.
This is a fantasy story, not a coding or technical task: never write
code, Python, pseudocode, error messages, or corrections.
Start with new narration. Do not repeat the opening, the story so far,
these instructions, or any heading/label. Plain prose only.
Never write a choice menu, options, a question to the player, or labels
such as Choice Point:, Choices:, A Decision:, Option 1:, or Background:."""


def abilities_text(abilities: list[str]) -> str:
    # CharacterSheet.AddAbility lowercases every name, so the prompt shows them
    # in lower case.
    return ", ".join(a.lower() for a in abilities)


def choose_prompt(scene, hero, klass, abilities, items, summary, turn):
    story_so_far = "\n".join(summary)
    return (
        "[PHASE:CHOOSE]\n"
        "Scene:\n"
        f"{scene}\n"
        "\n"
        f"Character: {hero} the {klass}\n"
        f"Abilities: {abilities_text(abilities)}\n"
        f"Situational items: {', '.join(items)}\n"
        "Story so far:\n"
        f"{story_so_far}\n"
        "\n"
        f"{ending_guidance(turn)}\n"
        "\n"
        f"{CHOOSE_TAIL}"
    )


def consequence_prompt(scene, label, result, turn_context, summary, turn):
    story_so_far = "\n".join(summary)
    return (
        "[PHASE:CONSEQUENCE]\n"
        "Scene:\n"
        f"{scene}\n"
        "\n"
        f"Player chose: {label}\n"
        "Result:\n"
        f"{result}\n"
        "\n"
        "Turn context:\n"
        f"{turn_context}\n"
        "\n"
        "Story so far:\n"
        f"{story_so_far}\n"
        "\n"
        f"{ending_guidance(turn)}\n"
        "\n"
        f"{CONSEQUENCE_TAIL}"
    )


def after_prompt(scene, result):
    return (
        "[PHASE:AFTER]\n"
        "Scene:\n"
        f"{scene}\n"
        "\n"
        "Just resolved:\n"
        f"{result}\n"
        "\n"
        f"{AFTER_TAIL}"
    )


def scene_prompt(summary, last_result, turn, prologue=None):
    story_so_far = "\n".join(summary)
    opening = ""
    if prologue:
        opening = (
            "Opening (already shown to the player; context only, never copy or paraphrase its sentences):\n"
            f"{prologue}\n"
            "\n"
        )
    return (
        "[PHASE:SCENE]\n"
        f"{opening}Story so far:\n"
        f"{story_so_far}\n"
        "\n"
        "Last result:\n"
        f"{last_result or 'none'}\n"
        "\n"
        f"{ending_guidance(turn, can_end_with_tool=False)}\n"
        "\n"
        f"{SCENE_TAIL}"
    )


def battle_prompt(name, enemy, enemy_type, round_no, dice, result, luck_bonus=0):
    p1, p2, e1, e2, player_total, enemy_total = dice
    luck = f" (+ Luck {luck_bonus})" if luck_bonus > 0 else ""
    return (
        "[PHASE:BATTLE]\n"
        f"Player: {name}\n"
        f"Enemy: {enemy} ({enemy_type})\n"
        f"Round: {round_no}\n"
        f"Player rolls: {p1}, {p2}\n"
        f"Enemy rolls: {e1}, {e2}\n"
        f"Player total: {player_total}{luck}\n"
        f"Enemy total: {enemy_total}\n"
        f"Result: {result}\n"
        "Narrate only this exchange in one short sentence of about 13 words,\n"
        "never more than 17 words. Do not summarize the fight or write a paragraph.\n"
        "This is a fantasy story, not a coding task: never write code or corrections."
    )


# ---------------------------------------------------------------------------
# Assistant targets.
# ---------------------------------------------------------------------------


def tool_call(name: str, arguments: dict) -> str:
    return json.dumps({"name": name, "arguments": arguments}, ensure_ascii=False, separators=(",", ":"))


def choice_lines(options) -> str:
    return "\n".join(f"{oid}|{label}|{kind}|{detail}" for oid, label, kind, detail in options)


def present_choices(prompt: str, options) -> str:
    return tool_call("present_choices", {"prompt": prompt, "choices": choice_lines(options)})


def begin_combat(name, enemy_type, image, intro) -> str:
    return tool_call(
        "begin_combat",
        {"name": name, "type": enemy_type, "image": image, "intro": intro},
    )


def start_chance(game_type, target, max_rolls, stat, kind, opponent=None, bonus=0) -> str:
    arguments = {
        "gameType": game_type,
        "target": target,
        "maxRolls": max_rolls,
        "stat": stat,
        "kind": kind,
    }
    if opponent:
        arguments["opponentName"] = opponent
        arguments["opponentBonus"] = bonus
    return tool_call("start_chance", arguments)


def relay_summary(summary, items=None, abilities=None, gold=0, resolved=False) -> str:
    arguments = {"summary": summary}
    if abilities:
        arguments["grantedAbilities"] = abilities
    if items:
        arguments["grantedItems"] = items
    if gold:
        arguments["gold"] = gold
    if resolved:
        arguments["encounterResolved"] = True
    return tool_call("relay_summary", arguments)


def end_adventure(outcome, summary) -> str:
    return tool_call("end_adventure", {"outcome": outcome, "summary": summary})


# ---------------------------------------------------------------------------
# Corpus assembly.
# ---------------------------------------------------------------------------


class Hero:
    def __init__(self, data):
        self.name = data["hero"]
        self.klass = data["archetype"]
        self.abilities = data["abilities"]
        self.items = data["items"]
        self.dir = PROMPTS / self.name.lower()

    def prompt(self, name: str) -> str:
        return (self.dir / name).read_text(encoding="utf-8")

    @property
    def system(self) -> str:
        return self.prompt("dm_system_prompt.txt")

    @property
    def story_system(self) -> str:
        return self.prompt("story_system_prompt.txt")

    @property
    def prologue_system(self) -> str:
        return self.prompt("prologue_system_prompt.txt")

    @property
    def battle_system(self) -> str:
        return self.prompt("battle_system_prompt.txt")

    @property
    def prologue_first_prompt(self) -> str:
        return self.prompt("prologue_first_prompt.txt")


HEROES = [Hero(h) for h in B.HEROES]


def record(system: str, user: str, assistant: str) -> dict:
    return {
        "messages": [
            {"role": "system", "content": system},
            {"role": "user", "content": user},
            {"role": "assistant", "content": assistant},
        ]
    }


def summary_lines(seed: int, count: int = 3) -> list[str]:
    return [B.GENERIC_SUMMARIES[(seed + i) % len(B.GENERIC_SUMMARIES)] for i in range(count)]


def choose_options(scene: dict, index: int):
    """Vary the set size so the model does not lock onto exactly three options."""
    options = list(scene["options"])

    if index % 6 == 0 and len(options) > 2:
        # A two-option set: keep a story route and the strongest alternative.
        options = [options[0], options[-1]]

    if index % 7 == 0 and len(options) == 3:
        has_battle = any(o[2] == "battle" for o in options)
        extra = (
            ("avoid", "Find another way past", "check", "Luck|10")
            if has_battle
            else ("tracks", "Search the ground for tracks", "check", "Luck|9")
        )
        options = options + [extra]

    if index % 11 == 3:
        options = options + [("end", "Abandon the road and turn back", "end", "abandoned")]

    return options[:4]


def build_choose() -> list[dict]:
    records = []
    for i, scene in enumerate(B.SCENES):
        options = choose_options(scene, i)
        turn = 2 + (i % 30)
        summary = summary_lines(i)
        for hero in (HEROES[i % 4], HEROES[(i + 1) % 4]):
            user = choose_prompt(
                scene["scene"], hero.name, hero.klass, hero.abilities, hero.items, summary, turn
            )
            records.append(record(hero.system, user, present_choices(scene["prompt"], options)))
    return records


def build_after() -> list[dict]:
    records = []
    for i, after in enumerate(B.AFTER):
        options = [("continue", "Continue", "story", "You press on along the road.")] + list(
            after["alternatives"]
        )
        summary = summary_lines(i + 3)
        for hero in (HEROES[i % 4], HEROES[(i + 2) % 4]):
            user = after_prompt(after["scene"], after["result"])
            records.append(
                record(
                    hero.system,
                    user,
                    present_choices("The moment passes. What now?", options),
                )
            )
    return records


def build_consequence_battles() -> list[dict]:
    records = []
    for i, (scene, label, result, name, enemy_type, image, intro) in enumerate(B.BATTLES):
        turn = 4 + i
        summary = summary_lines(i + 1)
        for hero in (HEROES[i % 4], HEROES[(i + 3) % 4]):
            user = consequence_prompt(
                scene, label, result, f"Turn {turn}/{TARGET_TURNS}.", summary, turn
            )
            records.append(record(hero.system, user, begin_combat(name, enemy_type, image, intro)))
    return records


def build_consequence_chances() -> list[dict]:
    records = []
    for i, (scene, label, result, game) in enumerate(B.CHANCES):
        turn = 3 + (i * 2) % 30
        summary = summary_lines(i + 2)
        target = start_chance(
            game["gameType"],
            game["target"],
            game["maxRolls"],
            game["stat"],
            game["kind"],
            game.get("opponentName"),
            game.get("opponentBonus", 0),
        )
        for hero in (HEROES[i % 4], HEROES[(i + 2) % 4]):
            user = consequence_prompt(
                scene, label, result, f"Turn {turn}/{TARGET_TURNS}.", summary, turn
            )
            records.append(record(hero.system, user, target))
    return records


def build_consequence_relay() -> list[dict]:
    records = []
    for i, (scene, label, result, outcome) in enumerate(B.SUMMARIES):
        turn = 3 + (i * 3) % 28
        summary = summary_lines(i)
        target = relay_summary(
            outcome["summary"],
            outcome.get("grantedItems"),
            outcome.get("grantedAbilities"),
            outcome.get("gold", 0),
            outcome.get("encounterResolved", False),
        )
        for hero in (HEROES[i % 4], HEROES[(i + 1) % 4]):
            user = consequence_prompt(
                scene, label, result, f"Turn {turn}/{TARGET_TURNS}.", summary, turn
            )
            records.append(record(hero.system, user, target))
    return records


def build_consequence_endings() -> list[dict]:
    records = []
    for i, (scene, label, result, outcome, summary_text) in enumerate(B.ENDINGS):
        # Deaths and abandonments can land anywhere; victories land at the end.
        turn = TARGET_TURNS + ENDING_GRACE if outcome == "victory" else 8 + i * 3
        summary = summary_lines(i + 4)
        target = end_adventure(outcome, summary_text)
        for hero in (HEROES[i % 4], HEROES[(i + 3) % 4]):
            user = consequence_prompt(
                scene, label, result, f"Turn {turn}/{TARGET_TURNS}.", summary, turn
            )
            records.append(record(hero.system, user, target))
    return records


def build_scenes() -> list[dict]:
    records = []
    for i, scene in enumerate(B.STORY_SCENES):
        turn = 2 + i
        for hero in (HEROES[i % 4], HEROES[(i + 2) % 4]):
            user = scene_prompt(scene["summary"], scene["last_result"], turn)
            records.append(record(hero.story_system, user, scene["prose"]))

    # First scene of a book: the prologue rides along as context.
    for i, prologue in enumerate(B.PROLOGUES[:4]):
        hero = HEROES[i]
        text = prologue.format(hero=hero.name, archetype=hero.klass)
        user = scene_prompt(["The adventure is about to begin."], "", 1, prologue=text)
        records.append(record(hero.story_system, user, B.STORY_SCENES[i]["prose"]))
    return records


def build_prologues() -> list[dict]:
    records = []
    for i, prologue in enumerate(B.PROLOGUES):
        for hero in (HEROES[i % 4], HEROES[(i + 2) % 4]):
            text = prologue.format(hero=hero.name, archetype=hero.klass)
            records.append(record(hero.prologue_system, hero.prologue_first_prompt, text))
    return records


def build_battles() -> list[dict]:
    records = []
    for i, (side, line) in enumerate(B.BATTLE_LINES):
        _, _, _, name, enemy_type, _, _ = B.BATTLES[i % len(B.BATTLES)]
        p1, p2 = 1 + (i * 3) % 6, 1 + (i * 5 + 2) % 6
        e1, e2 = 1 + (i * 7 + 1) % 6, 1 + (i * 11 + 3) % 6
        luck = 2 if i % 5 == 0 else 0
        player_total = p1 + p2 + 7 + luck
        enemy_total = e1 + e2 + 6
        if side == "player":
            result = f"{name} is defeated."
        elif side == "enemy":
            result = "The player is overcome."
        else:
            result = "The exchange continues."
        hero = HEROES[i % 4]
        user = battle_prompt(
            hero.name,
            name,
            enemy_type,
            1 + i % 6,
            (p1, p2, e1, e2, player_total, enemy_total),
            result,
            luck,
        )
        records.append(record(hero.battle_system, user, line))
    return records


# ---------------------------------------------------------------------------
# Self-checks.
# ---------------------------------------------------------------------------


def check_templates() -> None:
    hero = HEROES[0]
    scene = "A stone bridge arches over a black rush of water."
    checks = [
        (
            "choose_sample.txt",
            choose_prompt(scene, hero.name, hero.klass, ["Convince", "Second Wind"], ["Rope", "Torch"], ["You entered the wood at dusk."], 3),
        ),
        (
            "consequence_sample.txt",
            consequence_prompt(
                scene,
                "Pay the toll",
                "You toss coins into the dark.",
                "Turn 3/40.",
                ["You entered the wood at dusk."],
                3,
            ),
        ),
        (
            "scene_sample.txt",
            scene_prompt(["You entered the wood at dusk."], "", 3),
        ),
    ]
    for name, rendered in checks:
        expected = hero.prompt(name)
        if rendered != expected:
            raise SystemExit(
                f"template drift: {name} does not match the dumped prompt.\n"
                f"--- expected ({len(expected)} chars) ---\n{expected!r}\n"
                f"--- rendered ({len(rendered)} chars) ---\n{rendered!r}"
            )


def parse_choice_lines(text: str):
    options = []
    for line in text.splitlines():
        line = line.strip()
        if not line:
            continue
        parts = line.split("|", 3)
        options.append(parts)
    return options


def validate(records: list[dict], monsters: set[str]) -> dict:
    problems: list[str] = []
    counts: dict[str, int] = {}

    story_systems = {hero.story_system for hero in HEROES}
    prologue_systems = {hero.prologue_system for hero in HEROES}
    battle_systems = {hero.battle_system for hero in HEROES}

    for index, rec in enumerate(records):
        messages = rec.get("messages") or []
        roles = [m.get("role") for m in messages]
        if roles != ["system", "user", "assistant"]:
            problems.append(f"record {index}: roles {roles}")
            continue

        system = messages[0]["content"]
        user = messages[1]["content"]
        assistant = messages[2]["content"]

        if not system.strip() or not user.strip() or not assistant.strip():
            problems.append(f"record {index}: empty message")

        if system in prologue_systems:
            kind = "prologue"
        elif system in story_systems:
            kind = "scene"
        elif system in battle_systems:
            kind = "battle"
        else:
            kind = "dm"

        if kind == "dm" and not user.startswith("[PHASE:"):
            problems.append(f"record {index}: user prompt has no phase marker")

        if assistant.lstrip().startswith("{"):
            try:
                call = json.loads(assistant)
            except json.JSONDecodeError as ex:
                problems.append(f"record {index}: assistant is not valid JSON ({ex})")
                continue

            name = call.get("name")
            arguments = call.get("arguments")
            counts[name] = counts.get(name, 0) + 1
            if name not in TOOL_NAMES:
                problems.append(f"record {index}: unknown tool {name!r}")
                continue
            if not isinstance(arguments, dict):
                problems.append(f"record {index}: arguments is not an object")
                continue

            if name == "present_choices":
                options = parse_choice_lines(arguments.get("choices", ""))
                if not 2 <= len(options) <= 4:
                    problems.append(f"record {index}: {len(options)} choices")
                kinds = [o[2] if len(o) > 2 else "" for o in options]
                for option in options:
                    if len(option) != 4:
                        problems.append(f"record {index}: malformed choice {option!r}")
                        continue
                    oid, label, kind, detail = option
                    if not oid or not label:
                        problems.append(f"record {index}: empty id/label {option!r}")
                    if kind not in ACTION_TYPES:
                        problems.append(f"record {index}: bad action type {kind!r}")
                        continue
                    if kind == "battle":
                        parts = detail.split("|")
                        if len(parts) != 3:
                            problems.append(f"record {index}: battle detail {detail!r}")
                        elif parts[2] not in monsters:
                            problems.append(f"record {index}: unknown monster image {parts[2]!r}")
                    elif kind == "check":
                        parts = detail.split("|")
                        if len(parts) != 2 or not parts[1].isdigit():
                            problems.append(f"record {index}: check detail {detail!r}")
                    elif kind == "chance":
                        parts = detail.split("|")
                        if len(parts) < 5 or parts[0] not in {"reward", "trap", "contest"}:
                            problems.append(f"record {index}: chance detail {detail!r}")
                    elif kind == "shop":
                        if ":" not in detail:
                            problems.append(f"record {index}: shop detail {detail!r}")
                    elif kind == "end":
                        if detail not in {"victory", "death", "abandoned"}:
                            problems.append(f"record {index}: end detail {detail!r}")
                    elif kind == "story" and not detail:
                        problems.append(f"record {index}: story detail is empty")
                if all(k in COMBAT_TYPES for k in kinds):
                    problems.append(f"record {index}: only battle options")
                if "battle" in kinds and "chance" in kinds:
                    problems.append(f"record {index}: battle and chance together")
                if "battle" not in kinds and not any(k in {"story", "check", "chance", "shop", "end"} for k in kinds):
                    problems.append(f"record {index}: no non-combat option")

            elif name == "begin_combat":
                if not arguments.get("name") or not arguments.get("type"):
                    problems.append(f"record {index}: begin_combat missing name/type")
                if arguments.get("image") and arguments["image"] not in monsters:
                    problems.append(f"record {index}: unknown image {arguments['image']!r}")
                if not arguments.get("intro"):
                    problems.append(f"record {index}: begin_combat missing intro")

            elif name == "start_chance":
                if arguments.get("kind") not in {"reward", "trap", "contest"}:
                    problems.append(f"record {index}: bad chance kind {arguments.get('kind')!r}")

            elif name == "end_adventure":
                if arguments.get("outcome") not in {"victory", "death", "abandoned"}:
                    problems.append(f"record {index}: bad outcome {arguments.get('outcome')!r}")
        else:
            counts["prose"] = counts.get("prose", 0) + 1
            words = len(assistant.split())
            if assistant.strip().startswith("[PHASE:"):
                problems.append(f"record {index}: prose echoes a phase marker")
            if "you are an ai" in assistant.lower() or "as an ai" in assistant.lower():
                problems.append(f"record {index}: AI disclaimer in prose")
            if kind == "battle" and not 5 <= words <= 22:
                problems.append(f"record {index}: battle line is {words} words")
            if kind == "scene" and words > 125:
                problems.append(f"record {index}: scene is {words} words")
            if kind == "prologue" and not 40 <= words <= 100:
                problems.append(f"record {index}: prologue is {words} words")

    if problems:
        for problem in problems[:25]:
            print("  !", problem)
        raise SystemExit(f"{len(problems)} validation problem(s)")

    return counts


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true", help="validate the existing file only")
    args = parser.parse_args()

    if args.check:
        records = [json.loads(line) for line in OUTPUT.read_text(encoding="utf-8").splitlines() if line.strip()]
    else:
        check_templates()
        records = (
            build_choose()
            + build_after()
            + build_consequence_battles()
            + build_consequence_chances()
            + build_consequence_relay()
            + build_consequence_endings()
            + build_scenes()
            + build_prologues()
            + build_battles()
        )
        random.Random(20261117).shuffle(records)

    monsters = set()
    for hero in HEROES:
        marker = "set the image field to one of these known monsters: "
        text = hero.system
        start = text.find(marker)
        if start >= 0:
            start += len(marker)
            end = text.find(". Use the exact name", start)
            monsters.update(n.strip() for n in text[start:end].split(","))

    counts = validate(records, monsters)

    if not args.check:
        with OUTPUT.open("w", encoding="utf-8", newline="\n") as handle:
            for rec in records:
                handle.write(json.dumps(rec, ensure_ascii=False) + "\n")

    chars = sum(len(m["content"]) for rec in records for m in rec["messages"])
    print(f"records      {len(records)}")
    print(f"characters   {chars:,}")
    print(f"output       {OUTPUT}")
    for key in sorted(counts):
        print(f"  {key:<18} {counts[key]}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
