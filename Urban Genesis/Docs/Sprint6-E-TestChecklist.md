# Sprint 6 E: test checklist (feature/sprint-6-e)

Tick each item in the engine. Start a NEW city for the housing and job checks (old saves keep their old buildings).

## Roads
- [ ] Select a curved road, click the end of one road, then a point on another road: a curve appears that joins both squarely and builds with one more click. Ctrl gives the old manual bend.
- [ ] The outside highway starts off the map. You cannot join it from the outer end; the map-side end can be joined.
- [ ] A road over the river: preview shows "Bridge: N m", the cost is higher (+$120/m), railings appear. Over 140 m is refused. No building plots appear over water.
- [ ] A closed (upgrading) road cannot be demolished: message shown.

## Utilities
- [ ] Power cables can be drawn free-form (like pipes), only join cables, power buildings along them.
- [ ] A building without power / water / sewage shows a small icon above it; the icons disappear when zoomed far out.
- [ ] Load an old save with powered roads: cables appear along them.

## Gameplay
- [ ] Game speed buttons give clearly faster time (1x/3x/8x).
- [ ] Residents per small house are low (about 3-6), blocks and high-rises are big. Houses take 2x2 or 3x3 plots.
- [ ] Workers are found within a longer distance; factories have plenty of jobs, shops fewer.
- [ ] Esc closes the open panel or notification list first.
- [ ] Inspecting an idle / new building shows a rough estimate.

## Traffic
- [ ] Cars stop beside buildings (not random road spots) and stay parked for a bit before disappearing.
- [ ] Quiet at night, busy about 7-9 and 17-19 (watch with the 8x speed).
- [ ] Cars look a bit bigger and use the real models.

## Second UX evaluation items
- [ ] New city: welcome dialog, time stands still until "Start building".
- [ ] Slower arrow works; clock says PAUSED when paused and 3x / 8x when fast; speed button shows 1x / 3x / 8x.
- [ ] Overview button (left): numbers look right and update; Esc closes it.
- [ ] Pick each zone tool: the zone card lists buildings, sizes, people/jobs, tax. With no jobs, the residential card explains why nothing grows.
- [ ] Click a building with no tool: details panel with Demolish and Close; Demolish removes it (undo brings it back); Esc closes.
- [ ] Reach 100 residents: milestone dialog pauses time, lists the hospital, Continue resumes at the old speed.
- [ ] Change the brush size, then press Ctrl+Z: the brush size stays.
- [ ] Main menu music plays; stops when a city starts. Radio is off in every new session; the radio button turns it on, right-click skips to the other track.
- [ ] Clicking a built industrial building or a built school plays its sound for a few seconds; laying a road plays the road works. Settings > Sound volume changes loudness (0% = silent).
