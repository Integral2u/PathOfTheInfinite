# -*- coding: utf-8 -*-
"""Hand-written content banks for the Path of the Infinite SFT generator.

The prose here is original, written in the terse second-person style of the
Fighting Fantasy books in ``Sample Books``. No text is copied from those books.

Option tuples are (id, label, actionType, detail). ``detail`` follows the PIF
contract:
  story  -> a short consequence sentence
  check  -> stat|difficulty
  chance -> kind|gameType|target|maxRolls|stat[|opponent|bonus]
  battle -> name|type|image
  shop   -> name|ware:cost;ware:cost
"""

# Hero variants cycled through every scene so the DM sees the same scene shape
# with different names, classes, abilities and packs.
HEROES = [
    {
        "hero": "Kaelen",
        "archetype": "Knight",
        "abilities": ["Convince", "Second Wind", "Stand Guard"],
        "items": ["Rope", "Torch", "Medicine"],
    },
    {
        "hero": "Mira",
        "archetype": "Theif",
        "abilities": ["Pick Lock", "Stealth", "Hide"],
        "items": ["Lockpicks", "Lantern", "Lucky Coin"],
    },
    {
        "hero": "Tor",
        "archetype": "Barbarian",
        "abilities": ["Force Open", "Smash Through", "Feat of Strength"],
        "items": ["Rope", "Antidote", "Torch"],
    },
    {
        "hero": "Sel",
        "archetype": "Wizard",
        "abilities": ["Healing", "Confuse", "Wisdom"],
        "items": ["Potion of Clarity", "Map Fragment", "Torch"],
    },
]

GENERIC_SUMMARIES = [
    "You entered the wood at dusk.",
    "You crossed the old bridge before dark.",
    "You have been walking for two days.",
    "You left the last village at first light.",
    "You followed the river until the road turned inland.",
    "You have not seen another traveller since noon.",
    "The rain has been steady since morning.",
    "You slept badly under a hedge.",
]

# ---------------------------------------------------------------------------
# CHOOSE scenes: 40 shapes, each with 2-4 options.
# ---------------------------------------------------------------------------

