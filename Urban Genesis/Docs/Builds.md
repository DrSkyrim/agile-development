# Building the game

Both builds come from the Unity menu **Urban Genesis > Build** (Unity must have the module installed: Windows Build Support, WebGL Build Support, in Unity Hub > Installs > Add modules). Output goes to `Urban Genesis/Builds/` (not committed).

| Menu item | What you get |
|---|---|
| Windows desktop (.exe, all assets) | `Builds/Windows/UrbanGenesis.exe` with real models, textures, sounds and the radio. Zip the whole `Windows` folder (the .exe needs the files next to it) to send it. |
| Web (WebGL, box models) | `Builds/Web/` with the plain box buildings and cars; menu music, radio and sound effects stay in. Upload the folder to any web host (itch.io: zip it with `index.html` at the top). Files are uncompressed so any host can serve them (itch.io compresses them in transit itself). |

How the web build stays small: before building, the menu item moves `Resources/OBJECTS` (the 3D models) to `Assets/_ExcludedFromWebBuild`, builds, and moves them back. The game draws box models whenever a model is missing. If Unity crashes in the middle, use **Urban Genesis > Build > Restore assets moved for a web build** (it also runs by itself when the editor opens) and do not commit while `_ExcludedFromWebBuild` exists.

From a command line: `Unity -batchmode -quit -projectPath "Urban Genesis" -executeMethod UrbanGenesis.EditorTools.BuildTools.BuildWindows` (or `BuildWeb`).

Web differences: no Quit button, saves go to the browser's storage (clearing site data deletes them).

## Running or uploading the web build

- Do NOT double-click `index.html`: browsers refuse to load the game data from a file on disk ("failed to load ... .data"). Test it through a local server, for example `python -m http.server 8000` inside `Builds/Web` and open http://localhost:8000, or just upload it.
- itch.io: zip the CONTENTS of `Builds/Web` (so `index.html` is at the top of the zip, not inside a folder), upload it, tick "This file will be played in the browser", and set the viewport to 1280x720 or larger. Tick "SharedArrayBuffer support" only if asked; it is not needed.
- Each web build empties `Builds/Web` first, so old files cannot get mixed in.

Note: the project's WebGL compression is now set to "Disabled" in Project Settings (it was Brotli, which fails with "Unable to parse Build/....framework.js.br" on a plain local server and on some hosts). If you build from Unity's own Build window instead of the Urban Genesis menu, you get the same uncompressed files, but ALL assets (the models are included, the build is much bigger). For the web version always use Urban Genesis > Build > Web.
