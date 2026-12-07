# Gaps checklist: what is done and what is left after Sprint 6

First written 2026-11-16 at the end of Sprint 5, updated 2026-12-02 after Sprint 6 work (branches `feature/sprint-6`, `feature/sprint-6-d`, `feature/sprint-6-assets`; the last one contains everything). Compared against the user stories document (stories 1 to 9 plus the epics) and the GitHub issues (#1 to #41, read by title only). Details per phase: `Sprint6-Plan.md`; what to test: `Sprint6-D-TestChecklist.md` and `Assets-TestChecklist.md`. Items marked "(untested)" are compile-checked only, not yet tried in the Unity Editor.

## Where the game differs from the stories

- [ ] Buildings grow from zoning; the player does not place single buildings. Stories 3, 4 and 5 (choose a building, building construction cost, "cannot afford this building") still do not match for homes, shops and factories. Partly closed: the player now places and pays for civic buildings (power plant, water tower, sewage outlet, hospital, police, fire station, school) and they can be refused when unaffordable. Decide: change the stories, or add a "place a building" mode.
- [x] Income model: DECIDED (2026-11-26): keep the weekly tax per employed worker and per shopper served, minus road upkeep; no rent and no building upkeep. Stories 5 and 6 need updating to match.
- [x] The budget settles once per game day (story 8).

## Done

- [x] 1.1 View the budget (#28), 1.2 check construction costs (#29), 1.3 prevent unaffordable construction (#30): now for roads, cables, pipes, upgrades and civic buildings.
- [x] 2 Build roads (#31). Free-form roads, upgrades with roadworks (road closed 4 days, then changes type), undo and redo.
- [x] 5 Population in the HUD, plus housing capacity, free jobs and a "needs more housing" hint (Jobs metric, advice line).
- [x] 6 Workers and shoppers generate income; hospital (extra demand) and school (more workers) now have real effects.
- [x] Road capacity (stories 2, 7, 9; #36, #38): the Inspect tool shows capacity, load and remaining capacity; the traffic overlay (O) colours roads by load; road prices and descriptions are shown before building.
- [x] Road closure (#9): accidents close a street for a day (red), roadworks for cables, pipes and upgrades close roads (orange).
- [x] Select a building or road and see capacity, residents, workers, load, income, service status and demolition refund (story 9, #38): the Inspect tool.
- [x] Financial summary (story 8, #37): day summary panel with income, expenses and the refunds.
- [x] Expected income and expenses per building (stories 6, 8): shown in the Inspect panel.
- [x] Low-money and expenses-above-income alerts (#39, #40).
- [x] Capacity check for new buildings, first version (story 7, #36): the Inspect panel shows how full the road in front is and warns about jams. No estimate before placing yet.
- [x] Milestones (#14) with explanations: 100, 1,000, 5,000 and 10,000 residents unlock hospital, police, fire station and dense housing, and school. The reward is the unlock, not money.
- [x] Random events (#11): accidents (road closure) and fires (fire trucks put them out; without a station the building burns down).
- [x] Infrastructure (#17, epic): river, power plant and cables, water tower, sewage outlet, free-form water pipes, services requirement after 100 residents, half refund on demolition.
- [x] Traffic feeds back into the economy: congestion slows trips and lowers growth and income, with advice and the jam line in Inspect.
- [x] Vehicles (#10, #13), zoning and roads (#7, #23): done. Issues look ready to close or update.
- [x] Menus and UI: 5 save slots with overwrite confirmation, settings (edge scrolling, camera speed, interface size) in main and pause menus, traffic overlay, minimap with toggle button, tooltips on the UI, notification log, camera panning and edge scrolling, controls help, undo and redo.
- [x] Real models and textures (#4, #5, #13, #25), branch `feature/sprint-6-assets` (untested): every building type except the school, and cars, short trucks and vans use the FBX models; houses and dense housing take 2x2 to 3x3 plots. The 1+1 road model is not used (roads are drawn by code). Optional ground texture hook: put a file at `Resources/Textures/Ground.png`.

## Out of scope (decided)

- Happiness and pollution or environment indicators (product owner, 2026-11-27).
- Building upkeep and rent (2026-11-26).
- Git LFS: not needed, all assets are about 72 MB.

## Still open

Needs a decision or input
- [ ] Stories 3, 4, 5: place-a-building mode or change the stories (see top).
- [ ] Zoom-out road bug (UX 1): roads are blocked or unclear when zoomed out; waiting for tester details (Mohamed).
- [ ] Wishlist, to consult the team: should building a road that creates an intersection (splitting an existing road) close that road for a few days?
- [ ] Ground texture file: someone has to pick a seamless texture and drop it in `Resources/Textures/Ground.png`.

Not done
- [ ] Day/night cycle (#12): postponed; the ground and roads use unlit materials, so it needs the new materials first.
- [ ] Sound effects and music (#16, #21, #41): waiting for sound files.
- [ ] Missing models: school, ambulance, police car, fire truck, school bus, long truck (still block models).
- [ ] Capacity estimate before placing a building (story 7, #36): warn about the traffic a new building would add.
- [ ] Building upgrades do not exist.
- [ ] Expected income or expenses shown before placing a building.
- [ ] Try everything in Unity: Phase G menus, tooltips, notification log, road upgrade works and all models are only compile-checked.

## Traffic and economy follow-ups

- [x] Traffic feeds back into the economy (see above).
- [ ] Trips start and end at real buildings, not a random spot on the building's road.
- [ ] Trip counts follow real demand; today they are capped at 0.5 vehicles per building (`CityTraffic.VehiclesPerBuilding`).
- [ ] Heavy roads can jam badly at 0.5 per building. Idea: let trips taper off while roads are jammed.
- [ ] Left turns do not yield to oncoming traffic at lit junctions.
- [ ] Vehicles are not saved; public transport and parking do not exist (the Transit, Parks and Terrain tools are greyed-out placeholders).
- [ ] Balance demand, growth, taxes and costs after playtesting (homes per building were raised when houses got bigger plots).
- [ ] Old saves: buildings whose size changed (houses, dense housing) and saves made before pipes became free-form lose those buildings or pipes.

## Menus and UI

- [x] More than one save slot; settings screen (audio is not included until there is sound).
- [x] Traffic UI: congestion overlay (O). A vehicle count is not shown.
- [ ] Other polish found while testing.

## Update 2026-12-03 (sprint-6-e)

Done: bridges, free-form cables, curved auto-connect, off-map highway, service icons, job rebalance, resident cut, faster speed, Esc closes panels, bigger cars, traffic endpoints / parking / daily rhythm, idle-building estimate. See Sprint6-E-TestChecklist.md.
Decided 2026-12-03: utility prices halved; zoom-out road bug ignored (no details). Still open: day/night and sound, missing models (school, emergency vehicles, school bus, long truck), ground texture file, intersection-closure wishlist.

## Update 2026-12-07

Done: second UX evaluation items (see Sprint6-Plan.md), sound and radio. Still open: day/night, missing models, ground texture file, intersection-closure wishlist, real-time test of everything in the engine.
