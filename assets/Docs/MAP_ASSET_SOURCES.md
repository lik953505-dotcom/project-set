# Map asset sources

Which image files each map uses, and where they came from.
All paths are under `res://assets/`. Licenses are in `Docs/Licenses/`.

## Block (tile) sheets

Blocks are drawn with `TileMapLayer` nodes. The TileSet is embedded in each map
scene (not a separate `.tres`), so select a `TileMapLayer` → TileSet panel to see
the sheet below.

| Sheet | Pack / author | License file | Used in maps |
|---|---|---|---|
| `Sprites/Shared/Tilemap/tilemap_packed.png` | Probably Kenney "Pixel Platformer" (same file names, 18×18 tiles), **not confirmed** | none yet | 01, 02, 03 |
| `Sprites/CH1_Earth/Anokolisa/Tiles.png` | Anokolisa, Sidescroller Pixelart Forest 16x16 | `Anokolisa_Terms.txt` | 04, 05, 06, 08 |
| `Sprites/Shared/IndustrialPunk_GiMiCkO/IndustrialPunk_Tileset.png` | GiMiCkO, Industrial Punk | `GiMiCkO_IndustrialPunk_SOURCE_AND_LICENSE.txt` | 04 – 12 (all) |
| `Sprites/Shared/OldGrowth/old_growth_tileset-export.png` | **Unknown source** | none | 04, 05, 06 |

The glowing outlines named `Rim` in maps 07 – 12 are `Line2D` nodes: they are drawn
by Godot, not taken from an image.

## Props and decorations (Sprite2D)

| File | Pack / author | Used in maps |
|---|---|---|
| `Sprites/CH1_Earth/Anokolisa/Props-Rocks.png` (parts) | Anokolisa | 04, 05, 06, 08 |
| `Sprites/CH1_Earth/Anokolisa/Tree-Assets.png` (parts) | Anokolisa | 04, 05, 06 |
| `Sprites/CH2_Purge/Factory_CraftPix/Bench.png`, `Barrel1.png`, `Fence2.png` | CraftPix | 07, 09, 10, 11, 12 |
| `Sprites/Shared/WarpedCity_Ansimuz/control-box-3.png` | Ansimuz, Warped City | 10, 11 |

Glow effects use `GradientTexture2D` (made in Godot, no file).

## Backgrounds

| Folder | Pack / author | Used in maps |
|---|---|---|
| `Backgrounds/Shared/RoomHorizons/` | No source recorded (probably made for this project) | 02, 03 |
| `Backgrounds/CH1_Earth/Forest_EderMuniz/` (Layer_0003 – 0010) | Eder Muniz, Free Pixel Art Forest | 04, 05 |
| `Backgrounds/CH1_Earth/ProjectSET/Background.png` | No source recorded (probably made for this project) | 06 |
| `Backgrounds/CH2_Purge/Industrial_Ansimuz/` | Ansimuz, Industrial Parallax | 07 |
| `Backgrounds/CH2_Purge/Caves_SzadiArt/` | SzadiArt, Pixel Fantasy Caves | 08 |
| `Backgrounds/CH2_Purge/ProjectSET/Background.png` | No source recorded (probably made for this project) | 09 |
| `Backgrounds/CH3_Directive/ProjectSET/Background.png` | No source recorded (probably made for this project) | 10 |
| `Backgrounds/CH1_Earth/DistantCity_Karsiori/` | Karsiori, City Background Pack | 11 |
| `Backgrounds/CH3_Directive/BigMoon_CraftPix/` | CraftPix | 12 |

## Shared objects (all maps)

| File | Pack / author | Used by |
|---|---|---|
| `Sprites/Shared/Spring/` | Pixel Frog | `scenes/Objects/spring.tscn` |
| `Sprites/Shared/LockedGate/LockedGate_Bars.png` | Was embedded in the scene; no source recorded | `scenes/Objects/locked_gate.tscn` |
| `Sprites/CH1_Earth/ProjectSET/Props.png` | No source recorded (probably made for this project) | `scenes/Objects/room_key.tscn` |
| `Characters/Player.png` | No source recorded | `scenes/Robot/robot.tscn` |

## To do

- **OldGrowth:** find the original download and add a license file.
- **Tilemap (`tilemap_packed.png`):** confirm it is Kenney Pixel Platformer (CC0) and add a license file.
- **SzadiArt, Warped City:** add license files (only the source link exists, in `Notes/SET_Assets/SOURCES.txt`).
- **ProjectSET / RoomHorizons / Player.png:** no source is written down. If you made them yourself, note it here; otherwise add where they came from.
