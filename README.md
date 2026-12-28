# MazEscaper

A strategic survival game with base management, made in Unity. Five modern-day people live in a settlement in the middle of a huge labyrinth. The labyrinth closes in about 30 days, and everyone has to be out by then.

You run the settlement during the day and send crews into the labyrinth to map it, bring back supplies and find the way out.

> **Status:** the prototype is complete and playable from the first day to the ending. It is built entirely in 2D UI. The next step is moving the settlement and the labyrinth to 3D. The game text and the design documents are in Polish.

![Assigning dice to work in the settlement](Docs/Images/assignment.png)

## How it plays

- **Dice are your workforce.** Every morning each settler rolls three dice. You drag them onto work: farm, well, lumber, quarry, workshop, building, care for the wounded or a day off. Production is the sum of the pips plus a threshold bonus.
- **People are not interchangeable.** Traits, stress, wounds, illness and personal wishes decide who should stay and who should go.
- **The labyrinth is a deduction puzzle.** The map has 24 zones in three rings around the settlement. Clues narrow down where the Chamber and the Exit are.
- **Expeditions need decisions.** You choose the target, crew and equipment, then decide what to do when something happens on the way.
- **The two halves feed each other.** The settlement supplies food and tools. The labyrinth gives parts, medicine, schematics and the way out.
- **Every run is different.** The map, settlers, starting situation, events and diary pages change from game to game.

| Labyrinth map | Workshop |
| --- | --- |
| ![Round labyrinth map with clues](Docs/Images/labyrinth-map.png) | ![Workshop with item recipes](Docs/Images/workshop.png) |

## Under the hood

The game rules are plain C# with no dependency on the user interface, so the same code runs in Unity, in unit tests and in a command-line simulator.

| Folder in `MazEscaper/Assets` | What it holds |
| --- | --- |
| `Core` | Game rules, state, commands and day phases |
| `Data` | Balance and content stored as ScriptableObjects |
| `UI` | Views, windows, drag and drop |
| `Simulation` | Bots that play the game for balancing |
| `Tests` | 748 edit mode unit tests (NUnit) |
| `BuildTools` | Editor menu that builds the playtest version |

- Every player action is a command. Reversible ones can be undone.
- Randomness comes from a seed, so any game can be repeated exactly.
- Balance is checked by bots over hundreds of games. A sensible bot wins about 36% of them, and a bot that plays at random wins none.

## Getting started

You need **Unity 6000.3.27f1**.

1. Clone the repository.
2. Open the `MazEscaper` folder inside it as a Unity project.
3. Open `Assets/Scenes/Prototype.unity` and press Play.

**Standalone build:** in Unity choose `MazEscaper > Zbuduj wersje dla testerow`. The game is saved to `Builds/MazEscaper`.

**Tests:** open `Window > General > Test Runner` and run the EditMode tests.

**Balance simulator** (needs the .NET 9 SDK, run from the repository root):

```
dotnet run -c Release --project Tools/SimulationCli -- --games 500 --bot all
```

## Documents

All in Polish:

- [Game design document](Docs/MazEscaper_GDD.docx)
- [Architecture](Docs/ARCHITECTURE.md)
- [Project state](Docs/PROJECT_STATE.md)
- [Prototype 2.0 plan](Docs/PROTOTYPE_2.md)

## Authors

- **Kuba Pocztowski** ([KubaPocz](https://github.com/KubaPocz)): game design, programming
- **Patryk Budniok** ([PatrickMonsterr](https://github.com/PatrickMonsterr)): game design, 3D models and animations