SCENES = [
    {
        "scene": "The trail forks beneath a leaning waystone. To the left, the ground falls away into a misted hollow. To the right, a ridge climbs through wind-bent pines. A narrow track runs between them, half lost in fern.",
        "prompt": "The path splits ahead. Which way do you go?",
        "options": [
            ("hollow", "Take the misted hollow", "story", "You descend into the wet dark."),
            ("ridge", "Climb the windy ridge", "check", "Stamina|10"),
            ("track", "Follow the hidden track", "story", "You push through the ferns."),
        ],
    },
    {
        "scene": "A stone bridge arches over a black rush of water. Beneath it, something huge shifts in the shadows, and a low voice asks for a toll.",
        "prompt": "The bridge is guarded. What do you do?",
        "options": [
            ("pay", "Pay the toll", "story", "You toss coins into the dark."),
            ("fight", "Fight the bridge troll", "battle", "Bridge Troll|humanoid|Ogre"),
            ("talk", "Talk your way across", "check", "Luck|10"),
        ],
    },
    {
        "scene": "A ruined chapel leans against the hillside, its roof open to the sky. Wind moves through the empty windows, and a faint light flickers at the altar.",
        "prompt": "The chapel waits. What now?",
        "options": [
            ("altar", "Approach the altar", "chance", "reward|ReachTarget|18|3|Luck"),
            ("pews", "Search the pews", "check", "Luck|9"),
            ("leave", "Leave the chapel", "story", "You turn back to the road."),
        ],
    },
    {
        "scene": "A chest sits in the hollow of a fallen oak, its iron bands furred with moss. The lid is closed, and the wood beneath it is disturbed.",
        "prompt": "The chest waits in the hollow. What do you do?",
        "options": [
            ("open", "Open the chest", "chance", "reward|ReachTarget|18|3|Luck"),
            ("traps", "Check it for traps", "check", "Skill|10"),
            ("leave", "Leave it and move on", "story", "You leave the chest to the wood."),
        ],
    },
    {
        "scene": "Lanterns and canvas stalls crowd the roadside. A spice seller calls out, a smith hammers at a bent blade, and the road slips away beyond the last cart.",
        "prompt": "A market waits beside the road. What now?",
        "options": [
            ("shop", "Visit the market", "shop", "Market|Rope:10;Torch:8;Potion of Grace:20;Lantern:20"),
            ("road", "Continue along the road", "story", "You leave the lanterns behind."),
            ("ask", "Ask about the road ahead", "check", "Luck|9"),
        ],
    },
    {
        "scene": "A traveller sits against a milestone, one hand pressed to a red stain on his coat. His horse stands nearby, head lowered.",
        "prompt": "The wounded traveller looks up. What do you do?",
        "options": [
            ("help", "Tend his wound", "check", "Skill|10"),
            ("ask", "Ask what happened", "story", "He tells you of riders on the road."),
            ("leave", "Leave him and hurry on", "story", "You keep to the road."),
        ],
    },
    {
        "scene": "A cave mouth opens in the hillside, breathing cold air. Scratches mark the stone around it, and the smell of old smoke drifts out.",
        "prompt": "The cave waits. Do you go in?",
        "options": [
            ("enter", "Enter the cave", "story", "You step into the cold dark."),
            ("search", "Search the entrance", "check", "Luck|10"),
            ("camp", "Make camp outside", "story", "You build a fire by the mouth."),
        ],
    },
    {
        "scene": "Stone steps descend into a crypt. Sarcophagi line the walls, and a single candle burns at the far end, though no hand tends it.",
        "prompt": "The crypt is silent. What do you do?",
        "options": [
            ("candle", "Approach the candle", "chance", "trap|ReachTarget|14|3|Luck"),
            ("lid", "Open a sarcophagus", "check", "Skill|11"),
            ("leave", "Climb back to the light", "story", "You retreat up the steps."),
        ],
    },
    {
        "scene": "The river runs fast and brown between steep banks. A rope hangs from a tree on the far side, and old footprints lead into the water.",
        "prompt": "The river blocks the way. How do you cross?",
        "options": [
            ("swim", "Swim across", "check", "Stamina|11"),
            ("rope", "Pull yourself along the rope", "check", "Skill|10"),
            ("upstream", "Follow the bank upstream", "story", "You walk until the water narrows."),
        ],
    },
    {
        "scene": "Three figures step from the trees, scarves over their faces. One holds out a hand. 'Road's not free,' he says.",
        "prompt": "The bandits wait. What do you do?",
        "options": [
            ("pay", "Pay them off", "story", "You hand over a few coins."),
            ("fight", "Draw your blade", "battle", "Bandit|humanoid|Bandit"),
            ("talk", "Talk them down", "check", "Luck|10"),
        ],
    },
    {
        "scene": "Storm clouds gather over a narrow cave mouth. The road ahead is lost in rain, and thunder rolls across the hills.",
        "prompt": "The storm is closing in. What do you do?",
        "options": [
            ("cave", "Shelter in the cave", "story", "You duck into the dry dark."),
            ("storm", "Push through the storm", "chance", "trap|ReachTarget|14|3|Stamina"),
            ("search", "Search for another way", "check", "Skill|10"),
        ],
    },
    {
        "scene": "A stone shrine stands at the crossroads, its figure worn featureless. Offerings rot at its feet: bread, coins, a child's wooden horse.",
        "prompt": "The shrine waits. What do you do?",
        "options": [
            ("offer", "Leave an offering", "chance", "reward|ReachTarget|16|3|Luck"),
            ("pray", "Pray at the shrine", "check", "Luck|9"),
            ("pass", "Pass it by", "story", "You walk on without stopping."),
        ],
    },
    {
        "scene": "The tunnel ahead is choked with pale web. Something moves behind it, patient and many-legged, and the bones of small animals hang in the strands.",
        "prompt": "The web blocks the tunnel. What do you do?",
        "options": [
            ("burn", "Burn the web", "check", "Skill|10"),
            ("fight", "Cut through the spider", "battle", "Giant Spider|beast|Giant Spider"),
            ("back", "Back away quietly", "story", "You retreat the way you came."),
        ],
    },
    {
        "scene": "An old well stands in the yard, its rope frayed and its bucket long gone. Coins glint at the bottom, far below.",
        "prompt": "The well waits. What do you do?",
        "options": [
            ("climb", "Climb down the well", "check", "Stamina|11"),
            ("fish", "Fish for the coins", "chance", "reward|ReachTarget|15|3|Luck"),
            ("leave", "Leave the well alone", "story", "You turn away from the dark water."),
        ],
    },
    {
        "scene": "A door of black oak bars the passage, its lock green with age. Faint singing comes from the other side.",
        "prompt": "The door is locked. What do you do?",
        "options": [
            ("pick", "Pick the lock", "check", "Skill|10"),
            ("break", "Break it down", "check", "Stamina|11"),
            ("listen", "Listen at the door", "story", "You press an ear to the wood."),
        ],
    },
    {
        "scene": "A patrol of armoured riders comes up the road, banners wet with rain. Their captain raises a hand for you to halt.",
        "prompt": "The patrol blocks the road. What do you do?",
        "options": [
            ("answer", "Answer their questions", "check", "Luck|10"),
            ("fight", "Stand your ground", "battle", "Orc Warrior|humanoid|Orc Warrior"),
            ("slip", "Slip into the trees", "check", "Skill|11"),
        ],
    },
    {
        "scene": "A merchant's cart has lost a wheel in the mud. The merchant waves you down, offering a discount for help.",
        "prompt": "The merchant needs help. What do you do?",
        "options": [
            ("help", "Help lift the cart", "check", "Stamina|10"),
            ("shop", "Browse the cart", "shop", "Cart|Rope:8;Torch:6;Medicine:10;Map Fragment:10"),
            ("leave", "Leave them to it", "story", "You walk on past the cart."),
        ],
    },
    {
        "scene": "Fog lies over the marsh in slow coils. Reeds whisper on every side, and the path ahead is no more than a darker line in the water.",
        "prompt": "The marsh is thick with fog. What do you do?",
        "options": [
            ("follow", "Follow the dark line", "check", "Luck|10"),
            ("wait", "Wait for the fog to lift", "story", "You crouch among the reeds."),
            ("wade", "Wade toward the lights", "chance", "trap|ReachTarget|13|3|Stamina"),
        ],
    },
    {
        "scene": "The pass narrows between two grey cliffs. Bones and broken shields litter the ground, and a cold wind carries a distant howl.",
        "prompt": "The pass is narrow and grim. What do you do?",
        "options": [
            ("push", "Push through the pass", "check", "Stamina|11"),
            ("camp", "Camp and wait for dawn", "story", "You find shelter under the cliff."),
            ("fight", "Face the howling beast", "battle", "Wolf|beast|Wolf"),
        ],
    },
    {
        "scene": "A camp stands empty beside the trail: cold fire, torn tent, a pack half-buried in leaves. Nothing moves.",
        "prompt": "The camp is abandoned. What do you do?",
        "options": [
            ("search", "Search the camp", "chance", "reward|ReachTarget|15|3|Luck"),
            ("tracks", "Read the tracks", "check", "Luck|9"),
            ("leave", "Leave the camp", "story", "You move on quickly."),
        ],
    },
    {
        "scene": "A great bear sleeps in the hollow ahead, its breath slow and heavy. The trail passes within a few paces of its paws.",
        "prompt": "The beast is asleep. What do you do?",
        "options": [
            ("sneak", "Sneak past", "check", "Skill|11"),
            ("wake", "Wake it and fight", "battle", "Bear|beast|Bear"),
            ("around", "Take the long way around", "story", "You circle wide through the trees."),
        ],
    },
    {
        "scene": "A hut of turf and bone sits at the edge of the wood. Smoke curls from the chimney, and a hermit watches from the doorway.",
        "prompt": "The hermit watches you. What do you do?",
        "options": [
            ("talk", "Speak with the hermit", "story", "He waves you toward the fire."),
            ("buy", "Ask what he sells", "shop", "Hermit|Antidote:12;Potion of Might:20;Lucky Coin:15"),
            ("ask", "Ask about the road", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The tunnel has collapsed ahead, leaving a gap of rubble and dark. Cold air seeps through the stones.",
        "prompt": "The tunnel is blocked. What do you do?",
        "options": [
            ("dig", "Dig through the rubble", "check", "Stamina|11"),
            ("squeeze", "Squeeze through the gap", "check", "Skill|10"),
            ("turn", "Turn back", "story", "You retrace your steps."),
        ],
    },
    {
        "scene": "A single sarcophagus stands in the centre of the chamber, its lid carved with a crowned figure. The air is dry and still.",
        "prompt": "The sarcophagus waits. What do you do?",
        "options": [
            ("open", "Open the sarcophagus", "chance", "reward|ReachTarget|17|3|Luck"),
            ("read", "Read the carvings", "check", "Luck|10"),
            ("leave", "Leave it undisturbed", "story", "You bow your head and go."),
        ],
    },
    {
        "scene": "A gallows stands at the crossroads, its rope creaking in the wind. A crow watches from the crossbeam.",
        "prompt": "The gallows creaks overhead. What do you do?",
        "options": [
            ("search", "Search beneath the gallows", "chance", "trap|ReachTarget|13|3|Luck"),
            ("road", "Take the north road", "story", "You leave the crow to its perch."),
            ("wait", "Wait and watch", "check", "Luck|9"),
        ],
    },
    {
        "scene": "A flat-bottomed boat waits at the riverbank. The ferryman holds out a hand, palm up, and says nothing.",
        "prompt": "The ferryman waits. What do you do?",
        "options": [
            ("pay", "Pay for passage", "shop", "Ferry|Passage:10;Cloak:15;Lantern:20"),
            ("row", "Row yourself across", "check", "Stamina|10"),
            ("walk", "Walk along the bank", "story", "You follow the water downstream."),
        ],
    },
    {
        "scene": "The grove is too still. Pale flowers open in the shade, and the air tastes of honey and metal.",
        "prompt": "The grove is unnaturally still. What do you do?",
        "options": [
            ("enter", "Enter the grove", "chance", "trap|ReachTarget|14|3|Luck"),
            ("gather", "Gather the pale flowers", "check", "Luck|10"),
            ("around", "Go around the grove", "story", "You keep to the open ground."),
        ],
    },
    {
        "scene": "An iron cage hangs from a tree, a thin figure slumped inside. A lock the size of a fist holds the door.",
        "prompt": "The prisoner stirs. What do you do?",
        "options": [
            ("free", "Free the prisoner", "check", "Skill|11"),
            ("question", "Question the prisoner", "story", "They whisper a warning."),
            ("leave", "Leave the cage", "story", "You walk on, uneasy."),
        ],
    },
    {
        "scene": "A rope bridge sways over a deep ravine. Half the planks are missing, and the far end is lost in mist.",
        "prompt": "The bridge looks unsafe. What do you do?",
        "options": [
            ("cross", "Cross the bridge", "check", "Skill|11"),
            ("climb", "Climb down into the ravine", "check", "Stamina|10"),
            ("follow", "Follow the ravine edge", "story", "You search for a safer crossing."),
        ],
    },
    {
        "scene": "A black idol squats on a plinth, its eyes set with dull red stones. The ground around it is bare and cracked.",
        "prompt": "The idol watches. What do you do?",
        "options": [
            ("take", "Pry out the red stones", "chance", "trap|ReachTarget|15|3|Luck"),
            ("study", "Study the idol", "check", "Luck|10"),
            ("leave", "Leave it be", "story", "You back away from the plinth."),
        ],
    },
    {
        "scene": "A ruined watchtower stands on the hill, its upper floor open to the sky. A rope ladder hangs from the broken doorway, swinging in the wind.",
        "prompt": "The tower waits. What do you do?",
        "options": [
            ("climb", "Climb the tower", "check", "Stamina|10"),
            ("base", "Search the base", "chance", "reward|ReachTarget|15|3|Luck"),
            ("leave", "Leave the tower", "story", "You turn back to the road."),
        ],
    },
    {
        "scene": "An underground lake fills the cavern, black and still. A stone causeway crosses it, half-submerged, and something ripples far out in the dark.",
        "prompt": "The lake is silent. How do you cross?",
        "options": [
            ("causeway", "Cross the causeway", "check", "Skill|11"),
            ("swim", "Swim across", "check", "Stamina|11"),
            ("wait", "Wait and watch the water", "story", "You crouch at the edge and listen."),
        ],
    },
    {
        "scene": "A trapper's cabin stands among the pines, its door ajar. Pelts hang from the eaves, and a thin line of smoke rises from the chimney.",
        "prompt": "The cabin looks lived in. What do you do?",
        "options": [
            ("knock", "Knock and enter", "story", "A gruff voice tells you to come in."),
            ("shop", "Trade for supplies", "shop", "Trapper|Rope:8;Antidote:12;Torch:6"),
            ("search", "Search the outbuilding", "chance", "reward|ReachTarget|14|3|Luck"),
        ],
    },
    {
        "scene": "Eyes glint at the edge of the firelight. One wolf steps forward, lean and grey, and the others fan out behind it.",
        "prompt": "The wolves have you surrounded. What do you do?",
        "options": [
            ("fight", "Fight the pack", "battle", "Wolf|beast|Wolf"),
            ("fire", "Wave a torch at them", "check", "Luck|10"),
            ("back", "Back away slowly", "check", "Skill|10"),
        ],
    },
    {
        "scene": "A colossal statue lies broken across the road, its stone face turned to the sky. Grass has grown through the cracks, and a dark opening shows beneath its shoulder.",
        "prompt": "The fallen statue blocks the way. What do you do?",
        "options": [
            ("climb", "Climb over the statue", "check", "Stamina|10"),
            ("opening", "Explore the opening beneath", "chance", "reward|ReachTarget|16|3|Luck"),
            ("around", "Walk around the rubble", "story", "You pick your way through the grass."),
        ],
    },
    {
        "scene": "A vault door of banded iron fills the end of the corridor. Three keyholes are set into its face, and the air around it is cold.",
        "prompt": "The vault is sealed. What do you do?",
        "options": [
            ("pick", "Work the locks", "check", "Skill|12"),
            ("force", "Force the door", "check", "Stamina|12"),
            ("study", "Study the door", "check", "Luck|10"),
        ],
    },
    {
        "scene": "Firelight and rough laughter spill from a goblin camp ahead. A crude fence of stakes crosses the road, and a sentry dozes beside it.",
        "prompt": "The goblin camp blocks the road. What do you do?",
        "options": [
            ("sneak", "Sneak past the sentry", "check", "Skill|11"),
            ("fight", "Attack the camp", "battle", "Goblin|humanoid|Goblin"),
            ("wait", "Wait for the sentry to move", "story", "You settle into the shadows."),
        ],
    },
    {
        "scene": "A tower of black stone rises from the moor. Its door is carved with a hundred watching eyes, and a cold light burns in the highest window.",
        "prompt": "The tower door waits. What do you do?",
        "options": [
            ("knock", "Knock at the door", "story", "The door opens without a sound."),
            ("read", "Read the carvings", "check", "Luck|11"),
            ("circle", "Circle the tower", "chance", "trap|ReachTarget|14|3|Luck"),
        ],
    },
    {
        "scene": "A campfire burns low in a ring of stones. A pack lies open beside it, and the tracks around the fire are fresh.",
        "prompt": "The camp is empty, but not for long. What do you do?",
        "options": [
            ("search", "Search the pack", "chance", "reward|ReachTarget|15|3|Luck"),
            ("tracks", "Follow the tracks", "check", "Luck|10"),
            ("wait", "Wait by the fire", "story", "You sit and listen to the night."),
        ],
    },
    {
        "scene": "A bridge of iron chains spans a chasm, its planks rotten and its rails gone. Wind pulls at the chains, and the drop below is lost in mist.",
        "prompt": "The chain bridge sways. What do you do?",
        "options": [
            ("cross", "Cross the chain bridge", "check", "Skill|12"),
            ("climb", "Climb down the chasm wall", "check", "Stamina|11"),
            ("follow", "Follow the chasm rim", "story", "You search for another way across."),
        ],
    },
]

# ---------------------------------------------------------------------------
# AFTER scenes: Continue plus two concrete alternatives.
# ---------------------------------------------------------------------------

AFTER = [
    {
        "scene": "The hollow of the fallen oak is quiet.",
        "result": "You search the rubble and find a silver key.",
        "alternatives": [
            ("corner", "Search the far corner", "check", "Luck|9"),
            ("listen", "Listen at the tree line", "story", "You hold your breath and listen."),
        ],
    },
    {
        "scene": "The door of black oak stands open.",
        "result": "The lock gives with a soft click.",
        "alternatives": [
            ("traps", "Check the doorway for traps", "check", "Skill|10"),
            ("mark", "Mark the door behind you", "story", "You scratch a mark into the wood."),
        ],
    },
    {
        "scene": "The rope bridge sways behind you.",
        "result": "You reach the far side with wet hands and a racing heart.",
        "alternatives": [
            ("rest", "Rest against the rocks", "story", "You sit and catch your breath."),
            ("ridge", "Scan the ridge ahead", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The merchant's cart sits in the mud.",
        "result": "The merchant thanks you and presses a coin into your hand.",
        "alternatives": [
            ("road", "Ask about the road ahead", "check", "Luck|9"),
            ("cart", "Browse the cart", "shop", "Cart|Rope:8;Torch:6;Medicine:10"),
        ],
    },
    {
        "scene": "The traveller leans against the milestone.",
        "result": "You bind his wound and he steadies.",
        "alternatives": [
            ("story", "Ask what happened", "story", "He tells you of riders on the road."),
            ("road", "Search the road for tracks", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The bandits have melted back into the trees.",
        "result": "They take your coins and leave you on the road.",
        "alternatives": [
            ("trail", "Follow their trail", "check", "Skill|10"),
            ("hurry", "Hurry on before they return", "story", "You walk quickly into the dark."),
        ],
    },
    {
        "scene": "The cave mouth breathes cold air.",
        "result": "You find a dry ledge and wait out the worst of the storm.",
        "alternatives": [
            ("deep", "Search deeper in the cave", "chance", "reward|ReachTarget|15|3|Luck"),
            ("sleep", "Sleep until dawn", "story", "You close your eyes to the rain."),
        ],
    },
    {
        "scene": "The hermit's fire burns low.",
        "result": "The hermit shares his fire and a bowl of stew.",
        "alternatives": [
            ("marsh", "Ask about the marsh", "check", "Luck|9"),
            ("buy", "Buy supplies from him", "shop", "Hermit|Antidote:12;Potion of Might:20;Lucky Coin:15"),
        ],
    },
    {
        "scene": "The bear sleeps in the hollow.",
        "result": "You sneak past and reach the far trail.",
        "alternatives": [
            ("back", "Look back at the hollow", "story", "The bear has not moved."),
            ("tracks", "Search for tracks", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The web hangs in tatters.",
        "result": "The spider falls, its legs curling.",
        "alternatives": [
            ("web", "Cut the rest of the web", "check", "Skill|10"),
            ("tunnel", "Search the tunnel beyond", "chance", "reward|ReachTarget|14|3|Luck"),
        ],
    },
    {
        "scene": "The old well stands in the yard.",
        "result": "You climb out with wet hands and no coins.",
        "alternatives": [
            ("dry", "Dry off by the wall", "story", "You wring out your cloak."),
            ("yard", "Search the yard", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The patrol waits on the road.",
        "result": "The captain lets you pass after a long, cold silence.",
        "alternatives": [
            ("directions", "Ask for directions", "check", "Luck|9"),
            ("offroad", "Leave the road", "story", "You strike out across the fields."),
        ],
    },
    {
        "scene": "The tunnel has collapsed behind you.",
        "result": "You dig through the rubble and crawl into open air.",
        "alternatives": [
            ("rest", "Rest in the open", "story", "You lie back and breathe."),
            ("map", "Check your map", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The ferryman poles the boat across.",
        "result": "The boat touches the far bank without a word.",
        "alternatives": [
            ("ask", "Ask about the far bank", "check", "Luck|9"),
            ("walk", "Walk on", "story", "You leave the ferryman behind."),
        ],
    },
    {
        "scene": "The black idol cracks on its plinth.",
        "result": "You pry the red stones free and the idol splits.",
        "alternatives": [
            ("run", "Run for the tunnel", "story", "You sprint into the dark."),
            ("plinth", "Search the plinth", "chance", "reward|ReachTarget|14|3|Luck"),
        ],
    },
    {
        "scene": "The iron cage hangs from the tree.",
        "result": "The prisoner stumbles free and thanks you.",
        "alternatives": [
            ("ask", "Ask who caged them", "story", "They name a lord you do not know."),
            ("cage", "Search the cage", "check", "Luck|9"),
        ],
    },
    {
        "scene": "The abandoned camp is silent.",
        "result": "You find a cache of dried meat and a coil of rope.",
        "alternatives": [
            ("eat", "Eat and rest", "story", "You share the food with the fire."),
            ("deep", "Search deeper in the camp", "chance", "reward|ReachTarget|15|3|Luck"),
        ],
    },
    {
        "scene": "The ghost fades from the chapel.",
        "result": "A cold patch remains on the flagstones.",
        "alternatives": [
            ("search", "Search the altar", "check", "Luck|10"),
            ("leave", "Leave the chapel quickly", "story", "You step back into the rain."),
        ],
    },
    {
        "scene": "The guard blocks the gate.",
        "result": "You talk him down and he steps aside.",
        "alternatives": [
            ("name", "Ask his name", "story", "He tells you, and warns you to hurry."),
            ("through", "Slip through the gate", "check", "Skill|9"),
        ],
    },
    {
        "scene": "The wolf limps into the trees.",
        "result": "The pack is gone, and the road is quiet.",
        "alternatives": [
            ("wounds", "Tend your wounds", "check", "Skill|9"),
            ("blood", "Follow the blood trail", "check", "Luck|9"),
        ],
    },
]

# ---------------------------------------------------------------------------
# CONSEQUENCE scenes.
# ---------------------------------------------------------------------------

BATTLES = [
    ("A stone bridge arches over a black rush of water.", "Fight the bridge troll", "You draw your blade and step onto the bridge.", "Bridge Troll", "humanoid", "Ogre", "The bridge troll heaves itself up from the shadows, drawn by your challenge."),
    ("Eyes glint at the edge of the firelight.", "Fight the pack", "You put your back to the fire and raise your blade.", "Grey Wolf", "beast", "Wolf", "A lean grey wolf steps into the firelight, lips peeled back."),
    ("Three figures step from the trees.", "Draw your blade", "You draw steel and set your feet.", "Road Bandit", "humanoid", "Bandit", "The bandit leader draws a curved blade and blocks the road."),
    ("The tunnel ahead is choked with pale web.", "Cut through the spider", "You slash at the web and step through.", "Giant Spider", "beast", "Giant Spider", "The giant spider drops from the web, legs spread wide."),
    ("Stone steps descend into a crypt.", "Open the sarcophagus", "The lid grinds aside and the bones inside stir.", "Restless Skeleton", "undead", "Skelliton", "The skeleton lifts its rusted sword as you cross the threshold."),
    ("Firelight spills from a goblin camp ahead.", "Attack the camp", "You charge the sentry before he can shout.", "Goblin Sentry", "humanoid", "Goblin", "The goblin sentry jerks awake and snatches up his spear."),
    ("Fog lies over the marsh in slow coils.", "Wade toward the lights", "The lights resolve into a hunched figure in the reeds.", "Bog Hag", "humanoid", "Bog Hag", "The bog hag rises from the reeds, trailing black water."),
    ("A patrol of armoured riders comes up the road.", "Stand your ground", "You plant your feet and draw your weapon.", "Orc Warrior", "humanoid", "Orc Warrior", "The orc warrior slams his shield and charges."),
    ("A ruined chapel leans against the hillside.", "Approach the altar", "The candle gutters and the air turns cold.", "Chapel Wraith", "undead", "Wraith", "The wraith drifts through the chapel wall, reaching for you."),
    ("A great bear sleeps in the hollow ahead.", "Wake it and fight", "You shout and strike the stone beside its head.", "Great Bear", "beast", "Bear", "The bear wakes, rears, and roars across the hollow."),
    ("A black door stands at the end of the hall.", "Enter the hall", "You push the door open and step through.", "Dark Knight", "humanoid", "Dark Knight", "The dark knight draws a blade that drinks the torchlight."),
    ("A throne of bone waits at the top of the stair.", "Climb to the throne", "You climb the stair with your weapon ready.", "Lich King", "undead", "Lich King", "The lich king rises from the throne, and the dead rise with him."),
    ("The corridor opens into a maze of stone.", "Enter the maze", "You take the first turning and lose the light behind you.", "Minotaur", "beast", "Minotaur", "The minotaur lowers its horns and charges down the corridor."),
    ("A hoard of gold fills the cavern.", "Take the gold", "Your hand closes on a coin and the hoard shifts.", "Bone Dragon", "undead", "Bone Dragon", "The bone dragon unfolds from the hoard, and the gold slides away."),
    ("A flat-bottomed boat waits at the riverbank.", "Row yourself across", "You push off and pull for the far bank.", "River Pirate", "humanoid", "Pirate", "The pirate captain kicks the crate aside and draws his cutlass."),
]

CHANCES = [
    ("A chest sits in the hollow of a fallen oak.", "Open the chest", "The lid creaks open.", {"gameType": "ReachTarget", "target": 18, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("A single candle burns at the far end of the crypt.", "Approach the candle", "The flame bends as you near it.", {"gameType": "ReachTarget", "target": 14, "maxRolls": 3, "stat": "Luck", "kind": "trap"}),
    ("An old well stands in the yard.", "Fish for the coins", "Your hook scrapes the bottom.", {"gameType": "ReachTarget", "target": 15, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("Storm clouds gather over a narrow cave mouth.", "Push through the storm", "You lean into the wind and rain.", {"gameType": "ReachTarget", "target": 14, "maxRolls": 3, "stat": "Stamina", "kind": "trap"}),
    ("Fog lies over the marsh in slow coils.", "Wade toward the lights", "The lights drift ahead of you.", {"gameType": "ReachTarget", "target": 13, "maxRolls": 3, "stat": "Stamina", "kind": "trap"}),
    ("A black idol squats on a plinth.", "Pry out the red stones", "The first stone comes loose.", {"gameType": "ReachTarget", "target": 15, "maxRolls": 3, "stat": "Luck", "kind": "trap"}),
    ("A single sarcophagus stands in the centre of the chamber.", "Open the sarcophagus", "The lid shifts under your hands.", {"gameType": "ReachTarget", "target": 17, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("A gallows stands at the crossroads.", "Search beneath the gallows", "Your fingers find something buried in the dirt.", {"gameType": "ReachTarget", "target": 13, "maxRolls": 3, "stat": "Luck", "kind": "trap"}),
    ("A stone shrine stands at the crossroads.", "Leave an offering", "You set a coin at the shrine's feet.", {"gameType": "ReachTarget", "target": 16, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("A camp stands empty beside the trail.", "Search the camp", "You lift the torn tent flap.", {"gameType": "ReachTarget", "target": 15, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("The grove is too still.", "Enter the grove", "The pale flowers turn toward you.", {"gameType": "ReachTarget", "target": 14, "maxRolls": 3, "stat": "Luck", "kind": "trap"}),
    ("A tower of black stone rises from the moor.", "Circle the tower", "You follow the wall into the shadow.", {"gameType": "ReachTarget", "target": 14, "maxRolls": 3, "stat": "Luck", "kind": "trap"}),
    ("A cave mouth opens in the hillside.", "Search the entrance", "You sift through the loose stone.", {"gameType": "ReachTarget", "target": 14, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("A ruined watchtower stands on the hill.", "Search the base", "You pull aside a fallen beam.", {"gameType": "ReachTarget", "target": 15, "maxRolls": 3, "stat": "Luck", "kind": "reward"}),
    ("A goblin sentry dozes beside a crude fence.", "Challenge the sentry to dice", "The goblin grins and rattles a cup.", {"gameType": "OutRollChallenger", "target": 3, "maxRolls": 5, "stat": "Luck", "kind": "contest", "opponentName": "Goblin Sentry", "opponentBonus": 1}),
]

SUMMARIES = [
    ("A camp stands empty beside the trail.", "Search the camp", "You search the camp and find a rusted knife and a few coins.", {"summary": "You search the abandoned camp and find a rusted knife and a few coins.", "grantedItems": ["Rusted Knife"], "gold": 4}),
    ("A traveller sits against a milestone.", "Tend his wound", "You bind the traveller's wound.", {"summary": "You bind the traveller's wound and he steadies."}),
    ("A rope bridge sways over a deep ravine.", "Cross the bridge", "You reach the far side.", {"summary": "You cross the rope bridge and reach the far side."}),
    ("A door of black oak bars the passage.", "Pick the lock", "The lock gives.", {"summary": "You pick the lock and the door swings open."}),
    ("Firelight spills from a goblin camp ahead.", "Sneak past the sentry", "You slip past the sentry.", {"summary": "You slip past the sleeping sentry without a sound."}),
    ("A patrol of armoured riders comes up the road.", "Answer their questions", "The guard steps aside.", {"summary": "You talk the guard down and he steps aside."}),
    ("A rope bridge sways over a deep ravine.", "Climb down into the ravine", "You climb out of the ravine.", {"summary": "You climb out of the ravine and find the trail again."}),
    ("A camp stands empty beside the trail.", "Read the tracks", "You read the tracks.", {"summary": "You read the tracks and learn a patrol passed this way."}),
    ("A stone shrine stands at the crossroads.", "Pray at the shrine", "A calm settles over you.", {"summary": "You pray at the shrine and a calm settles over you.", "grantedAbilities": ["Second Wind"]}),
    ("A merchant's cart has lost a wheel in the mud.", "Help lift the cart", "The cart rolls free.", {"summary": "You help lift the merchant's cart free of the mud.", "gold": 8}),
    ("A camp stands empty beside the trail.", "Search the pack", "You find dried meat and rope.", {"summary": "You find a cache of dried meat and a coil of rope.", "grantedItems": ["Rope"]}),
    ("An iron cage hangs from a tree.", "Free the prisoner", "The prisoner stumbles free.", {"summary": "You free the prisoner, who stumbles into the light."}),
    ("The tunnel has collapsed ahead.", "Dig through the rubble", "You crawl into open air.", {"summary": "You dig through the collapse and crawl into open air."}),
    ("An underground lake fills the cavern.", "Cross the causeway", "You reach the far shore.", {"summary": "You cross the stone causeway and reach the far shore."}),
    ("A great bear sleeps in the hollow ahead.", "Sneak past", "You reach the far trail.", {"summary": "You sneak past the sleeping bear and reach the far trail."}),
    ("A ruined chapel leans against the hillside.", "Search the altar", "You find a silver chalice.", {"summary": "You search the altar and find a silver chalice.", "grantedItems": ["Silver Chalice"], "gold": 12}),
    ("A patrol of armoured riders comes up the road.", "Answer their questions", "The captain waves you on.", {"summary": "You answer the patrol's questions and the captain waves you on."}),
    ("A ruined watchtower stands on the hill.", "Climb the tower", "You reach the broken top.", {"summary": "You climb the ruined tower and reach its broken top."}),
    ("A vault door of banded iron fills the corridor.", "Study the door", "The carvings warn of a sealed door.", {"summary": "You read the carvings and learn the vault was sealed from within."}),
    ("A campfire burns low in a ring of stones.", "Wait by the fire", "No one comes.", {"summary": "You wait by the dying fire, but no one comes."}),
    ("Fog lies over the marsh in slow coils.", "Follow the dark line", "The tracks lead to a hidden path.", {"summary": "You follow the tracks to a hidden path through the reeds."}),
    ("The wolf limps into the trees.", "Tend your wounds", "Your wounds stop bleeding.", {"summary": "You tend your wounds and the bleeding stops."}),
    ("A black idol squats on a plinth.", "Search the plinth", "You find a black pearl.", {"summary": "You search the plinth and find a black pearl.", "grantedItems": ["Black Pearl"], "gold": 10}),
    ("A hut of turf and bone sits at the edge of the wood.", "Ask about the road", "He tells you of the marsh.", {"summary": "The hermit tells you which paths in the marsh are safe."}),
    ("The guard blocks the gate.", "Slip through the gate", "You reach the other side.", {"summary": "You slip through the gate and reach the other side."}),
]

ENDINGS = [
    ("The dark king falls.", "Face the dark king", "The dark king falls.", "victory", "You strike down the dark king and the keep falls silent."),
    ("A hoard of gold fills the cavern.", "Slay the dragon", "The dragon crashes to the floor.", "victory", "You slay the dragon and claim the hoard."),
    ("A throne of bone waits at the top of the stair.", "Climb to the throne", "The lich's hand closes on your throat.", "death", "The lich king takes your life on the bone throne."),
    ("The river runs fast and brown between steep banks.", "Swim across", "The current takes you.", "death", "The river takes you before you reach the far bank."),
    ("A sealed gate stands at the end of the road.", "Abandon the quest", "You leave the gate behind.", "abandoned", "You abandon the quest and turn back from the gate."),
    ("Fog lies over the marsh in slow coils.", "Burn the web", "The hag shrieks and burns.", "victory", "You burn the bog hag and the marsh falls quiet."),
    ("The corridor opens into a maze of stone.", "Enter the maze", "The minotaur falls at the last turning.", "victory", "You kill the minotaur and find the way out of the maze."),
    ("The tunnel ahead is choked with pale web.", "Cut through the spider", "The spider's bite finds your neck.", "death", "The giant spider's venom takes you in the dark."),
    ("A tower of black stone rises from the moor.", "Leave the tower", "You walk away from the tower.", "abandoned", "You abandon the tower and take the road south."),
    ("A ruined chapel leans against the hillside.", "Approach the altar", "The wraith dissolves in the candlelight.", "victory", "You banish the chapel wraith and the cold lifts."),
]

# ---------------------------------------------------------------------------
# Story Arc Writer scenes: original 70-100 word prose.
# ---------------------------------------------------------------------------

STORY_SCENES = [
    {
        "prose": "The mist thins as you leave the hollow behind. Ahead, the trees open onto a ridge of wet stone, and beyond it the valley lies under a low grey sky. A thin trail winds down through the heather. Somewhere below, a bell rings once and falls silent. You feel the weight of the road in your legs, but the way down is clear. The wind carries the smell of woodsmoke and rain.",
        "last_result": "You climbed out of the misted hollow.",
        "summary": ["You entered the wood at dusk.", "You followed the old trail into the hills."],
    },
    {
        "prose": "The bridge groans under your boots. Halfway across, the water below turns white and fast, and a loose plank slips into the dark. You catch the rope and hold. On the far bank, a figure waits beneath a dead tree, wrapped in a grey cloak. It does not move as you approach. The wind pulls at its hood, and you see the pale glint of bone.",
        "last_result": "You started across the rope bridge.",
        "summary": ["You crossed the old bridge before dark.", "You have been walking for two days."],
    },
    {
        "prose": "The door opens onto a stair that spirals down into warmth and lamplight. Voices drift up from below, low and careful. You descend. The room at the bottom is round, its walls lined with shelves of jars and books. A fire burns in an iron grate. No one sits in the chair beside it, though a cup still steams on the table.",
        "last_result": "You opened the black oak door.",
        "summary": ["You found the door beneath the ruined chapel."],
    },
    {
        "prose": "Rain finds you before the trees do. You run for the cover of a fallen oak and press close to the bark while the storm walks over the hill. Lightning turns the wood white, then black. When the rain softens, you see that the path ahead has washed out. A narrow deer track cuts left through the ferns, and the smell of wet earth rises from it.",
        "last_result": "You left the road as the storm closed in.",
        "summary": ["The rain has been steady since morning."],
    },
    {
        "prose": "The market closes behind you as you take the north road. Lantern light fades, and the hedgerows grow tall and dark. A dog barks once in the distance. Then the road bends, and you see the gallows standing at the crossroads, its rope turning slowly in the wind. The crow on the crossbeam watches you come. You slow your steps, but there is no other way forward.",
        "last_result": "You left the market behind.",
        "summary": ["You traded for supplies at the roadside market."],
    },
    {
        "prose": "The cave swallows the last of the daylight. Your torch throws a small circle of yellow on the wet stone, and beyond it the dark waits. Water drips somewhere ahead, slow and steady. The air tastes of iron. You follow the passage as it narrows, then opens into a chamber where old bones have been stacked against the wall in careful rows.",
        "last_result": "You entered the cave mouth.",
        "summary": ["You sheltered from the storm in the hillside cave."],
    },
    {
        "prose": "You climb until the pines give way to bare rock. The pass opens before you, grey and cold, and the wind comes through it with a sound like a distant flute. Broken shields lie among the stones. You step over them and keep moving. On the far side, the clouds part for a moment, and you see the tower you have been seeking, black against the sky.",
        "last_result": "You pushed through the narrow pass.",
        "summary": ["You followed the road into the mountains."],
    },
    {
        "prose": "The hermit's fire is small but warm. He does not ask your name. He ladles stew into a cracked bowl and sets it before you, then sits across the flames with his hands folded. Outside, the wind moves through the reeds. 'The marsh keeps what it takes,' he says at last, and the fire pops, and he says nothing more. You eat in silence and listen to the night.",
        "last_result": "You accepted the hermit's invitation.",
        "summary": ["You found the hermit's hut at the edge of the wood."],
    },
    {
        "prose": "The crypt air is dry and cold. Your candle finds carvings on the wall: a crowned figure, a broken sword, a line of kneeling shapes. At the far end, a stone door stands ajar. Beyond it, something breathes. You lift the candle higher. The breath stops. The dark beyond the door seems to lean toward you, waiting. The flame bends, though there is no wind.",
        "last_result": "You descended into the crypt.",
        "summary": ["You followed the steps beneath the ruined chapel."],
    },
    {
        "prose": "You leave the shrine behind and take the road east. The hills roll away under a pale sun, and the grass moves in long waves. By afternoon, you see smoke on the horizon, thin and grey. It could be a village, or a fire that has spread. You keep your hand near your blade and walk toward it. The road is quiet, but the quiet has weight.",
        "last_result": "You left an offering at the crossroads shrine.",
        "summary": ["You passed the shrine at first light."],
    },
    {
        "prose": "The market thins behind you until only the road remains. Hedges rise on either side, and the evening light turns the dust gold. A cart has stopped ahead, its wheel sunk to the axle in the mud. The driver sits on the tailboard with his head in his hands. He looks up as you approach, and you see the fear behind his tiredness.",
        "last_result": "You walked on from the market.",
        "summary": ["You bought rope and a torch at the market."],
    },
    {
        "prose": "The stair descends farther than it should. Your torch burns low, and the walls change from dressed stone to rough rock. At the bottom, a door stands open on a room full of old maps. Someone has marked a route across them in red ink, and the ink is still wet. A chair is pushed back from the table, as if its occupant left in a hurry.",
        "last_result": "You took the stair beneath the tower.",
        "summary": ["You entered the black tower at dusk."],
    },
    {
        "prose": "You come out of the trees onto a ridge of bare stone. Below, the valley lies under a bank of cloud, and the tops of towers push through it like drowned masts. A bell rings somewhere in the white. The path down is steep but clear. You start walking, and the cloud rises to meet you. By the time you reach the first tower, the world has gone quiet.",
        "last_result": "You climbed the windy ridge.",
        "summary": ["You left the forest behind and followed the ridge."],
    },
    {
        "prose": "The campfire has burned down to red coals. You add the last of your wood and watch the sparks climb. Beyond the ring of stones, the dark is complete. Something moves at the edge of it, slow and careful, and then stops. You do not reach for your blade. You wait, and the night waits with you. The coals settle, and the sound comes again, closer.",
        "last_result": "You made camp in the old ring of stones.",
        "summary": ["You stopped for the night beside the trail."],
    },
    {
        "prose": "The hermit's hut smells of smoke and dried herbs. Bundles hang from the rafters, and a black cat watches from the hearth. The hermit sets a bowl before you without a word. Outside, the wind turns, and the reeds hiss against the walls. You eat, and the warmth settles into your hands. When you look up, the hermit is watching you, and his eyes are very old.",
        "last_result": "You knocked at the hermit's door.",
        "summary": ["You found the turf hut beyond the marsh."],
    },
    {
        "prose": "The bridge is older than the road. Its stones are worn smooth, and the carvings on the parapet have lost their faces. Halfway across, you stop. The water below is black and slow, and something long turns over in it, once, and is gone. You keep walking, and you do not look down again. On the far bank, the road climbs into the hills.",
        "last_result": "You stepped onto the old stone bridge.",
        "summary": ["You followed the river road north."],
    },
    {
        "prose": "The vault door stands open. Beyond it, the room is full of dust and broken furniture, and a single window lets in a blade of light. On the table, a map is pinned flat under a stone. Someone has drawn a circle around the tower you left this morning. The circle is fresh. You take the map, and the dust settles behind you.",
        "last_result": "You worked the locks on the vault door.",
        "summary": ["You entered the sealed vault beneath the keep."],
    },
    {
        "prose": "You follow the tunnel until the air turns warm. The walls glisten, and a red glow comes from somewhere ahead. The passage opens onto a ledge above a river of fire. A narrow bridge of stone crosses it, and on the far side, a door stands closed. The heat presses against your face. You wipe your eyes and step onto the bridge.",
        "last_result": "You followed the tunnel deeper.",
        "summary": ["You took the lower passage beneath the mountain."],
    },
    {
        "prose": "The wolf does not follow you into the trees. You walk until the howling fades, and then you stop and listen. The wood is quiet. Your hands are shaking, and you make yourself breathe. In the east, the sky is beginning to pale. You find a fallen log and sit until the light is strong enough to see the trail.",
        "last_result": "The wolf limped away into the trees.",
        "summary": ["You fought the wolf pack on the mountain road."],
    },
    {
        "prose": "The tower room is round and cold. A dead fire sits in the grate, and a chair has been drawn up to the window. From here, you can see the whole valley: the road, the river, the dark line of the wood. A spyglass lies on the sill, its brass tarnished. Someone has been watching the road for a long time. You lift the glass and look.",
        "last_result": "You climbed the ruined watchtower.",
        "summary": ["You reached the top of the old watchtower."],
    },
]

# ---------------------------------------------------------------------------
# Prologue Writer prompts: original 70-90 word openings.
# ---------------------------------------------------------------------------

PROLOGUES = [
    "You are {hero} the {archetype}, sworn to the old crown and the colder road. The village of Ashford lies behind you, its lamps fading in the rain. Ahead, the Blackwood rises against a bruised sky, and somewhere within it the bell of Saint Orra has begun to ring again after a hundred years. You tighten your cloak, check your blade, and step beneath the trees.",
    "You are {hero} the {archetype}, and the city has finally run out of doors for you. The guard has your name, the guild has your debts, and the north road is the only one left open. Beyond the last farm, the hills rise into fog. They say a tower stands there, empty for a generation, its vaults still full. You adjust your gear and walk on.",
    "You are {hero} the {archetype}, far from the snows of your birth. The southern road is soft underfoot, and the people here speak too quickly. But the message came with a lock of your sister's hair, and the man who sent it waits in the ruined keep beyond the marsh. You have your weapon, your anger, and three days of hard walking left.",
    "You are {hero} the {archetype}, and the letter arrived without a messenger. It bears the seal of a college that burned forty years ago. The ink is still wet. Beyond the window, the moon hangs over the road that leads to the old observatory, and the stars above it are not where you left them. You take your staff and go.",
    "You are {hero} the {archetype}, and the road north has brought you to the edge of the map. Behind you, the last village is a smear of smoke. Ahead, the moor rises into fog, and somewhere in it a bell is ringing. You have no horse, no guide, and no reason to turn back. You start walking.",
    "You are {hero} the {archetype}, and you have been summoned by a letter you cannot explain. The seal is your own, though you never wrote it. The meeting place is a ruined mill beyond the river. You arrive at dusk, and the mill door is already open. Inside, a candle burns on the floor.",
    "You are {hero} the {archetype}, and the storm has driven you off the road. The only shelter is a cave in the hillside, and the only light is the lightning. You step inside, and the air smells of old smoke. Something has been living here. You set your hand on your weapon and wait for your eyes to adjust.",
    "You are {hero} the {archetype}, and the tournament is three days away. The road to the king's city runs through the Blackwood, and the Blackwood has a reputation. You have heard the stories. You have also heard the prize. You check your gear, take a breath, and step under the trees.",
]

# ---------------------------------------------------------------------------
# Battle Narrator lines: one short sentence, 8-16 words.
# ---------------------------------------------------------------------------

BATTLE_LINES = [
    ("player", "You break the guard and drive your blade home."),
    ("player", "Your sword opens a red line across the wolf's shoulder."),
    ("player", "You duck under the orc's swing and answer with a cut."),
    ("player", "The goblin's blade skitters off your guard, and you drive it back."),
    ("player", "You catch the club on your shield and shove back."),
    ("player", "Your blow lands true, and the enemy reels away."),
    ("player", "The spider's legs fold, and it drops into the web."),
    ("player", "You take a hit on the shoulder and keep your feet."),
    ("player", "Your blade turns on bone, and the skeleton rattles back."),
    ("player", "You break the clinch and hammer the pommel into its face."),
    ("player", "The bandit stumbles, blood on his teeth, and swings wild."),
    ("player", "You sidestep the charge and open the beast's flank."),
    ("player", "The wraith recoils from the edge of your steel."),
    ("player", "You drive your boot into the goblin's knee and strike."),
    ("player", "Your luck holds, and the arrow passes your ear."),
    ("enemy", "The troll's fist cracks the bridge stone beside your head."),
    ("enemy", "The club catches your shoulder and spins you into the wall."),
    ("enemy", "The wolf's teeth find your forearm and tear."),
    ("enemy", "The orc's shield slams into your chest and steals your breath."),
    ("enemy", "The spider's leg hooks your ankle and pulls you down."),
    ("enemy", "The wraith's touch goes through you like cold water."),
    ("enemy", "The golem's fist drives you back against the wall."),
    ("enemy", "The bear roars, and the sound fills the hollow."),
    ("enemy", "The lich lifts a hand, and the air turns to frost."),
    ("enemy", "The dragon's tail sweeps your legs from under you."),
    ("enemy", "The cultist's knife finds the gap beneath your arm."),
    ("enemy", "The bandit's boot takes your knee, and the road tilts."),
    ("enemy", "The skeleton's sword bites deep into your side."),
    ("enemy", "The minotaur's horn grazes your ribs and hurls you aside."),
    ("enemy", "The pirate's cutlass opens a line across your cheek."),
    ("unresolved", "Steel rings on steel, and neither of you gives ground."),
    ("unresolved", "You circle, breathing hard, and the beast circles with you."),
    ("unresolved", "The goblin feints left, and you refuse the bait."),
    ("unresolved", "Your blades lock, and you stare across the crossed steel."),
    ("unresolved", "The wolf snaps and misses, and you hold your ground."),
    ("unresolved", "The troll swings, and you slip under the blow."),
    ("unresolved", "You give ground, and the enemy follows you step for step."),
    ("unresolved", "Dust rises between you, and the fight hangs in balance."),
    ("unresolved", "The orc tests your guard, and you turn the blade aside."),
    ("unresolved", "You both break apart, bleeding and wary."),
]

BATTLE_INTROS = [
    "The bridge troll heaves itself up from the shadows, drawn by your challenge.",
    "A lean grey wolf steps from the pines, eyes fixed on your pack.",
    "The bandit leader draws a curved blade and blocks the road.",
    "Something vast unfolds from the web above the tunnel.",
    "The skeleton lifts its rusted sword as you cross the threshold.",
    "A goblin scout drops from the ridge, knife already drawn.",
    "The bog hag rises from the reeds, trailing black water.",
    "The orc warrior slams his shield and charges.",
    "The wraith drifts through the chapel wall, reaching for you.",
    "The bear wakes, rears, and roars across the hollow.",
    "The dark knight draws a blade that drinks the torchlight.",
    "The giant spider descends on a thread of pale silk.",
    "The lich king rises from the throne, and the dead rise with him.",
    "The mercenary grins and draws steel at the ford.",
    "The wolf pack spills from the treeline, silent and fast.",
    "The golem cracks the flagstones as it turns toward you.",
    "The witch's familiar screams, and the witch follows.",
    "The pirate captain kicks the crate aside and draws his cutlass.",
    "The minotaur lowers its horns and charges down the corridor.",
    "The dragon unfolds from the hoard, and the gold slides away.",
]
