# Build/WebGL

This folder is where the **Unity WebGL player** is written by the build script.

It is empty in this repository snapshot because the project was authored without access to the Unity
editor. Generate the build with one command before you submit:

* Editor: menu **Slot Game > 2. Build WebGL (Build/WebGL)**
* Terminal: `Unity -batchmode -quit -projectPath . -executeMethod SlotGame.EditorTools.BuildScript.BuildWebGLFromCommandLine`

Compression is disabled in the build script, so the output runs on any static host
(GitHub Pages, `python3 -m http.server`, ...). Then commit the generated files.

A fully playable browser version of the same game (a JavaScript port of the C# rules and animation
maths) lives in [`/WebPreview`](../../WebPreview/index.html).
