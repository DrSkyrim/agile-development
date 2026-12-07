# Asset memory (what art we have)

Kept up to date by Claude: check this file before wiring in models. Last updated 2026-12-01 (assets commits cf068b9, 6448487 on `feature/sprint-6-d`).
All under `Assets/Resources/OBJECTS/`. Every FBX is binary, one baked material + PBR texture set (Diffuse, Normal, Roughness) per file. Each model is a child object of its FBX, found by name. `.meta` files are committed. No LFS (total about 72 MB).

| FBX (folder) | Child objects (names in file) | Meaning | Used in game? |
|---|---|---|---|
| `First buildings+Cars/Assets_1.fbx` | `Cube`, `Cube.002`, `Cube.003` | High-rise residential buildings (3 variants) | yes, branch `feature/sprint-6-assets` |
| | `Plane.004_Material.005_0` | The 1+1 road (one lane each way) | no (roads are drawn by code) |
| | `1_20 - Default_0.001`, `2_Textures Body _0.001`, `Body_Textures Body 1_0.001` | Cars (3 variants) | yes, branch `feature/sprint-6-assets` |
| `new cars/new cars.fbx` | `sedan`, `big van `, `small truck` (note trailing space) | Cars | yes, branch `feature/sprint-6-assets` |
| `New buildings/new buildings.fbx` | `1`, `2` | Residential buildings | yes, branch `feature/sprint-6-assets` |
| | `factory 1`, `factory 2` | Industrial (factories) | yes, branch `feature/sprint-6-assets` |
| `Shops+Hospital+Police Station/...fbx` | `Shop 1`, `Shop 2`, `Shop 3` | Commercial (shops) | yes, branch `feature/sprint-6-assets` |
| | `Hospital`, `Police Station` | Civic buildings | yes, branch `feature/sprint-6-assets` (`ModelLibrary`) |
| `Fire Station/Fire Station.fbx` | `Fire Station` | Civic building | yes, branch `feature/sprint-6-assets` |
| `New Models/Plant,Tower,Pipe.fbx` | `Power Plant ` (trailing space), `Water Tower`, `Sewage pipe` | Utilities (the pipe is probably the sewage outlet) | yes, branch `feature/sprint-6-assets` |

## Not yet available
School (still a block model), ambulance/police car/fire truck/school bus, long articulated truck (still block models), dense residential apartment blocks (only the three high-rises above), low-density houses beyond the two "New buildings", parks, transit, terrain, sound, day/night.

## To do when wiring in
- Normal map textures: set to the Normal map type in their .meta files (done on `feature/sprint-6-assets`).
- Check model scale and pivot (FBX units) against the game's building footprints and lot sizes.
- Trailing spaces in some object names (`big van `, `Power Plant `): match them exactly or rename in Blender.
- Stray files `.DS_Store` and `First buildings+Cars/__MACOSX` are committed; remove and ignore.
- `Material_1/MergedBake_Bake1_PBR_Diffuse copy.png` is the texture of `Assets_1.fbx` (only a diffuse map).

## Mapping (Game/ModelLibrary.cs)
- Homes (cottage, bungalow, chalet, villa, farmhouse, row houses, four-plex): `1` / `2`. Shops, office, towers, mall: `Shop 1-3`. Shed, warehouse, factory, silo yard: `factory 1/2`. Apartment block and high-rise: `Cube`, `Cube.002`, `Cube.003`. Civic and utilities: their own model (sewage outlet uses `Sewage pipe`).
- Cars: sedan and the three bodies in Assets_1. Short truck: small truck / big van. A building's id (a vehicle's variant) picks among several models.
- Facing: all buildings are turned 180 degrees (fixed), so the front faces the road (checked for the hospital); vehicles use no turn. No auto-rotation any more.

## How models are used
`Game/ModelLibrary.cs` maps a `BuildingShape` to an FBX child name and its texture folder (all under Resources). Each model is scaled uniformly to 92% of the building footprint, turned so its long side follows the footprint's long side, centred and put on the ground. If a model or texture is missing, the old block model is used and a warning is logged. To add a model: add a line to `Entries`.

## Ground texture (optional)
Put a seamless grass/ground picture at `Assets/Resources/Textures/Ground.png` (or .jpg, tileable, e.g. 1024x1024). The game uses it for the ground automatically (one repeat covers 24 m, change `CustomGroundTileMetres` in CityRenderer to resize). Without it the plain green grid is used.
## Road model
`Plane.004` in Assets_1 is a flat 200x200 plane whose texture is a plain grey tile with edge lines (region of the Material_1 diffuse map). Roads are drawn by code with lane markings, so it is not used.

## Sounds (Resources/SOUNDS, added 2026-12-07)

| Folder | File | Used for |
|---|---|---|
| Main Menu | 767856 sunixmuz bizarre-place (mp3) | main menu music |
| Radio | 822361 denispavlovmusic smooth-jazz-loop 80bpm (wav), 859695 madgravitystudio jazz-me (wav) | in-game radio (off by default) |
| Factory Selection | u_f1ee7vf7na factory-ambience (mp3) | cue when a built industrial building is clicked |
| Road Construction | freesound_community road-works (mp3) | cue when a road is laid |
| School selection | kids-and-students-play-in-the-school (mp3) | cue when a built school is clicked |

Credit line (required by the author for the menu track, shown in the main menu): "Music by SunixMuz, licensed under CC BY" (https://www.youtube.com/@SunixMuz). The track may be used in games, commercial or not, but not redistributed on its own. Other sounds need no credit. Cues play when a built factory (industrial building) or school is clicked, and when a road is laid.
