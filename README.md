# Second Life

A 2D Unity game about restoring an abandoned house, room by room.
Unity **6000.6.9f1**, uGUI, new Input System. Target: PC (Windows).

Open the project, open `Assets/Scenes/MainMenu.unity` and press **Play**.
Flow: MainMenu → room selection → select a room → click the item marked with `!` → solve its repair puzzle → return to the room. Hover over an item for its repair status and the prerequisite for locked items. Room selection shows the current restoration progress and has a Main Menu button. Progress is saved after every level and survives quitting.

## Folder structure

```
Assets/
  Scenes/        MainMenu, Corridor, LivingRoom, Kitchen, Bathroom, Bedroom, Level_Match3 (one scene for all 16 levels)
  Scripts/
    Managers/    ProgressManager (save/unlock rules), AudioManager, SaveData, SceneLoader, GameBootstrap, RoomId
    Rooms/       RoomData (ScriptableObject per room), RoomController, RoomObjectView
    Levels/      LevelBase (base class for mini-games), LevelContext
      Match3/    Match3Board (rules, no UI), Match3BoardView (input + animation), Match3Level (goals, moves, popups),
                 Match3LevelData + Match3TileSet (ScriptableObjects), Match3TileView, Match3GoalRow
    UI/          MainMenuController, SettingsPanel, PauseMenu (Esc), DoorButton, UIClickSound, InputHelper
    Editor/      ProjectBuilder (+ .Match3 part) and placeholder art/audio generators (menu "Second Life")
  Data/Rooms/    LivingRoom.asset, Kitchen.asset, ... : room name, background, object list (names, sprites, positions, level)
  Data/Levels/   One Match3LevelData per object, e.g. LivingRoom_1_Couch.asset (+ Fallback_Level.asset)
  Data/Match3/   Match3TileSet.asset: every match-3 sprite in one place
  Prefabs/       Rooms/Room.prefab (shared by all rooms), Rooms/RoomObject.prefab, Corridor/Door.prefab,
                 UI/SettingsPanel.prefab, UI/PauseMenu.prefab, Match3/Tile.prefab
  Resources/     Managers.prefab (spawned automatically at startup, persists across scenes)
  Audio/         MainMixer.mixer (exposed params MusicVolume, SFXVolume), Music/Music_Main.wav, SFX/SFX_Click.wav
  Sprites/       see below
  Fonts/         LazyFox pixel fonts (free; credit: LazyFox, https://lazy-fox.itch.io/)
```

## Sprites: where to drop real art

All sprites are assigned in the Inspector, nothing is loaded by path. To swap art, **overwrite the PNG with the same file name** (in Explorer/Finder or by dragging into Unity and replacing). The `.meta` file keeps the asset ID, so every reference keeps working without touching code or scenes.

| Folder | Files |
|---|---|
| `Sprites/<Room>/` | `<Room>_Background.png`, and for each object `<Object>_Broken.png` + `<Object>_Restored.png` |
| `Sprites/<Room>/Decor/` | Non-clickable props (rugs, chairs, ...) |
| `Sprites/Corridor/` | `Corridor_Background.png`, `Door_LivingRoom.png`, `Door_Kitchen.png`, `Door_Bathroom.png`, `Door_Bedroom.png` |
| `Sprites/MainMenu/` | `MainMenu_Background.png` |
| `Sprites/Match3/Tiles/` | `Tile_Nail`, `Tile_Bolt`, `Tile_WoodPlank`, `Tile_FabricPatch`, `Tile_PaintCan`, `Tile_GlassShard`, `LineClear_Row`, `LineClear_Column` (arrow overlays for special tiles) |
| `Sprites/Match3/Board/` | `Cell_Light`, `Cell_Dark`, `Tile_Selected` (from the Match3 pack) |
| `Sprites/Match3/UI/` | `Icon_Moves` (stopwatch, from the Match3 pack) |
| `Sprites/Level/` | `Level_Background.png` (backdrop of the fallback level) |
| `Sprites/UI/` | `ClassicalButtons.png` (button skin, sliced 4×3), `UI_Panel`, `UI_Padlock`, `UI_SliderTrack/Fill/Handle`, `UI_Gear`, `UI_BackArrow`, extra button/icon sheets |

Current room objects (list order = unlock order). File names follow the furniture pack, display names are set in the RoomData assets:

| Room | Objects (file name → shown as) | Decor |
|---|---|---|
| LivingRoom | Couch → Sofa, Bookcase → Bookshelf, TVTable → TV Stand, FloorLamp → Floor Lamp | Mirror, CarpetMedium |
| Kitchen | Stove, Refrigerator → Fridge, KitchenWorkspace → Cabinets & Sink, Table | WallShelf, Chair |
| Bathroom | Bath → Bathtub, Vanity → Sink & Mirror, Toilet, WashingMachine → Washing Machine | Cabinet, Rug |
| Bedroom | Bed, Wardrobe, Commode → Nightstand, WorkTable → Desk | CarpetLarge, OfficeChair, PedBed |

Notes:
- The four room backgrounds include permanent decorations such as rugs, plants and wall art. Each repairable item still has two separate sprites. The `_Broken` variant adds visible wear and the `_Restored` variant shows the repaired item.
- Room previews, room scenes, and the standard repair levels share the room background artwork. A custom repair level can assign its own `LevelBackground`.
- Sprites in `Sprites/Match3/Board` and `/UI` are smooth art (bilinear, 100 pixels per unit). Everything else is pixel art: sprites are imported as Point filter, no compression, **16.67 pixels per unit**, so 1 art pixel = 6 UI units on the 1920×1080 canvas. New PNGs in `Assets/Sprites` get these settings when you run the builder again, or set them by hand.
- Each object is fitted into its box with its aspect ratio kept, so art of a different size still works. Adjust the box with `size` in the RoomData asset.

