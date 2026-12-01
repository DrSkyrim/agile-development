# Test checklist: branch `feature/sprint-6-assets` (real models, step 1: civic buildings)

Open the project once so Unity imports the FBX and texture changes, then commit any new `.meta` changes.

- [ ] Hospital, police station and fire station show the real models (textured) instead of grey blocks. Other buildings are still blocks.
- [ ] Each model stands on the ground (no floating, not sunk), is centred on its plot and does not overlap the road or neighbours.
- [ ] Model size looks right next to the blocks (not tiny, not huge). If not: tell me which, and the rough factor.
- [ ] The front of the building faces the road. If it faces the wrong way, say which one (I will add a per-model rotation).
- [ ] Textures look right (not black or pink; the normal map gives some depth).
- [ ] Demolishing, saving and loading, and the pop-in animation still work with these buildings.
- [ ] The console shows no "Model ... not found" warnings.
