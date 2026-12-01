# Asset memory (what art we have)

Kept up to date by Claude: check this file before wiring in models. Last updated 2026-12-01 (assets commits cf068b9, 6448487 on `feature/sprint-6-d`).
All under `Assets/Resources/OBJECTS/`. Every FBX is binary, one baked material + PBR texture set (Diffuse, Normal, Roughness) per file. Each model is a child object of its FBX, found by name. `.meta` files are committed. No LFS (total about 72 MB).

| FBX (folder) | Child objects (names in file) | Meaning | Used in game? |
|---|---|---|---|
| `First buildings+Cars/Assets_1.fbx` | `Cube`, `Cube.002`, `Cube.003` | High-rise residential buildings (3 variants) | no |
| | `Plane.004_Material.005_0` | The 1+1 road (one lane each way) | no |
| | `1_20 - Default_0.001`, `2_Textures Body _0.001`, `Body_Textures Body 1_0.001` | Cars (3 variants) | no |
| `new cars/new cars.fbx` | `sedan`, `big van `, `small truck` (note trailing space) | Cars | no |
| `New buildings/new buildings.fbx` | `1`, `2` | Residential buildings | no |
| | `factory 1`, `factory 2` | Industrial (factories) | no |
| `Shops+Hospital+Police Station/...fbx` | `Shop 1`, `Shop 2`, `Shop 3` | Commercial (shops) | no |
| | `Hospital`, `Police Station` | Civic buildings | yes, branch `feature/sprint-6-assets` (`ModelLibrary`) |
| `Fire Station/Fire Station.fbx` | `Fire Station` | Civic building | yes, branch `feature/sprint-6-assets` |
| `New Models/Plant,Tower,Pipe.fbx` | `Power Plant ` (trailing space), `Water Tower`, `Sewage pipe` | Utilities (the pipe is probably the sewage outlet) | no |

## Not yet available
School, ambulance/police car/fire truck/school bus, dense residential apartment blocks (only the three high-rises above), low-density houses beyond the two "New buildings", parks, transit, terrain, sound, day/night.

## To do when wiring in
- Normal map textures: set to the Normal map type in their .meta files (done on `feature/sprint-6-assets`).
- Check model scale and pivot (FBX units) against the game's building footprints and lot sizes.
- Trailing spaces in some object names (`big van `, `Power Plant `): match them exactly or rename in Blender.
- Stray files `.DS_Store` and `First buildings+Cars/__MACOSX` are committed; remove and ignore.
- `Material_1/MergedBake_Bake1_PBR_Diffuse copy.png` is the texture of `Assets_1.fbx` (only a diffuse map).

## How models are used
`Game/ModelLibrary.cs` maps a `BuildingShape` to an FBX child name and its texture folder (all under Resources). Each model is scaled uniformly to 92% of the building footprint, turned so its long side follows the footprint's long side, centred and put on the ground. If a model or texture is missing, the old block model is used and a warning is logged. To add a model: add a line to `Entries`.
