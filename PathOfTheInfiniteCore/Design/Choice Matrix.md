## Choice Matrix and Scene Archetypes

This is the shared reference for `ChoiceRules`, `ChoiceScenarios`, the StoryEngine loop, DesignMode, and agent prompts.

## Action matrix

| ActionType | Turn rule | Consume scope | Starts pending battle | Can resolve battle | Creates story page | Notes |
|---|---|---|---|---|---|---|
| `Story` | `Always` | `ChoiceSet` | no | no | yes | Narrated action or dialogue. Inactive while a battle is pending. |
| `Check` | `OnSuccess` | `ChoiceSet` | no | yes | yes | Skill/ability/stat test. One attempt; turn only on success. |
| `Chance` | `Never` | `ChoiceSet` | no | no | no | Reward, trap, or contest game. Never offered with a battle. |
| `Battle` | `Never` | `ChoiceSet` | yes | yes | no | Real fight. Pending until won, lost, or negated. Present post-battle choices including Continue. |
| `Shop` | `Never` | `None` | no | no | no | Side visit; revisitable; returns to the same choices. |
| `End` | `Always` | `Book` | no | no | yes | Ends and archives the book. |

`OnFailure` exists for future actions but is not assigned yet.

## Compatibility

- A battle and a chance must never appear in the same choice set.
- A battle encounter can be resolved by winning the fight or by a successful `Check` that the DM relays with `encounterResolved: true`. While a battle is pending, only `Battle` and `Check` options remain active; `Story`, `Chance`, `Shop`, and `End` options are disabled.
- Only shops are revisitable. All other options are consumed from the current choice set when selected.
- `ConsumeScope.Book` is for genuinely permanent one-shots; normal story/check/chance/battle options use `ChoiceSet`.

## Turn behavior

- `Story` and `End` always consume a turn.
- `Check` consumes a turn only on success, and the StoryPage heading updates after the check resolves.
- `Battle`, `Chance`, and `Shop` do not consume a turn.
- A battle does not write the next scene. This applies whether the player chose a battle option or the DM started one with `begin_combat`. When it ends, the DM presents post-action choices and at least a `Continue` story option; selecting that continues the story and consumes a turn.
- A chance that should drive the story forward is currently a per-action limitation; if a future chance must consume a turn, it needs a per-option override or a separate action type.

## Scene archetypes

| Scene | Options | Shape |
|---|---|---|
| `Fork` | Take left / middle / right | 2-3 travel choices, no forced interaction |
| `Encounter` | Fight / sneak (`Check`) / talk | Real fight plus a check-based avoidance or negotiation |
| `Market` | Visit market / continue | Shop is optional and does not consume a turn |
| `Treasure` | Open chest (chance reward) / leave | Chance reward, not a battle |
| `Hazard` | Shelter (story) / push through (chance trap) / search (check) | Chance/check plus a story alternative |

## Pending encounters

1. A `Battle` option sets `SaveGame.PendingBattle`.
2. Only `Battle` and `Check` options that can resolve the battle remain active; `Story`, `Chance`, `Shop`, and `End` options are disabled.
3. A successful `Check` can clear the pending encounter when the DM passes `encounterResolved: true` in `relay_summary`.
4. Completing the battle clears the pending encounter.
5. A chance is never offered while a battle is pending.
6. After a battle, the DM presents post-action choices (including at least `Continue`) instead of writing the next scene. Selecting `Continue` runs the normal story beat.

## Chance detail format

`<kind>|<gameType>|<target>|<maxRolls>|<stat>|<opponent>|<opponentBonus>`

Examples:

- `reward|ReachTarget|18|3|Luck`
- `trap|ReachTarget|14|3|Stamina`
- `contest|OutRollChallenger|2|3|Skill|Goblin|2`

If the stat is `Luck`, the base roll does not include Luck automatically. The player chooses **Roll** or **Roll with Luck** (adds Luck, consumes 1). Chances remain available at 0 Luck.

## Agent prompt usage

`ChoiceRules.PromptSummary` covers turn rules, consume scope, pending battles, and the battle/chance compatibility rule. `ChoiceScenarios.PromptGuide` covers scene variety. Both are included in the Dungeon Master prompt.
