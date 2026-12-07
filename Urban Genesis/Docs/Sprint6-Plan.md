# Sprint 6 plan: next features, in order

Built from `Gaps-for-Sprint6.md` (what the user stories still need) and the first UX evaluation (Mohamed Gamal, 23 Nov 2026). Items marked **(verify)** are things the tester reported that may already work and just are not discoverable; they get checked first.

## Status (updated 27 Nov 2026)

| Phase | Branch | State |
|---|---|---|
| A: first-impression fixes | `feature/sprint-6` | done, except the zoom-out road bug (waiting for tester details) |
| B: information | `feature/sprint-6` | done |
| C: protect the player | `feature/sprint-6` | done (plus the Undo/Redo arrow icons) |
| D: balance | `feature/sprint-6-d` | done |
| E: more game | `feature/sprint-6-d` | minimap, random events, menus, traffic-to-economy done; day/night, sound, real assets still open; pollution and happiness out of scope |
| F: infrastructure and services | `feature/sprint-6-d` | done |
| G: menus (save slots, settings) | `feature/sprint-6-d` | done, compile-checked only |

`feature/sprint-6-d` holds everything in `feature/sprint-6` plus D to G. Test checklist for D to G: `Sprint6-D-TestChecklist.md`.

Order rule: fix what confuses a first-time player, then show information, then protect the player from mistakes, then balance, then add new content.

## Phase A: first-impression fixes (small, do first)

- [x] Date shows "15 May 2026": the start date is hard-coded. Start from today's real date (or a clearly intended in-game date). *(UX: first impressions)*
- [x] Demolishing homes does not lower the population: make the population react straight away, not at the next economy update. *(UX 10)*
- [ ] Building roads when zoomed out is blocked or unclear: let roads be planned at any zoom, or say why not. **(verify)** *(UX 1)*
- [x] Camera: add left-drag panning when no tool is active, and edge scrolling. Middle-drag panning already exists but was not found. *(UX 2)*
- [x] Controls help panel (F1 or "?") (key `H` or a "?" button) listing camera and tool controls. *(UX 2, 4)*
- [x] Pause and speed controls were not noticed (pause button turns amber while paused): make them more visible, check space and the buttons. **(verify)** *(UX first impressions)*
- [x] Why can't I repeat building a house (tool stays selected; status line now shows a hint per tool): check that the zoning tool stays selected after painting, and that the status line says what to do next. **(verify)** *(UX 4, 5, 7)*

## Phase B: information (the biggest gap in the stories and the UX report)

