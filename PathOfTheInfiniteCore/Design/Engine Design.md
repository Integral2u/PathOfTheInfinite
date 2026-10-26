## Engine Design and Contol Flow

This documents outlines program flow and interaction to aid in design of classes and UI interactio and state.

## Stage One: Game Entry
The UI in this case is a WPF Application whi passes an interface of itself to the `Engine.Core` that proceeds to handle all actions after `Initialization`.

| Class | Type | Role |
|---|---|---|
| **MainWindow** | WFP Application | Primary entry point can be replace with other fromt ends, Creates initial enviroment and hands control to GameEngine via 'IMainWindow'
| **GameState** | Enum | Indicates current state
| **IMainWindow** | Interface | Keeps track of UI State and provides UI control, graphics, audio or state setting.
| **GameEngine** | Class | Controls the UI, Game state, Settings, IO, Model and Inference handling
| **Settings** | Class(Serializable) | Keeps records of preferences and system setting, Contains model info for "Story Arc Writer", "Dungeon Master", "Check Narrator" , "Battle Narrator". Generally all models would be the same but could be overriden however "Dungeon Master" must have Tool Calling, recomend TEST command

Process
**MainWindow** is constructed, constructs the GameEngine passing the MainWindows Interface and after initialization an on_loaded event is created to call the 'GameEngine' 'Initialize' method to take control. Must adivise GameEngine on closure of app.

**GameEngine** Loads `Settings` and when initialized starts a Thread that handles Exits and calls `Execute` which handles state machine `GameState`.
| State | Role |
|---|---|
| BOOTSTRAP | Sets initial UI View and if Models have been defined load them, if not simple delay on change to pevent jaring feeling for user and keep consitancy with expectation, This is typical loading sequence and expected to be a longer process. Imidiatly sets state to BOOTING. 

## Book Completion

- The story targets `TargetTurns` (20). An ending warning starts `EndingWarningTurns` (5) before the target.
- At the target the DM is told to wrap up, but the engine allows `EndingGraceTurns` (5) more turns so the model can write a real conclusion. The hard `[ENDING]` marker is sent at turn 25.
- On completion the book is archived, then the UI shows `Book N Success` or `Book N Failure` with the final summary.
- Continuing uses the new-game character flow. Stage one: stat builder on the left, bonus dice roller on a win or character slideshow otherwise. Name, gender, and class are locked; this is the same character starting a new book.
- Stage two mirrors the new-game pre-quest screen: one new ability choice (only unlearned options, hidden if none), a gold-funded item shop, and a read-only character summary on the right. Image-set changes are disabled in this flow, and BACK returns to stat allocation without granting another roll.
- A victory resets Health/Skill/Stamina/Luck to their saved base values first, then grants `ExtraPlayerPointsPerBook` (4) plus a player die roll in bonus stat points and one additional ability (if an unlearned class ability exists). Inventory and gold carry forward, and `StartingGold` (30) is added. Gold is not capped by the character stat maximum.
- A failure grants no bonus roll or ability, restores the book-start stat snapshot, loses the inventory, and leaves the character with `StartingGold` (30).
- Turn-based health loss shows a `-1 Health (Hungry)` alert above the character navigation icon, with a slow fade.
- Instant consumables (for example, an apple) apply immediately and leave the inventory; timed consumables remain until their buff expires.
- Items sold at a market are added back to that shop's for-sale stock at their sale price.
- DesignMode exposes `TEST SUCCESS` and `TEST FAILURE` buttons to complete the current book immediately for end-flow testing.
- After the pre-quest step, the engine rebuilds agent caches, generates a fresh prologue for the next book, and returns to the Begin screen. The same character and book history are retained.
