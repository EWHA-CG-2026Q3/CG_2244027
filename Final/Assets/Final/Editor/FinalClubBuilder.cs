using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PBMath = UnityEngine.ProBuilder.Math;

// Builds Assets/Final/Scenes/Final_AcornClub.unity: the acorn cave club.
// Characters are NOT created here: DJBooth.djPrefab and CrowdPlacer.crowdPrefabs are left for the user's own prefabs;
// until then the crowd uses a neutral placeholder figure.
public static class FinalClubBuilder
{
    const string F = "Assets/Final/";
    const string ScenePath = F + "Scenes/Final_AcornClub.unity";

    [MenuItem("Final/Build Acorn Club scene")]
    public static void Build()
    {
        EnsureDecalFeature();
        var textures = MakeStoneTextures();
        var mats = MakeMaterials(textures);
        var hatPrefab = MakeAcornPrefab("Final_AcornCap", AcornParts.Part.Cap, mats.cap, 0.5f);
        var nutPrefab = MakeAcornPrefab("Final_AcornNut", AcornParts.Part.Nut, mats.nut, 0.5f);
        var placeholder = MakePlaceholder(mats.placeholder);
        var profile = MakeProfile();

        // keep the user's character slots across rebuilds (the scene itself is regenerated)
        GameObject keptDj = null; GameObject[] keptCrowd = null, keptFeatured = null; CrowdPlacer.Pair[] keptPairs = null; Vector3? keptHands = null;
        if (System.IO.File.Exists(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var oldDj = Object.FindFirstObjectByType<DJBooth>(); if (oldDj) { keptDj = oldDj.djPrefab; if (keptDj) keptHands = oldDj.handsCentre; }
            var oldCrowd = Object.FindFirstObjectByType<CrowdPlacer>(); if (oldCrowd) { keptCrowd = oldCrowd.crowdPrefabs; keptFeatured = oldCrowd.featuredPrefabs; keptPairs = oldCrowd.pairs; }
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- environment ---
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color(0.17f, 0.14f, 0.21f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.1f, 0.16f);     // dark club; the moving lights carry the scene

        var rocks = new GameObject("Cave_Rocks").AddComponent<RockScatter>();
        rocks.rockMaterial = mats.boulder;
        rocks.Rebuild();
        var cave = new GameObject("Cave", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(CaveSurface));
        cave.GetComponent<MeshRenderer>().sharedMaterial = mats.rock;
        cave.GetComponent<CaveSurface>().holeHalfAngle = 10f;      // doorway hole in the back wall, behind the door wall
        cave.GetComponent<CaveSurface>().Build();
        var drips = new GameObject("Cave_Stalactites").AddComponent<StalactiteField>();
        drips.cave = cave.GetComponent<CaveSurface>(); drips.material = mats.boulder;
        drips.Rebuild();

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Cave_Floor";
        floor.transform.localScale = new Vector3(20f, 0.05f, 20f);
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        floor.GetComponent<Renderer>().sharedMaterial = mats.floor;
        Object.DestroyImmediate(floor.GetComponent<CapsuleCollider>());
        var fc = floor.AddComponent<BoxCollider>(); fc.size = new Vector3(1f, 2f, 1f); fc.center = new Vector3(0f, -0.5f, 0f);

        // --- stage + booth + acorn ---
        var stage = new GameObject("DJ_Stage", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(TieredStage));
        stage.transform.position = Vector3.zero;                    // DJ in the middle of the cave
        stage.GetComponent<MeshRenderer>().sharedMaterial = mats.stage;
        var tiered = stage.GetComponent<TieredStage>(); tiered.Build();
        float stageTop = tiered.TopHeight;

        var booth = MakeBooth(mats.booth);
        booth.transform.SetPositionAndRotation(new Vector3(0f, stageTop, 0.2f), Quaternion.Euler(0f, 180f, 0f));   // at the DJ, facing the crowd (-z)

        var stand = new GameObject("DJ_StandPoint").transform;
        stand.position = new Vector3(0f, stageTop, 0.2f);
        stand.rotation = Quaternion.Euler(0f, 180f, 0f);            // faces the crowd (-z)
        var acorn = ((GameObject)PrefabUtility.InstantiatePrefab(nutPrefab)).transform;
        acorn.name = "DJ_Acorn";
        acorn.localScale = Vector3.one * 0.5f;

        var musicGo = new GameObject("Club_Music", typeof(AudioSource), typeof(ClubMusic));
        musicGo.transform.position = stand.position;
        var music = musicGo.GetComponent<ClubMusic>();
        // background song (user-provided, Assets/ThirdParty/Music): 128 BPM, first beat at 0.10 s
        music.track = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/Music/AcornClub_HouseClub.mp3");
        if (music.track) { music.bpm = 128f; music.beatOffset = 0.1f; }
        music.playOnStart = false;                                   // the music starts when the door is opened

        // --- player ---
        var walker = new GameObject("SceneWalker");
        var entrance = new GameObject("Cave_Entrance").AddComponent<CaveEntrance>();
        walker.transform.position = entrance.PlayerStart;            // outside the door, at the far end of the tunnel
        var cc = walker.AddComponent<CharacterController>(); cc.radius = 0.3f; cc.height = 1.6f; cc.center = new Vector3(0f, -0.2f, 0f);
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(walker.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; cam.fieldOfView = 62f;
        camGo.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        var sw = walker.AddComponent<SceneWalker>(); sw.cameraTransform = camGo.transform; sw.moveSpeed = 1.6f;

        // entrance tunnel + door (click to open: door swings in, music starts, muffled until you walk in)
        var batten = new Material(mats.booth) { name = "Final_DoorBatten" };
        batten.SetColor("_BaseColor", new Color(0.42f, 0.27f, 0.16f));
        AssetDatabase.DeleteAsset(F + "Materials/Final_DoorBatten.mat");
        AssetDatabase.CreateAsset(batten, F + "Materials/Final_DoorBatten.mat");
        var door = entrance.Build(mats.rock, mats.floor, mats.booth, batten, mats.metal);
        door.music = music; door.player = walker.transform; door.viewCamera = cam;
        var lamp = new GameObject("Tunnel_Lamp", typeof(Light)).GetComponent<Light>();
        lamp.type = LightType.Point; lamp.color = new Color(1f, 0.72f, 0.45f); lamp.intensity = 3f; lamp.range = 6f;
        lamp.transform.position = new Vector3(-0.9f, 2.1f, entrance.frontZ - 1.3f);
        var lamp2 = new GameObject("Tunnel_Lamp_Far", typeof(Light)).GetComponent<Light>();
        lamp2.type = LightType.Point; lamp2.color = new Color(0.85f, 0.75f, 0.95f); lamp2.intensity = 1.2f; lamp2.range = 5f;
        lamp2.transform.position = new Vector3(0.6f, 2.2f, entrance.frontZ - 5f);

        var dj = booth.AddComponent<DJBooth>();
        dj.djPrefab = keptDj;
        dj.standPoint = stand; dj.acorn = acorn; dj.music = music; dj.player = walker.transform;
        dj.handsCentre = keptHands ?? new Vector3(0f, 0.55f, -0.25f);

        // --- crowd (placeholders until the user's prefabs are assigned) ---
        var crowd = new GameObject("Crowd").AddComponent<CrowdPlacer>();
        crowd.transform.position = Vector3.zero;                   // rings around the stage
        crowd.placeholder = placeholder; crowd.faceTarget = stand;
        crowd.rings = 3; crowd.firstRadius = 3.1f; crowd.ringGap = 1.6f; crowd.spacing = 1.6f;   // band 3.1–6.6 m around the DJ (stage edge ~2.8 m)
        crowd.layout = CrowdPlacer.Layout.Scatter; crowd.scatterCount = 27; crowd.minGap = 1.25f; crowd.scaleJitter = 0f;   // random, ~1 m gaps to walk between
        crowd.aisleHalfAngle = 16f;
        crowd.crowdPrefabs = keptCrowd; crowd.featuredPrefabs = keptFeatured; crowd.pairs = keptPairs;
        crowd.Rebuild();
        // costume template on the crowd root: users copy it onto their prefab (hat = acorn cap, grey body)
        var costumeNote = new GameObject("Costume_Template").AddComponent<Costume>();
        costumeNote.hatPrefab = hatPrefab; costumeNote.tintBody = true;
        costumeNote.gameObject.SetActive(false);

        // --- lights ---
        var moon = new GameObject("Cave_KeyLight", typeof(Light)).GetComponent<Light>();
        moon.type = LightType.Directional; moon.color = new Color(0.75f, 0.8f, 1f); moon.intensity = 0.35f;
        moon.transform.rotation = Quaternion.Euler(55f, -30f, 0f); moon.shadows = LightShadows.Soft;
        var warm = new GameObject("Stage_WarmLight", typeof(Light)).GetComponent<Light>();
        warm.type = LightType.Point; warm.color = new Color(1f, 0.62f, 0.3f); warm.intensity = 5f; warm.range = 7f;
        warm.transform.position = new Vector3(0f, stageTop + 2.4f, 0f);
        var beamMesh = MakeBeamMesh(32f, 9f);
        var beamMat = new Material(Shader.Find("Final/LightBeam")) { name = "Final_LightBeam" }; Save(beamMat);
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f + 0.2f;
            var pos = new Vector3(Mathf.Cos(a) * 7.0f, 4.3f, Mathf.Sin(a) * 7.0f);
            MakeLightRig($"MovingLight_{i}", pos, music, mats.metal, i * 0.8f, Color.HSVToRGB(i / 8f, 0.85f, 1f), beamMesh, beamMat);
        }

        Color[] glow = { new Color(1f, 0.45f, 0.2f), new Color(0.35f, 1f, 0.5f), new Color(0.7f, 0.4f, 1f), new Color(1f, 0.85f, 0.35f), new Color(0.3f, 0.7f, 1f) };
        for (int i = 0; i < glow.Length; i++)
        {
            float a = (0.15f + i / (float)glow.Length) * Mathf.PI * 2f;
            var g = new GameObject($"WallGlow_{i}", typeof(Light)).GetComponent<Light>();
            g.type = LightType.Point; g.color = glow[i]; g.intensity = 5f; g.range = 4.5f; g.shadows = LightShadows.None;
            g.transform.position = new Vector3(Mathf.Cos(a) * 6.0f, 1.4f, Mathf.Sin(a) * 6.0f);
        }
        // faint cold light high in the dome so the stalactites read as silhouettes in the dark
        var dome = new GameObject("Dome_Glow", typeof(Light)).GetComponent<Light>();
        dome.type = LightType.Point; dome.color = new Color(0.45f, 0.55f, 1f); dome.intensity = 6f; dome.range = 7.5f; dome.shadows = LightShadows.None;
        dome.transform.position = new Vector3(0f, 4.2f, 0f);
        var boothGlow = new GameObject("Booth_FrontGlow", typeof(Light)).GetComponent<Light>();
        boothGlow.type = LightType.Point; boothGlow.color = new Color(1f, 0.7f, 0.45f); boothGlow.intensity = 1.2f; boothGlow.range = 3f;
        boothGlow.transform.position = new Vector3(0f, stageTop + 1.1f, -1.6f);
        for (int i = 0; i < 3; i++)
        {
            var fill = new GameObject($"Cave_FillLight_{i}", typeof(Light)).GetComponent<Light>();
            fill.type = LightType.Point; fill.range = 9f; fill.intensity = 2f; fill.shadows = LightShadows.None;
            fill.color = i == 1 ? new Color(1f, 0.75f, 0.5f) : new Color(0.6f, 0.7f, 1f);
            float a = (i - 1) * 1.9f;
            fill.transform.position = new Vector3(Mathf.Sin(a) * 5f, 3.6f, -Mathf.Cos(a) * 3.5f);
        }

        // --- decal: glowing acorn-ring pattern on the floor in front of the stage ---
        var decalTex = MakeDecalTexture();
        var decalMat = new Material(Shader.Find("Shader Graphs/Decal")) { name = "Final_FloorDecal" };
        decalMat.SetTexture("Base_Map", decalTex);
        Save(decalMat);
        var decal = new GameObject("Floor_Decal_AcornRings").AddComponent<DecalProjector>();
        decal.material = decalMat;
        decal.size = new Vector3(7.6f, 7.6f, 0.6f);
        decal.transform.position = new Vector3(0f, 0.25f, 0f);
        decal.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // --- VFX: sparkle confetti falling from the cave ceiling ---
        FinalVfxBuilder.Build();
        var vfx = new GameObject("VFX_AcornSparkle").AddComponent<UnityEngine.VFX.VisualEffect>();
        vfx.visualEffectAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.VFX.VisualEffectAsset>(FinalVfxBuilder.Path_);
        vfx.transform.position = Vector3.zero;

        // --- camera path (spline) ---
        var pathGo = new GameObject("Camera_Path");
        var container = pathGo.AddComponent<UnityEngine.Splines.SplineContainer>();
        var spline = new UnityEngine.Splines.Spline();
        Vector3[] knots = {
            new Vector3(0f, 1.8f, -8.0f), new Vector3(0f, 1.7f, -4.6f), new Vector3(-4.8f, 2.4f, -2.6f),
            new Vector3(-6.0f, 3.0f, 1.8f), new Vector3(-2.2f, 3.6f, 6.0f), new Vector3(3.2f, 3.4f, 5.4f),
            new Vector3(6.0f, 2.6f, 0.4f), new Vector3(3.6f, 4.6f, -6.2f) };
        foreach (var k in knots) spline.Add(new Unity.Mathematics.float3(k.x, k.y, k.z), UnityEngine.Splines.TangentMode.AutoSmooth);
        spline.Closed = true;
        container.Spline = spline;
        var pathCamGo = new GameObject("Path Camera", typeof(Camera), typeof(UniversalAdditionalCameraData));
        var pathCam = pathCamGo.GetComponent<Camera>();
        pathCam.clearFlags = CameraClearFlags.SolidColor; pathCam.backgroundColor = RenderSettings.fogColor; pathCam.fieldOfView = 55f; pathCam.enabled = false;
        pathCamGo.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        pathCamGo.transform.position = knots[0];
        var follower = pathGo.AddComponent<SplineCameraPath>();
        follower.path = container; follower.pathCamera = pathCam; follower.walkerCamera = cam;
        follower.lookTargets = new[] { stand, crowd.transform, booth.transform, stand, crowd.transform, decal.transform, stand };

        // --- name tags (L key) ---
        Tag(cave, "[기말] ⑥ 곡면 메시: 축 둘레로 돌린 울퉁불퉁한 동굴", new Vector3(-4f, 2.2f, 4f));
        Tag(cave, "[기말] ⑤ 조명 1: 동굴 바위 따뜻한/차가운 두 색 조명", new Vector3(4f, 2.2f, 4f));
        Tag(stage, "[기말] 코드 메시: 층마다 줄어드는 DJ 무대", new Vector3(0f, 0.6f, -2.8f));
        Tag(booth.transform.Find("DJ_Seat_ProBuilder").gameObject, "[기말] ProBuilder 메시: DJ 의자", new Vector3(0f, 1.6f, 0f));
        Tag(GameObject.Find("MovingLight_0"), "[중간] ④ 변환: 무빙 라이트 Yaw/Pitch 행렬", new Vector3(0f, -0.6f, 0f));
        Tag(stand.gameObject, "[기말] ⑤ 조명 2: 펠트 인형 Half Lambert + 림", new Vector3(0f, 2.1f, 0f));
        Tag(acorn.gameObject, "[중간] ① 반복문 메시: 도토리 (회전체)", new Vector3(0f, 0.5f, 0f));
        Tag(decal.gameObject, "[기말] 심화 데칼: 도토리 고리 바닥 무늬", new Vector3(0f, 0.6f, 0f));
        Tag(vfx.gameObject, "[기말] 심화 VFX: 반짝이 꽃가루", new Vector3(0f, 3.8f, 0f));
        Tag(pathGo, "[기말] ⑥ 카메라 경로: 클럽 일주 (C 키)", new Vector3(0f, 1.9f, -7.2f));

        // --- post-processing ---
        var volume = new GameObject("Final_Volume", typeof(Volume)).GetComponent<Volume>();
        volume.isGlobal = true; volume.sharedProfile = profile;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Final club scene built: " + ScenePath);
    }

    // ---------- pieces ----------

    // open cone along +z: apex at the lamp, uv.y = 0 at the apex -> 1 at the far end
    static Mesh MakeBeamMesh(float angle, float length)
    {
        string p = F + "Meshes/Final_LightBeamCone.asset";
        AssetDatabase.DeleteAsset(p);
        const int n = 24;
        float r = Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad) * length;
        var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[n * 6];
        for (int i = 0; i <= n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            v[i * 2] = new Vector3(Mathf.Cos(a) * 0.06f, Mathf.Sin(a) * 0.06f, 0f); uv[i * 2] = new Vector2(i / (float)n, 0f);
            v[i * 2 + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, length); uv[i * 2 + 1] = new Vector2(i / (float)n, 1f);
        }
        for (int i = 0; i < n; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tri[i * 6] = a; tri[i * 6 + 1] = b; tri[i * 6 + 2] = c; tri[i * 6 + 3] = c; tri[i * 6 + 4] = b; tri[i * 6 + 5] = d;
        }
        var m = new Mesh { name = "Final_LightBeamCone", vertices = v, uv = uv, triangles = tri };
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    static void Tag(GameObject go, string label, Vector3 offset)
    {
        var t = go.AddComponent<NameTag>(); t.label = label; t.offset = offset;
    }

    static Texture2D MakeDecalTexture()
    {
        // concentric glowing rings with acorn-shaped notches, transparent between the lines
        const int N = 512;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            Vector2 p = new Vector2(x, y) / N * 2f - Vector2.one;
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
            float rings = Mathf.Max(Mathf.Exp(-Mathf.Pow((r - 0.85f) * 40f, 2f)), Mathf.Exp(-Mathf.Pow((r - 0.55f) * 50f, 2f)));
            float notches = Mathf.Exp(-Mathf.Pow((r - 0.7f) * 18f, 2f)) * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a * 8f)), 12f);
            float alpha = Mathf.Clamp01(rings + notches) * (r < 0.98f ? 1f : 0f);
            Color c = Color.Lerp(new Color(1f, 0.7f, 0.25f), new Color(0.4f, 0.85f, 1f), Mathf.Sin(a * 4f) * 0.5f + 0.5f);
            c.a = alpha;
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        string path = F + "Textures/Final_Decal_AcornRings.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void EnsureDecalFeature()
    {
        foreach (string path in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null) continue;
            var feature = data.rendererFeatures.OfType<DecalRendererFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "DecalRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
            }
            var so = new SerializedObject(feature);
            so.FindProperty("m_Settings.technique").intValue = 1;
            so.FindProperty("m_Settings.dBufferSettings.surfaceData").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            data.SetDirty(); EditorUtility.SetDirty(data);
        }
        AssetDatabase.SaveAssets();
    }

    static void MakeLightRig(string name, Vector3 pos, ClubMusic music, Material metal, float phase, Color color, Mesh beamMesh, Material beamMat)
    {
        var root = new GameObject(name).transform;
        root.position = pos;
        root.rotation = Quaternion.LookRotation(new Vector3(-pos.x, 0f, -pos.z).normalized);   // faces the stage
        var baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder); baseMesh.name = "Base";
        Object.DestroyImmediate(baseMesh.GetComponent<Collider>());
        baseMesh.transform.SetParent(root, false); baseMesh.transform.localScale = new Vector3(0.25f, 0.04f, 0.25f);
        baseMesh.GetComponent<Renderer>().sharedMaterial = metal;
        var yoke = new GameObject("Yoke").transform; yoke.SetParent(root, false);
        var head = new GameObject("Head");                      // unscaled pivot, so the light and beam keep their size
        head.transform.SetParent(yoke, false);
        var headMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder); headMesh.name = "HeadMesh";
        Object.DestroyImmediate(headMesh.GetComponent<Collider>());
        headMesh.transform.SetParent(head.transform, false); headMesh.transform.localScale = new Vector3(0.18f, 0.12f, 0.18f);
        headMesh.GetComponent<Renderer>().sharedMaterial = metal;
        var spot = new GameObject("Spot", typeof(Light)).GetComponent<Light>();
        spot.transform.SetParent(head.transform, false); spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        spot.type = LightType.Spot; spot.spotAngle = 32f; spot.range = 16f; spot.color = color; spot.shadows = LightShadows.None;
        var beam = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
        beam.transform.SetParent(spot.transform, false);
        beam.GetComponent<MeshFilter>().sharedMesh = beamMesh;
        var br = beam.GetComponent<MeshRenderer>(); br.sharedMaterial = beamMat; br.shadowCastingMode = ShadowCastingMode.Off;
        var rig = root.gameObject.AddComponent<MovingLightRig>();
        rig.beam = br;
        rig.yoke = yoke; rig.head = head.transform; rig.spot = spot; rig.music = music; rig.phase = phase; rig.colorA = color;
    }

    static GameObject MakeBooth(Material mat)
    {
        // [기말] ProBuilder 메시: DJ 의자 (the stool the DJ sits on)
        // One flat cube as the stool body; its top face is extruded up into a cushion, the cushion's top vertices are
        // pulled in so it rounds off, and the bottom face is extruded down into a short plinth that is also tapered.
        var root = new GameObject("DJ_Booth");                    // also holds the DJBooth interaction component
        float body = DJBooth.SeatHeight - 0.16f;
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.62f, body, 0.55f));
        pb.gameObject.name = "DJ_Seat_ProBuilder";
        pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Face Extreme(bool up) => pb.faces.Where(f => Mathf.Abs(PBMath.Normal(pb, f).y) > 0.9f)
            .OrderBy(f => (up ? -1f : 1f) * f.distinctIndexes.Average(i => pb.positions[i].y)).First();
        pb.Extrude(new[] { Extreme(true) }, ExtrudeMethod.FaceNormal, 0.1f);           // 1: cushion
        pb.ToMesh(); pb.Refresh();
        pb.Extrude(new[] { Extreme(false) }, ExtrudeMethod.FaceNormal, 0.06f);         // 2: plinth
        pb.ToMesh(); pb.Refresh();
        var pos = pb.positions.ToArray();
        float maxY = pos.Max(p => p.y), minY = pos.Min(p => p.y);
        for (int i = 0; i < pos.Length; i++)
        {
            if (pos[i].y > maxY - 0.01f) pos[i] = new Vector3(pos[i].x * 0.82f, pos[i].y, pos[i].z * 0.82f);   // round the cushion
            if (pos[i].y < minY + 0.01f) pos[i] = new Vector3(pos[i].x * 0.75f, pos[i].y, pos[i].z * 0.75f);   // taper the plinth
        }
        pb.positions = pos;
        pb.ToMesh(); pb.Refresh();
        var mc = pb.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
        pb.transform.SetParent(root.transform, false);
        pb.transform.localPosition = new Vector3(0f, -minY, 0f);       // bottom on the stage, top at SeatHeight
        return root;
    }

    static GameObject MakeAcornPrefab(string name, AcornParts.Part part, Material mat, float radius)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(AcornParts));
        var ap = go.GetComponent<AcornParts>(); ap.part = part; ap.radius = radius; ap.Build();
        // persist the mesh as an asset so prefab instances share it
        string meshPath = F + "Meshes/" + name + ".asset";
        AssetDatabase.DeleteAsset(meshPath);
        var mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh); mesh.name = name;
        AssetDatabase.CreateAsset(mesh, meshPath);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(ap);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, F + "Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakePlaceholder(Material mat)
    {
        // neutral slot marker: a plain capsule with a small arrow nub showing which way it faces
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Crowd_Placeholder";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(0.5f, 0.45f, 0.5f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var root = new GameObject("Crowd_Placeholder");
        go.transform.SetParent(root.transform, false); go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        var nub = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(nub.GetComponent<Collider>());
        nub.transform.SetParent(root.transform, false); nub.transform.localPosition = new Vector3(0f, 0.55f, 0.24f); nub.transform.localScale = Vector3.one * 0.08f;
        nub.GetComponent<Renderer>().sharedMaterial = mat;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, F + "Prefabs/Crowd_Placeholder.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    struct Mats { public Material rock, boulder, floor, stage, booth, metal, cap, nut, placeholder; }

    static Mats MakeMaterials((Texture2D albedo, Texture2D normal, Texture2D ao) t)
    {
        Material Lit(string n, Color c, float smooth = 0.3f, float metal = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return Save(m);
        }
        // ambientCG Rock030 (CC0, Assets/ThirdParty/ambientCG_Rock030) for the cave wall and boulders
        const string R = "Assets/ThirdParty/ambientCG_Rock030/Rock030_1K-JPG_";
        var nImp = (TextureImporter)AssetImporter.GetAtPath(R + "NormalGL.jpg");
        if (nImp && nImp.textureType != TextureImporterType.NormalMap) { nImp.textureType = TextureImporterType.NormalMap; nImp.SaveAndReimport(); }
        var aImp = (TextureImporter)AssetImporter.GetAtPath(R + "AmbientOcclusion.jpg");
        if (aImp && aImp.sRGBTexture) { aImp.sRGBTexture = false; aImp.SaveAndReimport(); }
        var rColor = AssetDatabase.LoadAssetAtPath<Texture2D>(R + "Color.jpg");
        var rNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(R + "NormalGL.jpg");
        var rAO = AssetDatabase.LoadAssetAtPath<Texture2D>(R + "AmbientOcclusion.jpg");
        var rock = new Material(Shader.Find("Final/CaveRock")) { name = "Final_CaveRock" };
        rock.SetTexture("_BaseMap", rColor); rock.SetTexture("_BumpMap", rNormal); rock.SetColor("_BaseColor", new Color(0.9f, 0.85f, 0.8f));
        Save(rock);
        var boulder = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Final_Boulder" };
        boulder.SetTexture("_BaseMap", rColor); boulder.SetTexture("_BumpMap", rNormal); boulder.SetTexture("_OcclusionMap", rAO);
        boulder.EnableKeyword("_NORMALMAP"); boulder.EnableKeyword("_OCCLUSIONMAP");
        boulder.SetColor("_BaseColor", new Color(1f, 0.97f, 0.95f)); boulder.SetFloat("_Smoothness", 0.22f);
        boulder.SetTextureScale("_BaseMap", new Vector2(0.6f, 0.6f));
        Save(boulder);
        var stage = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Final_StageStone" };
        stage.SetTexture("_BaseMap", rColor); stage.SetTexture("_BumpMap", rNormal); stage.SetTexture("_OcclusionMap", rAO);
        stage.EnableKeyword("_NORMALMAP"); stage.EnableKeyword("_OCCLUSIONMAP"); stage.SetFloat("_Smoothness", 0.25f);
        stage.SetColor("_BaseColor", new Color(1f, 0.88f, 0.76f));
        Save(stage);
        return new Mats
        {
            rock = rock, boulder = boulder, stage = stage,
            floor = Lit("Final_CaveFloor", new Color(0.36f, 0.31f, 0.28f), 0.55f),
            booth = Lit("Final_BoothWood", new Color(0.62f, 0.42f, 0.26f), 0.35f),
            metal = Lit("Final_LightMetal", new Color(0.15f, 0.15f, 0.17f), 0.7f, 0.8f),
            cap = Lit("Final_AcornCap", new Color(0.55f, 0.38f, 0.22f), 0.25f),
            nut = Lit("Final_AcornNut", new Color(0.45f, 0.24f, 0.12f), 0.55f),
            placeholder = Lit("Final_Placeholder", new Color(0.5f, 0.52f, 0.56f), 0.2f),
        };
    }

    static Material Save(Material m)
    {
        string p = F + "Materials/" + m.name + ".mat";
        AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m;
    }

    // procedural stone set: albedo, normal (from a height field) and occlusion, saved as PNGs
    static (Texture2D, Texture2D, Texture2D) MakeStoneTextures()
    {
        const int N = 256;
        var h = new float[N, N];
        for (int y = 0; y < N; y++)
        for (int x = 0; x < N; x++)
        {
            float u = x / (float)N, v = y / (float)N;
            // cobbles: distance to nearest of a few jittered cell centres (tiles seamlessly)
            float best = 9f;
            for (int cy = -1; cy <= 4; cy++)
            for (int cx = -1; cx <= 4; cx++)
            {
                float jx = Mathf.Repeat(Mathf.Sin(cx * 12.9f + cy * 78.2f) * 43758.5f, 1f), jy = Mathf.Repeat(Mathf.Sin(cx * 39.3f + cy * 11.1f) * 24634.6f, 1f);
                Vector2 c = new Vector2((cx + jx) / 4f, (cy + jy) / 4f);
                Vector2 d = new Vector2(Mathf.Repeat(u - c.x + 0.5f, 1f) - 0.5f, Mathf.Repeat(v - c.y + 0.5f, 1f) - 0.5f);
                best = Mathf.Min(best, d.magnitude);
            }
            h[x, y] = Mathf.Clamp01(1f - best * 5.5f) + Mathf.PerlinNoise(u * 24f, v * 24f) * 0.15f;
        }
        Texture2D Make(string name, System.Func<int, int, Color> f, bool linear)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false, linear);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) tex.SetPixel(x, y, f(x, y));
            tex.Apply();
            string path = F + "Textures/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (name.Contains("Normal")) imp.textureType = TextureImporterType.NormalMap;
            else imp.sRGBTexture = !linear;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        float H(int x, int y) => h[(x + N) % N, (y + N) % N];
        var albedo = Make("Final_Stone_Base", (x, y) => Color.Lerp(new Color(0.28f, 0.25f, 0.23f), new Color(0.62f, 0.57f, 0.52f), H(x, y)), false);
        var normal = Make("Final_Stone_Normal", (x, y) =>
        {
            float dx = (H(x + 1, y) - H(x - 1, y)) * 3f, dy = (H(x, y + 1) - H(x, y - 1)) * 3f;
            Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }, true);
        var ao = Make("Final_Stone_Occlusion", (x, y) => { float a = Mathf.Lerp(0.45f, 1f, H(x, y)); return new Color(a, a, a, 1f); }, true);
        return (albedo, normal, ao);
    }

    static VolumeProfile MakeProfile()
    {
        string p = F + "Final_Profile.asset";
        AssetDatabase.DeleteAsset(p);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, p);
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.45f); color.contrast.Override(18f); color.saturation.Override(12f);
        color.colorFilter.Override(new Color(1f, 0.93f, 0.97f));
        var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.38f); vig.smoothness.Override(0.5f); vig.color.Override(new Color(0.05f, 0.02f, 0.08f));
        var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(1.1f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }
}
