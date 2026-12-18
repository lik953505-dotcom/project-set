# Map asset sources

Which image files each map uses, and where they came from.
All paths are under `res://assets/`. Licenses are in `Docs/Licenses/`.

## Block (tile) sheets

Blocks are drawn with `TileMapLayer` nodes. The TileSet is embedded in each map
scene (not a separate `.tres`), so select a `TileMapLayer` → TileSet panel to see
the sheet below.

| Sheet | Pack / author | License file | Used in maps |
|---|---|---|---|
| `Sprites/Shared/Tilemap/tilemap_packed.png` | Kenney, Pixel Platformer (CC0) | `Kenney_PixelPlatformer_SOURCE_AND_LICENSE.txt` | 01, 02, 03 |
| `Sprites/CH1_Earth/Natural Resource/Tiles.png` | Anokolisa, Sidescroller Pixelart Forest 16x16 | `Anokolisa_Terms.txt` | 04, 05, 06, 08 |
| `Sprites/Shared/Tilemap/tileblock.png` (renamed from `IndustrialPunk_Tileset.png`) | GiMiCkO, Industrial Punk | `GiMiCkO_IndustrialPunk_SOURCE_AND_LICENSE.txt` | 04 – 12 (all) |
| `Sprites/Shared/OldGrowth/old_growth_tileset-export.png` | Probably BucketBrigade, Old Growth Adventure (**license not confirmed**) | `BucketBrigade_OldGrowth_SOURCE.txt` | 04, 05, 06 |

The glowing outlines named `Rim` in maps 07 – 12 are `Line2D` nodes: they are drawn
by Godot, not taken from an image.

## Props and decorations (Sprite2D)

| File | Pack / author | Used in maps |
|---|---|---|
| `Sprites/CH1_Earth/Natural Resource/Props-Rocks.png` (parts) | Anokolisa | 04, 05, 06, 08 |
| `Sprites/CH1_Earth/Natural Resource/Tree-Assets.png` (parts) | Anokolisa | 04, 05, 06 |
| `Sprites/CH2_Purge/Factory_CraftPix/Bench.png`, `Barrel1.png`, `Fence2.png` | CraftPix | 07, 09, 10, 11, 12 |
| `Sprites/Shared/WarpedCity_Ansimuz/control-box-3.png` | Ansimuz, Warped City (CC0) | 10, 11 |

Glow effects use `GradientTexture2D` (made in Godot, no file).

## Backgrounds

| Folder | Pack / author | Used in maps |
|---|---|---|
| `Backgrounds/Shared/RoomHorizons/` | No source recorded (probably made for this project) | 02, 03 |
| `Backgrounds/CH1_Earth/Forest_EderMuniz/` (Layer_0003 – 0010) | Eder Muniz, Free Pixel Art Forest | 04, 05 |
| `Backgrounds/CH1_Earth/Forest/Background.png` | No source recorded (probably made for this project) | 06 |
| `Backgrounds/CH2_Purge/Industrial_Ansimuz/` | Ansimuz, Industrial Parallax | 07 |
| `Backgrounds/CH2_Purge/Caves_SzadiArt/` | SzadiArt, Pixel Fantasy Caves (commercial OK) | 08 |
| `Backgrounds/CH2_Purge/Water/Water_factory.png` | No source recorded (probably made for this project) | 09 |
| `Backgrounds/CH3_Directive/Station moon/Background.png` | No source recorded (probably made for this project) | 10 |
| `Backgrounds/CH1_Earth/DistantCity_Karsiori/` | Karsiori, City Background Pack | 11 |
| `Backgrounds/CH3_Directive/BigMoon_CraftPix/` | CraftPix | 12 |

## Shared objects (all maps)

| File | Pack / author | Used by |
|---|---|---|
| `Sprites/Shared/Objects/Spring/` | Pixel Frog | `scenes/Objects/spring.tscn` |
| `Sprites/Shared/LockedGate/LockedGate_Bars.png` | Was embedded in the scene; no source recorded | `scenes/Objects/locked_gate.tscn` |
| `Sprites/CH1_Earth/Chap1Object.png` | No source recorded (probably made for this project) | `scenes/Objects/room_key.tscn` |
| `Characters/Player.png` | No source recorded | `scenes/Robot/robot.tscn` |

## To do

- **OldGrowth:** open https://bucketbrigader.itch.io/old-growth-asset-pack, check the previews match, and copy its license into `BucketBrigade_OldGrowth_SOURCE.txt`.
- **Forest / Water / Station moon backgrounds, Chap1Object.png, RoomHorizons, Player.png:** no source is written down. If you made them yourself, note it here; otherwise add where they came from.
