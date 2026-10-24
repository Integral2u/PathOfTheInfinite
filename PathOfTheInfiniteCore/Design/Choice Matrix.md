## Choice Matrix and Scene Archetypes

This is the shared reference for `ChoiceRules`, `ChoiceScenarios`, the StoryEngine loop, DesignMode, and agent prompts.

## Action matrix

| ActionType | Turn rule | Consume scope | Starts pending battle | Can resolve battle | Creates story page | Notes |
|---|---|---|---|---|---|---|
| `Story` | `Always` | `ChoiceSet` | no | yes | yes | Narrated action or dialogue. |
| `Check` | `OnSuccess` | `ChoiceSet` | no | yes | yes | Skill/ability/stat test. One attempt; turn only on success. |
| `Chance` | `Never` | `ChoiceSet` | no | no | no | Reward, trap, or contest game. Never offered with a battle. |
| `Battle` | `Always` | `ChoiceSet` | yes | yes | no | Real fight. Pending until won, lost, or negated. |
| `Shop` | `Never` | `None` | no | no | no | Side visit; revisitable; returns to the same choices. |
| `End` | `Always` | `Book` | no | no | yes | Ends and archives the book. |

`OnFailure` exists for future actions but is not assigned yet.

## Compatibility

- A battle and a chance must never appear in the same choice set.
- A battle encounter can be resolved by winning the fight, by a successful `Check`/`Story` action that the DM relays with `encounterResolved: true`, or by another action the DM judges as avoiding it.
- Only shops are revisitable. All other options are consumed from the current choice set when selected.
- `ConsumeScope.Book` is for genuinely permanent one-shots; normal story/check/chance/battle options use `ChoiceSet`.

## Turn behavior

- `Story` and `Battle` always consume a turn.
- `Check` consumes a turn only on success, and the StoryPage heading updates after the check resolves.
- `Chance` and `Shop` do not consume a turn.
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
2. Non-resolving actions resolve normally but do not advance the story while the battle is pending.
3. The DM passes `encounterResolved: true` in `relay_summary` when a check, chance, or story action actually avoided or defeated the encounter.
4. Completing the battle clears the pending encounter.
5. The same encounter choices are re-presented without the consumed action.

## Chance detail format

`<kind>|<gameType>|<target>|<maxRolls>|<stat>|<opponent>|<opponentBonus>`

Examples:

- `reward|ReachTarget|18|3|Luck`
- `trap|ReachTarget|14|3|Stamina`
- `contest|OutRollChallenger|2|3|Skill|Goblin|2`

If the stat is `Luck`, the base roll does not include Luck automatically. The player chooses **Roll** or **Roll with Luck** (adds Luck, consumes 1). Chances remain available at 0 Luck.

## Agent prompt usage

`ChoiceRules.PromptSummary` covers turn rules, consume scope, pending battles, and the battle/chance compatibility rule. `ChoiceScenarios.PromptGuide` covers scene variety. Both are included in the Dungeon Master prompt.
