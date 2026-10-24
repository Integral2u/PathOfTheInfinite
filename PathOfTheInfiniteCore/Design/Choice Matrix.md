## Choice Matrix and Scene Archetypes

This is the shared reference for `ChoiceRules`, `ChoiceScenarios`, the StoryEngine loop, DesignMode, and agent prompts.

## Action matrix

| ActionType | Takes a turn | Revisit | One-shot per book | Starts pending battle | Creates story page | Notes |
|---|---|---:|---:|---:|---:|---|
| `Story` | yes | no | yes | no | yes | Narrated action or dialogue. Can resolve an encounter through the DM relay. |
| `Check` | yes | no | yes | no | yes | Skill/stat check. One attempt. |
| `Chance` | yes | no | yes | no | no | Dice game. `reward`, `trap`, or `contest`; uses its own ChancePage. |
| `Battle` | yes | no | yes | yes | no | Must be fought to resolution unless the encounter is negated by another action. |
| `Shop` | no | yes | no | no | no | Side visit. Returns to the same choices. Active items cannot be sold. |
| `End` | yes | no | yes | no | yes | Ends the book and archives it. |

## Scene archetypes

| Scene | Options | Shape |
|---|---|---|
| `Fork` | Take left / middle / right | 2-3 travel choices, no forced interaction |
| `Encounter` | Fight / sneak (chance) / talk | Real fight plus avoidance or negotiation |
| `Market` | Visit market / continue | Shop is optional and does not consume a turn |
| `Treasure` | Open chest (chance reward) / leave | Chance reward, not a battle |
| `Hazard` | Shelter (story) / push through (chance trap) / search (check) | Chance/check plus a story alternative |

## Pending encounters

1. A `Battle` option sets `SaveGame.PendingBattle`.
2. Non-battle actions resolve normally but do not advance the story while the battle is pending.
3. The DM may pass `encounterResolved: true` in `relay_summary` when a check, chance, or story action actually avoided or defeated the encounter.
4. Choosing the battle and completing it clears the pending encounter.
5. Only shops remain revisitable; consumed non-shop options are removed and their IDs are recorded in `SaveGame.UsedOneShotChoices`.

## Chance detail format

`<kind>|<gameType>|<target>|<maxRolls>|<stat>|<opponent>|<opponentBonus>`

Examples:

- `reward|ReachTarget|18|3|Luck`
- `trap|ReachTarget|14|3|Stamina`
- `contest|OutRollChallenger|2|3|Skill|Goblin|2`

If the stat is `Luck`, the base roll does not include Luck automatically. The player chooses **Roll** (no Luck cost) or **Roll with Luck** (adds Luck, consumes 1). Chances remain available at 0 Luck.

## Agent prompt usage

`ChoiceRules.PromptSummary` covers turn cost, revisiting, pending battles, and chance kinds. `ChoiceScenarios.PromptGuide` covers scene variety. Both are included in the Dungeon Master prompt so real-model output follows the same contract as DesignMode.
