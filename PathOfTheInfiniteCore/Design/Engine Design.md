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
