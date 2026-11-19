# S23 — Spline, bilinear patch, combined shader

Open this folder as a separate Unity 6.6 project. All scene assets, scripts, shaders, materials, the generated leaf texture, and the Pavilion model are in `Assets/S23`.

## Scenes

- `Assets/S23/S23_PavilionVineCanopy.unity`: final Pavilion with Spline Extrude vines, textured bilinear leaves, four double-sided bilinear canopy panels, and the combined shader on a vertex-colored orb.
- `Assets/S23/S23_VineLeafCloseup.unity`: close view of the stems and textured leaves.
- `Assets/S23/S23_CanopyUnderside.unity`: upward view confirming the canopy's back faces are visible.
- `Assets/S23/S23_ShaderComparison.unity`: left orb has three separate materials on one Mesh Renderer; right orb uses one material with a two-pass shader.

The original `Pavilion_Roof` remains in the hierarchy disabled. `Roof_Canopy_Bilinear` is its replacement. `S23_BilinearPatch.cs` generates separate front and back triangles so the canopy can be seen from both sides. The Spline Extrude components are editable on `Vine_Left_SplineExtrude` and `Vine_Right_SplineExtrude`.

The four S20 reference shaders came from the professor's course repository; `S23_ToonOutlineVertexColor.shader` combines their toon diffuse, outline, and vertex color logic. The left comparison orb shows why stacking three separate materials does not combine the fragment calculations: the later vertex-color surface is drawn over the toon result, leaving a smooth gradient. The right orb shows toon bands, vertex color, and outline in a single material slot.

## Submission files

`Submission/S23_Process_Explanation.txt` contains the four-sentence Korean description. The locally captured Game view images are in `Recordings/`:

- `S23_PavilionVineCanopy_GameView.png`
- `S23_VineLeafCloseup_GameView.png`
- `S23_CanopyUnderside_GameView.png`
- `S23_ShaderComparison_GameView.png`

The `Recordings` directory is ignored by Git and is intended for separate CyberCampus submission. In Unity, use the `S23` menu to rebuild or recapture the scenes.
