# S25 — Wave shield missions, Reflection Probe, decal puddles

Open this folder as a separate Unity 6.6 project. All assignment assets are in `Assets/S25`.

- `FromS24/` — the class wave shield (`SG_Shield.shadergraph`, `Shield.fbx`, `Trigger_OnClickPoint`, `Actor_SetImpactProperty`) from the course repository.
- `FromCourse/` — the course decal assets (`SG_Decal`, `Decal_Puddle` prefab, `Trigger_OnClickSurface`, `Trigger_OnDragSurface`, `Actor_SpawnDecal`).
- `SG_S25_Shield.shadergraph` — the class graph with the two missions:
  - Mission A: `Alpha = 1 − (1 − Opacity)(1 − Fresnel)`. With Opacity 0 the alpha equals the Fresnel term, so only the rim stays and the centre is fully transparent.
  - Mission B: the ring is multiplied by `1 − smoothstep(0, RingLifetime, Time − ImpactTime)`, so it fades out while it spreads (new property `RingLifetime`).
- `Mat_S25_Shield_Original` (class graph) and `Mat_S25_Shield_Missions` (mission graph). WaveSpeed is 0.8 so the ring can be followed across this 0.9 m shield.
- `S25_Landscape.unity` — the pavilion scene from S23 with:
  - `S25_WaveShield` beside the stepping-stone path (click it in Play mode).
  - `S25_ReflectionProbe_Deck` (Baked, box projection) over the front deck; lighting generated for this scene (`S25_Landscape/LightingData.asset`, `ReflectionProbe-0.exr`).
  - Click or drag on the deck / ground to stamp `Decal_Puddle` decals (`S25_PuddlePainter`). The puddle material is smooth and almost non-metallic so the probe reflection shows at low angles.
  - The URP renderer has the Decal Renderer Feature (DBuffer, Albedo + Normal + MAOS).

## Menus

- `S25 > Build S25 scene` rebuilds everything (`Editor/S25Builder.cs`).
- `S25 > Rebuild + capture screenshots and shield frames` enters Play mode, fires the course click/drag events through camera raycasts, saves the screenshots and the 30 fps shield frames to `Recordings/`.
- `S25 > Play shield demo for screen recording (Inspector)` plays the same shield sequence in real time with `Mat_S25_Shield_Missions` selected, so its Opacity slider is seen moving in the Inspector while you record the screen.

`Recordings/` (video, screenshots) is git-ignored and is for the CyberCampus upload. `Submission/S25_ReflectionProbe_Limit.txt` is the written answer for item 4.
