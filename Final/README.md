# S23 — Spline, bilinear patch, combined shader

Open this folder as a separate Unity 6.6 project. All related assets are in `Assets/S23`. `PreviousS15/` holds the user's S15 landscape (Pavilion scene, SceneWalker) copied into this project.

## Scenes

- `Assets/S23/S23_PavilionVineCanopy.unity` — **walkable** first-person scene (S15 `SceneWalker`: click to lock the mouse, WASD/arrows to walk, Shift to run, Esc to release). Walk up the stairs onto the deck and into the pavilion.
  - Four Spline Extrude vines (`S23_Vines_Around_Existing_Pavilion`): each `SplineContainer` holds two splines that share the lower trunk and fork into a Y, extruded at a 2.4 cm radius.
  - Bilinear-patch leaves (~38 cm, petiole on the stem surface). The patch keeps the leaf PNG's 1347:2100 width:height, and the PNG's petiole→tip diagonal lies along the growth direction, so the texture is not stretched. The two empty corners are pushed to opposite sides so the bilinear surface twists into a curved blade.
  - Leaf material: URP/Lit with Base Map, Normal Map and Occlusion Map from aitextured.com (see below). A small, dim warm lantern (same tone as the S15 lamps) sits beside each vine so the leaves read at night.
  - `Roof_Canopy_Bilinear` replaces the disabled `Pavilion_Roof`: four double-sided bilinear patches rising to a peak, visible from above and from below. It reuses the original roof's own material (`Mat_S23_CanopyRoof`, a copy of the FBX `Roof` shingle material), so the pavilion keeps its S15 look.
  - The scene has its own generated lighting data (`S23_PavilionVineCanopy/LightingData.asset`) with the unchanged S15 lighting settings; the copied scene previously still pointed at S15's lighting data.
- `Assets/S23/S23_ShaderComparison.unity` — left orb: three S20 materials stacked on one Mesh Renderer; right orb: one material using the two-pass `S23_ToonOutlineVertexColor` shader.

## Leaf textures

`ThirdParty/Leaf_Course.png` is the leaf PNG from the course material (identical to the cleanpng mint-leaf download). It was uploaded to <https://aitextured.com/pbr-texture-generator/> (Normal strength 3.0, AO strength 1.0), and the returned Albedo / Normal / AO maps are in `ThirdParty/MintLeaf/` as `MintLeaf_BaseColor.png`, `MintLeaf_Normal.png` (imported as Normal map), and `MintLeaf_AO.png` (linear).

## Rebuild and verify

- `S23 > Build all scenes` regenerates the vines, leaves, canopy, materials and comparison scene (`Editor/S23SceneBuilder.cs`).
- `S23 > Rebuild + walkthrough verify + screenshots` rebuilds, then enters Play mode and walks the real CharacterController from the stepping stones, up the stairs, onto the deck and under the canopy, saving frames to `Recordings/` (each capture renders once to warm up first; URP's first frame after loading a scene comes out with a red cast) and the reached positions to `Recordings/S23_walkthrough_log.txt` (`Editor/S23WalkVerifier.cs`, `S23WalkthroughDriver.cs`).

`Recordings/` is git-ignored; its PNGs are for the CyberCampus submission.