## Changing rooms and objects

Select `Assets/Data/Rooms/<Room>.asset`:
- **Objects**: name, broken/restored sprite, `position` (canvas units, 0,0 = screen center, y up), `size`, `levelData` (its match-3 level), `levelSceneName` (leave as `Level_Match3`). Add, remove or reorder freely; save data resizes automatically.
- **Decor**: same idea, but not clickable.
- **Background**: the room background sprite.

## Progress and save file

`ProgressManager` (on `Resources/Managers.prefab`) saves JSON to `Application.persistentDataPath/save.json`
(on Windows: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Second Life\save.json`).
Unlock rule: object 0 of every room is unlocked, and object N unlocks when N-1 is completed. Rooms never lock each other.
**Play** resumes in the last Corridor/Room scene. To reset progress, delete `save.json` or, in Play mode, use the ⋮ menu on the ProgressManager component → *Reset Progress*.

## Repair mini-games

The `game` field on each level asset selects its repair puzzle. Each room has a distinct mechanic, with four challenges in furniture unlock order.

| Room | Challenges in unlock order |
|---|---|
| Living room | Swap adjacent materials and make matches to meet each object's collection goals. |
| Kitchen | Grab any square of a piece and drag it into the tray. A mint preview shows a valid fit. Fill the rectangle to glaze the tiles in a diagonal wave. |
| Bathroom | Connect matching taps with continuous pipes. Use every square and keep the routes from crossing. |
| Bedroom | Stitch four small nonograms using the numbered clues. Mark empty squares with crosses or use Hint to highlight one stitch to add or remove. |

### Match-3 configuration

Every object opens the same scene, `Level_Match3`. What gets played comes from the object's **Level Data** asset (`Assets/Data/Levels/<Room>_<n>_<Object>.asset`), passed in by `RoomController` through `LevelContext`:

| Field | Meaning |
|---|---|
| `columns`, `rows` | Board size (7×8 by default) |
| `blockedCells` | Cells that stay empty forever. (0,0) is bottom-left. Falling tiles skip over them |
| `tileTypes` | Materials that can appear (at least 3) |
| `goals` | 1-2 goals: material + how many to clear |
| `moveLimit` | Moves available. Only accepted swaps cost a move |
| `randomSeed` | 0 = new board each time; any other number = same starting board |
| `LevelBackground` | Full-screen backdrop for this level |
| `showObjectProp` | Show the broken object next to the board |

Rules:
- Swap two neighbouring tiles. The swap only happens if it makes a line of 3+; otherwise the tiles slide back and no move is spent.
- Matched tiles clear, tiles above fall, and new ones drop in from the top. Cascades are free.
- A line of **4+** leaves a **line-clear** tile (arrow overlay) on the swapped tile: a horizontal match clears its row, a vertical match clears its column. It fires when matched, when swapped with any neighbour (always allowed), or when hit by another line-clear.
- If no move is possible, the board reshuffles.
- **Win:** all goals reach 0, giving "Level Complete!". `ProgressManager.CompleteLevel(room, index)` is called and the game returns to the room.
- **Lose:** moves run out. "Try Again" restarts the same level with no penalty.
- **Back arrow** (top-left) leaves without changing progress. The **gear** (bottom-left) opens the same settings panel as the menus.

The sofa needs fabric patches. The board, goals and move limit fields apply to levels configured for match-3. The builder preserves existing level assets.

To swap tile art, overwrite `Sprites/Match3/Tiles/Tile_<Type>.png`, or drag new sprites into the slots of `Data/Match3/Match3TileSet.asset`.

### Making a different kind of mini-game

1. Create a script that inherits `LevelBase` (see `Match3Level`).
2. Set up the puzzle in `OnLevelStarted()`. `Room`, `Index` and `ObjectData` are already filled in.
3. Call `CompleteLevel()` on win or `AbortLevel()` to leave. Saving and returning to the room are handled for you.
4. Make a scene for it, add it to *File → Build Profiles → Scene List*, and type its name into the object's `levelSceneName`.
   If that scene can't be loaded, the game falls back to `Level_Match3`.

## Audio

`AudioManager` (on `Managers.prefab`) plays the looping music through the **Music** group and UI clicks through the **SFX** group of `Audio/MainMixer.mixer`. The settings sliders set the exposed `MusicVolume`/`SFXVolume` parameters (in dB) and save to PlayerPrefs. Replace `Music_Main.wav` / `SFX_Click.wav` (placeholder synth sounds) with the same file names, or assign other clips on the prefab.

## The builder (menu "Second Life → Rebuild Project")

`Assets/Scripts/Editor/ProjectBuilder.cs` generated the scenes, prefabs, room data, mixer and placeholder art. Running it again:
- **overwrites** all scenes and prefabs, so hand edits to them are lost;
- does **not** touch existing PNGs, audio files, RoomData, level or tile-set assets. It only creates missing ones (e.g. a `_Broken` sprite you deleted), and only fills empty `levelData` slots.

Once you start editing scenes by hand, you don't need the builder any more.
