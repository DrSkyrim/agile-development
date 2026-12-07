# Building the game

Both builds come from the Unity menu **Urban Genesis > Build** (Unity must have the module installed: Windows Build Support, WebGL Build Support, in Unity Hub > Installs > Add modules). Output goes to `Urban Genesis/Builds/` (not committed).

| Menu item | What you get |
|---|---|
| Windows desktop (.exe, all assets) | `Builds/Windows/UrbanGenesis.exe` with real models, textures, sounds and the radio. Zip the whole `Windows` folder (the .exe needs the files next to it) to send it. |
| Web (WebGL, box models) | `Builds/Web/` with the plain box buildings and cars; menu music, radio and sound effects stay in. Upload the folder to any web host (itch.io: zip it with `index.html` at the top). Uses Gzip compression with the decompression fallback so it works on hosts that do not set special headers. |

How the web build stays small: before building, the menu item moves `Resources/OBJECTS` (the 3D models) to `Assets/_ExcludedFromWebBuild`, builds, and moves them back. The game draws box models whenever a model is missing. If Unity crashes in the middle, use **Urban Genesis > Build > Restore assets moved for a web build** (it also runs by itself when the editor opens) and do not commit while `_ExcludedFromWebBuild` exists.

From a command line: `Unity -batchmode -quit -projectPath "Urban Genesis" -executeMethod UrbanGenesis.EditorTools.BuildTools.BuildWindows` (or `BuildWeb`).

Web differences: no Quit button, saves go to the browser's storage (clearing site data deletes them).
