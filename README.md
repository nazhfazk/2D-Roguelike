# Below the Bell

Bumi Studio Game Programmer Technical Test — Option C

## Game Overview

A 2D first-person roguelike set in a drowned city. Fight enemies with a harpoon, dodge incoming attacks, manage HP, Stamina and Air, and choose your route through four procedurally varied stages.

Defeat the Bell-Warden and survive the final encounter to win. Losing all HP ends the run. Each new expedition resets your resources and equipment and generates a new route.

## How to Run

* Engine: Unity 6000.0.75f1 (URP 2D)
* Language: C#
* Platform: Windows 64-bit
* Build: [Build/](Build/)

Download and extract the repository, then run `Build/Below the Bell.exe`. Keep all build files together.

To run from source, open the project in the specified Unity version, open `Assets/Scenes/MainMenu.unity`, and enter Play Mode.

### Controls

|Input|Action|
|-|-|
|Left click|Attack / interact with UI|
|A / D + Space|Dodge left / right|
|A / D|Select route, reward or event choice|
|W / S|Select event choice or navigate menus|
|1 / 2 / 3|Select reward or event choice|
|E / Enter|Confirm selection|
|Esc|Pause / resume or go back|

## Technical Decisions

* **Run state:** `RunState` stores resources, equipment, seed and stage. `RunController` manages progression and validates actions so travel costs and encounter completion cannot be applied twice through normal progression. Restart reloads the scene to create a fresh run.
* **Procedural generation:** I chose seeded encounter generation over procedural dungeon geometry. Each run has a random combat opener, three stages with two route options each, and a fixed boss. At least one Air Supply option is guaranteed. Routes, rewards and event outcomes use separate seeded random sequences.
* **Resources:** HP reaching zero ends the run. Dodging costs Stamina, and attacks delay its regeneration. Air is spent on travel rather than over time; reaching zero causes drowning damage at encounter completion if Air has not been restored.
* **Combat:** Attacks and dodges use timed states rather than collision detection. A successful dodge can unlock a one-use 2x damage counterattack. The boss adds a Double Strike that requires dodging both hits to earn the counter.
* **Content:** Enemy, encounter and equipment definitions use ScriptableObjects, separate from runtime state. Equipment replaces items in the same slot rather than stacking. An orthographic camera and layered sprites provide first-person depth without a 3D environment.

## What I Would Do With More Time

* Test more seeds and equipment combinations to refine resource balance.
* Add more encounter and environment variations.
* Add a run journal for player feedback and debugging.
* Refine traversal visuals and add basic audio controls.

## Known Issues

* Corridor and route junction colors differ slightly.
* Minor sprite seams may appear during traversal.
* Audio volume is fixed, with no in-game settings.

## Asset Credits

* Environment: [Screaming Brain Studios — Dungeon Crawler Pack and Cave Walls Addon](https://screamingbrainstudios.com/dl-first-person-dungeon-crawler/)
* Enemies: [elie automata — Cursed Tide](https://elie-automata.itch.io/cursed-tide-3-animated-characters-portraits-skill-art)
* Harpoon and equipment: [M-Xing Studio — Abyssal Flotsam](https://meng-xing.itch.io/dark-water-fishing-abyssal-flotsam-rpg-icons)
* Menu: [Firepious — The Drowned](https://firepious.itch.io/the-drowned) (AI-assisted artwork)
* Audio: [Kenney Impact Sounds](https://kenney.nl/assets/impact-sounds), [Aquaria — cynicmusic](https://opengameart.org/content/aquaria), [Air Whoosh — pyranostudios](https://opengameart.org/content/air-whoosh)
* Fonts: Cinzel and Source Sans 3

## Development Tools

I used ChatGPT for review and documentation, and Codex for complex scripts implementation and debugging. I write the initial setup scripts which then Codex agent continue for more complex implementation.