- [x] **Inspect tool** (key I or 9; panel shows capacity, jobs, workers, income, road load) (select a building, road or junction): residential shows capacity, residents, free places; industrial/commercial shows jobs, workers, free positions; road shows type, capacity, current load, remaining capacity; building shows its upkeep and income per day. *(story 9, #38; UX 9, 14)*
- [x] Costs everywhere (prices on road chips, hints, refund note): show the price of each road type in the road options, price of rebuilding when upgrading, refund when demolishing, and say plainly whether demolishing costs money. *(stories 1.2, 8; UX 9, 11, 14)*
- [x] Housing and jobs overview (Jobs metric in the HUD) in the HUD: housing capacity next to population, free jobs, a "needs more housing" hint. *(story 5, UX 9)*
- [x] Happiness indicator removed from the HUD (happiness is now a wishlist feature). *(UX 12)*
- [x] Explain milestones (progress line under the bar): show the milestone criteria and progress. *(UX 12)*
- [x] Road capacity and load (Inspect shows capacity; overlay on key O or the route button): show a road's capacity before building it, and colour roads by load (congestion overlay). *(stories 2, 7, 36)*
- [x] Explain road types versus upgrades (description in the status line): short description of each road type in the road options and in the Upgrade tool. *(UX first impressions)*
- [x] Financial summary (panel at the end of every day) (day end): starting budget, income, expenses, final budget; per-building income and expenses. *(story 8, #37)*

## Phase C: protect the player

- [x] Warn before destructive actions (second click to confirm for upgrades that demolish and for removing a road; Undo covers the rest): zoning over zoned lots or buildings, demolishing, upgrading a road that removes buildings (show count, ask to confirm). *(UX 13)*
- [x] **Undo** (and redo, Ctrl+Z / Ctrl+Y and HUD buttons) for building, zoning, demolishing and upgrading. *(UX 13)*
- [x] "Clear zoning" and "Demolish" with fill mode (Clear zoning chip in the zoning options, key 8, Fill side toggle) so a whole side can be removed in one click; make Clear zoning easy to find. **(verify)** *(UX 6)*
- [x] Low-money and expenses-above-income alerts. *(#39, #40)*

## Phase D: balance

- [x] Starting money and prices (start $100,000; a road is refused if the upkeep it adds would drain the treasury within 4 weeks; unpaid upkeep stops at $0 instead of going negative): the treasury goes negative after a handful of buildings. Rebalance starting funds, road prices, taxes and upkeep; stop spending that would leave the budget negative. *(UX 8)*
- [x] Rent and building upkeep: DECIDED by the product owner (2026-11-26): keep the tax model, no building upkeep or rent (it would take away from the fun). Update stories 5 and 6 to match. *(stories 5, 6)*

## Phase E: more game

- [x] Minimap in a corner (bottom left, click to jump). *(UX 3)*
- [x] Capacity check for new buildings, first version: the Inspect panel shows how full the road in front of a building is and warns when it is jammed. *(story 7, #36)*
- [-] Pollution / environment indicator: out of scope for this course (product owner, 2026-11-27), along with happiness. *(UX first impressions)*
- [x] Traffic feeds back into the economy: the vehicles on every road are counted against its capacity; fuller roads cost more to drive (up to 4 times, smoothed over time), so homes reach fewer jobs, shops and deliveries through them, which lowers income and growth. The advice line names jams when the average trip is 25% slower, and the road Inspect panel shows the slowdown.
- [x] Random events with road closure (#11, #9): an accident closes a street for a day, shown in red (fires are in Phase F). [x] Milestone reward (#14): first a money bonus, now replaced by the unlocks of Phase F. [ ] Day/night cycle (#12): postponed, the ground and roads use unlit materials, so it needs the new assets and materials first.
- [ ] Sound effects and music (#16, #21, #41).
- [ ] Real models and textures (#4, #5, #13, #25).
- [x] Infrastructure (#17, epic): an **electricity** network and a **water and sewage** network, see Phase F.
- [x] Menus: five save slots (see Phase G), settings screen.

## Phase F: infrastructure and services (decided by the product owner, 2026-11-26)

- [x] River on every new map (roads cannot cross it or run along its banks; water tower and sewage outlet must stand within 85 m of it).
- [x] Power plant (on a free lot area beside a road); water tower and sewage outlet (always available) stand anywhere on the river bank, within 85 m of it, no road needed.
- [x] The highway to the outside world is never closed by pipes (they pass under it).
- [x] Cables: laid along a whole road; the road is closed for 3 days while crews work (orange on the map); drawn yellow on the road.
- [x] Water pipes: drawn freely across the land (click, click, carries on until Esc/right-click), blue lines. Only roads a pipe runs under are closed (3 days). Pipes that cross or touch are joined, ends snap onto other pipes. Bulldozer digs a pipe up. A cable laid on a road already closed for roadworks only extends the closure to 3 days from now.
- [x] Services: a building is served when its road has a power cable connected (through junctions) to a power plant, and a pipe network joined to a water tower and a sewage outlet runs under or within 8 m of its road.
- [x] Once the first milestone (100 residents) is passed, new buildings only grow on served roads and unserved buildings earn nothing (the Inspect panel and the advice line say what is missing).
- [x] Milestone rewards replace the money bonus: 100 hospital, 1,000 police station, 5,000 fire station and dense residential zone, 10,000 school.
- [x] Service vehicles in the traffic: ambulances, police cars, school buses; fire trucks race to fires.
- [x] Fire as a random event: with a fire station the fire is put out, without one the building burns down.
- [x] Dense residential zone (apartment blocks and high-rises).
- [x] Decided 2026-11-27: hospitals and schools have an effect. One hospital looks after 3,000 residents and adds up to 0.15 to the wish to move in (faster growth); one school covers 4,000 residents and up to 20% more residents are able to work (more jobs filled). Coverage is the share of residents the city's buildings can look after. Police and fire stations keep their vehicles and fire fighting.
- [x] Decided 2026-11-27: everything the player pays money for gives half its price back when demolished: roads, power cables (with their road), water pipes (bulldozer), civic buildings (also when a road upgrade or a new road demolishes them). Buildings that burn down give nothing.
- Old saves: a save made before this phase that already has 100+ residents will switch to "services required" at once and its buildings will sit idle until cables and pipes are laid. Saves made while pipes were still tied to roads lose those pipes.

## UI clean-up (2026-11-27)

- [x] Top right: the placeholder weather and temperature widget and the notifications button removed; the session panel no longer gets squeezed. The settings button there now opens the settings screen.
- [x] Left: the placeholder panel keeps only the overview map button (layers, statistics and policies removed). The button shows and hides the minimap in the bottom left corner.
- [x] Bottom toolbar: the greyed-out Transit, Parks and Terrain placeholders stay, to show that features are still in progress.

## Usability additions (2026-11-28)

- [x] Saving into a used slot asks for confirmation (shows the city it holds) before overwriting.
- [x] Hover tooltips on toolbar buttons, metrics, chips, zone options and facilities.
- [x] Notification log: a bell button (with unread badge) opens a log of the latest messages with day numbers; messages fade from the top banner but stay in the log. Not tested in the engine yet (compile-checked only).

- [x] Upgrading a road now takes 4 days: you pay and buildings in the way go at once, the road is closed (orange) meanwhile and changes type when it reopens. Anything that grew back in the way is cleared at that moment. Saved with the game; a road cannot be upgraded twice at once.

## Phase G: menus (save slots and settings)

- [x] Five save slots. Main menu: Continue (the most recently saved slot), Load game (slot list, minus button deletes after a second click), New city, Settings, Quit. Pause menu: Save (to the city's slot), Save to another slot, Settings, Main menu; the toolbar save button saves straight to the city's slot, or opens the slot list for a new city. An old single-slot save appears in slot 1.
- [x] Settings (kept per user, apply at once): edge scrolling on/off, camera speed 50-200%, interface size 80-150%, reset to defaults.
- Not tested in the engine yet: the menus are UI built in code and have only been compile-checked.

## Quick-fix batch (branch feature/sprint-6-e, 2026-12-02/03)

- [x] Roads: curved roads auto-connect between two existing roads (or a road and a highway): pick the end and the curve is worked out so it leaves both squarely; hold Ctrl for a manual bend. Closed roads cannot be demolished.
- [x] Outside highway: runs off the map and can only be joined from one end (the map side).
- [x] Bridges: a road can cross the river in a single span (max 140 m), costs an extra $120 per metre over water, has railings, and no plots are made over water.
- [x] Power cables are free-form like pipes (separate network, joined only to cables). Old saves: the "has power" flag of roads becomes cables laid every 40 m along them.
- [x] Missing power / water / sewage shows as small icons over the building (like Skylines), only for nearby buildings (max 70).
- [x] Game speed levels are now 1x, 3x and 8x.
- [x] Job trips reach further (work 5 km, shopping 3 km, goods 9 km). Job numbers per building size rebalanced (factories more workers, shops fewer). Small houses hold 1-2 homes, so residents drop to about 3-6 per house; old saves keep their existing buildings, but resized buildings only appear in new places.
- [x] (2026-12-03, after a first test) Service icons are now real objects in the world above each building, turned to face the camera, instead of HUD overlays (those lagged and looked wrong when rotating). Curved auto-connect also works between two parallel roads (it leaves the first road squarely and bends to the second); it only applies when both ends are on existing roads, otherwise the manual bend stays.
- [x] Esc closes an open panel or the notification list before it opens the pause menu.
- [x] Cars are about 0.2 longer/wider. Real car models fitted by length.
- [x] Traffic: trips start and end beside real homes, shops and workplaces (work: home to job, shopping: home to shop, goods: factory to shop); arrived cars park at the kerb for 20-60 s instead of vanishing; traffic follows a daily rhythm (quiet at night, peaks about 7-9 and 17-19).
- [x] Building info shows a rough estimate of residents/jobs and weekly tax when a building is idle or just built.
- [x] Price balancing (decided 2026-12-03): power and water infrastructure costs halved (cables $5/m, pipes $7/m, power plant $7,500, water tower $3,000, sewage outlet $2,500) so the player can't get stuck unable to afford services. Other prices unchanged for now.
- Decided 2026-12-03: the zoom-out road bug is treated as a known quirk and ignored unless a tester sends details.
- Nothing here has been run in the engine yet (compile + 208 unit tests only).

## Second UX evaluation + sound (branch feature/sprint-6-e, 2026-12-07)

Source: UX_2 (Mohamed Gamal, 01.12.2026). Decisions: item 1 (building in rows behind the first) is a user mistake, buildings can use all four rows, no change; item 5 (factory placement) ignored, only the required services restrict; item 7 kept small.

- [x] 2/4 Time: a "slower" arrow next to pause/play/faster. The clock shows PAUSED or the speed (3x, 8x) beside the time, and the speed button shows the real multiplier (it used to show the level number).
- [x] 3 City overview: new button on the left (chart icon): population, residential buildings and housing, working age / employed / unemployed, jobs filled and empty, shops and goods, treasury, weekly income / upkeep / net, and the next advice. Esc closes it.
- [x] 6 Why can't I build: choosing a zone tool shows a zone card with the demand and, when demand is almost zero, the reason ("no new homes: 40 residents have no job yet, zone commercial or industrial first").
- [x] 7 Zone card (same card): lists every building the zone grows with its size in plots, residents or jobs, rough tax per week, what it needs (power, water, sewage, road). Zoning stays free and buildings still grow by themselves.
- [x] 8 Clicking a building (no tool, or Inspect) opens its details with Demolish and Close buttons. Esc closes it.
- [x] 9 Milestone celebration: a big dialog that pauses time, shows the milestone, what it unlocks (with the descriptions) and the next goal. Several in a row queue up.
- [x] 10/11 New city shows a welcome dialog (goal, how a city grows, key controls) and time stands still until it is closed. The milestone bar remains the visible goal.
- [x] 12 Undo no longer resets tool settings (brush size, road type and mode, upgrade type, facility, cable kind, fill mode).
- [x] Sound (files in Resources/SOUNDS): main menu music; a radio (off by default, button on the left, right-click it for the next of the two tracks); a cue when you click a built industrial building (factory sound) or a built school (school sound), and when a road is laid (road works). New "Sound volume" setting. Clips are looked up by folder, so files can be swapped without code changes.
- Sound metas are committed. Large radio WAVs (11 MB) are loaded fully, switch them to "Streaming" in the import settings if memory matters.
- Not tested in the engine yet (compile + 213 unit tests only).

- [x] (2026-12-07) Ground: no grid lines, grass a bit darker. Builds: Urban Genesis > Build menu makes a desktop .exe with all assets and a web build with box models and all the music (see Builds.md). Not run yet.

## Still open

- Wishlist, for later consultation: should building a new road that creates an intersection (splitting an existing road) close that road for a few days? Not decided; ask the team before building it.
- Roads cannot be built when zoomed out (Phase A, needs details from the tester).
- Out of scope for the course: pollution indicator, happiness.
- Day/night cycle, sound and music, real models and textures: waiting for a way to hand over asset files (Git LFS setup postponed).
- Phase F design questions above (service effects, refund for civic buildings).
