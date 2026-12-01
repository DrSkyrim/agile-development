# Test checklist: branch `feature/sprint-6-assets` (real models)

Open the project once so Unity imports the FBX and texture changes, then commit any new `.meta` changes.
Models used are listed in `Assets-Memory.md`. Still block models: school, ambulance, police car, fire truck, school bus, long truck.

- [ ] Every building type shows a textured model (homes, shops, factories, high-rises, civic, power plant, tower, sewage outlet). No grey blocks except the school.
- [ ] The front of civic buildings (hospital, police, fire) faces the road on both sides of a road. If one model faces the wrong way, say which (a per-model turn is a one-line change).
- [ ] Each model stands on the ground, is centred on its plot and does not stick into the road or neighbours.
- [ ] Sizes look right. The high-rises (`Cube.003` especially) are very tall for their plot; tell me if that is too much. The sewage outlet is a flattened pipe on a 2x1 plot.
- [ ] Textures look right (not black or pink). The three high-rises have only a colour map.
- [ ] Cars: cars and trucks drive front first (not backwards) and have sensible size. The car model varies between sedan and the three other bodies.
- [ ] Demolishing, saving and loading, the pop-in animation, fire overlay and the Inspect panel still work.
- [ ] Frame rate stays acceptable in a big city (models are heavier than blocks). Tell me if it drops.
- [ ] The console shows no "Model ... not found" warnings.
