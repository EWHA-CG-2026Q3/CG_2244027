// Builds S27_Dust and S27_Firefly from the VFX Graph "Simple Loop" template with the values from the S27 handout,
// then places both effects in the pavilion scene (S27_Landscape).
// The VFX Graph editor exposes its graph model only to friend assemblies; this folder's asmdef uses one of those names.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.VFX;
using UnityEditor.VFX.Block;
using UnityEngine;
using UnityEngine.VFX;

public static class S27VfxBuilder
{
    const string Root = "Assets/S27/";
    const string DustPath = Root + "S27_Dust.vfx";
    const string FireflyPath = Root + "S27_Firefly.vfx";
    static readonly string TemplatePath = Path.GetFullPath("Packages/com.unity.visualeffectgraph/Editor/Templates/Simple_Loop.vfx");

    [MenuItem("S27/Build Dust + Firefly graphs and scene")]
    public static void Build()
    {
        BuildDust();
        BuildFirefly();
        BuildScene();
        Debug.Log("S27 build done");
    }

    // ---------- S27_Dust ----------
    static void BuildDust()
    {
        AssetDatabase.DeleteAsset(DustPath);
        File.Copy(TemplatePath, Path.GetFullPath(DustPath), true);     // Create > Visual Effect Graph > Simple Loop
        AssetDatabase.ImportAsset(DustPath, ImportAssetOptions.ForceUpdate);
        var res = VisualEffectResource.GetResourceAtPath(DustPath);
        var g = res.GetGraph();
        var spawn = Ctx<VFXBasicSpawner>(g); var init = Ctx<VFXBasicInitialize>(g);
        var update = Ctx<VFXBasicUpdate>(g); var output = g.children.OfType<VFXAbstractParticleOutput>().First();

        // [Spawn] Constant Spawn Rate 20
        Slot(Block<VFXSpawnerConstantRate>(spawn), "Rate", 20f);

        // [Initialize] Local, capacity 300, manual bounds
        init.space = VFXSpace.Local;
        init.SetSettingValue("capacity", 300u);
        init.SetSettingValue("boundsMode", BoundsSettingMode.Manual);
        SlotOfType<AABox>(init, new AABox { center = new Vector3(0f, 1.5f, 0f), size = new Vector3(3.5f, 4f, 3.5f) });
        var life = init.children.OfType<SetAttribute>().First(b => (string)b.GetSetting("attribute").value == "lifetime");
        Slot(life, "A", 8f); Slot(life, "B", 12f);
        var pos = Block<PositionShape>(init);
        pos.SetSettingValue("shape", PositionShapeBase.Type.OrientedBox);
        pos.SetSettingValue("positionMode", PositionBase.PositionMode.Volume);
        SlotOfType<OrientedBox>(pos, new OrientedBox { center = new Vector3(0f, 1.5f, 0f), angles = Vector3.zero, size = new Vector3(3f, 3f, 3f) });
        var vel = Block<VelocityDirection>(init);
        Slot(vel, "MinSpeed", 0f); Slot(vel, "MaxSpeed", 0.02f);       // speed mode Random (template), direction unchanged
        var size = AddSetAttribute(init, "size", true);
        Slot(size, "A", 0.001f); Slot(size, "B", 0.01f);

        // [Update] gravity off, linear drag 0.5, + turbulence
        Disable(Block<Gravity>(update));
        var turb = ScriptableObject.CreateInstance<Turbulence>();
        update.AddChild(turb);
        SetTurbulence(turb, 0.1f, 0.5f, 1f);

        // [Output] Alpha, DefaultDot, face camera plane; size over life off; color over life white with alpha 0 / 80 / 0
        output.SetSettingValue("blendMode", VFXAbstractRenderedOutput.BlendMode.Alpha);
        var curves = output.children.OfType<AttributeFromCurve>().ToList();
        Disable(curves.First(b => (string)b.GetSetting("attribute").value == "size"));
        var colorOverLife = curves.First(b => (string)b.GetSetting("attribute").value == "color");
        SlotOfType<Gradient>(colorOverLife, WhiteGradient(new[] { 0f, 0.5f, 1f }, new[] { 0f, 80f / 255f, 0f }));

        Save(res, DustPath, "dust");
    }

    // ---------- S27_Firefly (duplicate of S27_Dust, values changed) ----------
    static void BuildFirefly()
    {
        AssetDatabase.DeleteAsset(FireflyPath);
        AssetDatabase.CopyAsset(DustPath, FireflyPath);                 // Cmd+D, renamed
        AssetDatabase.ImportAsset(FireflyPath, ImportAssetOptions.ForceUpdate);
        var res = VisualEffectResource.GetResourceAtPath(FireflyPath);
        var g = res.GetGraph();
        var spawn = Ctx<VFXBasicSpawner>(g); var init = Ctx<VFXBasicInitialize>(g);
        var update = Ctx<VFXBasicUpdate>(g); var output = g.children.OfType<VFXAbstractParticleOutput>().First();

        Slot(Block<VFXSpawnerConstantRate>(spawn), "Rate", 0.5f);
        init.SetSettingValue("capacity", 10u);
        var sets = init.children.OfType<SetAttribute>().ToList();
        var life = sets.First(b => (string)b.GetSetting("attribute").value == "lifetime");
        Slot(life, "A", 4f); Slot(life, "B", 6f);
        var size = sets.First(b => (string)b.GetSetting("attribute").value == "size");
        Slot(size, "A", 0.03f); Slot(size, "B", 0.05f);
        // Set Color: HDR (91, 191, 0) with intensity 4.7 (x 2^4.7)
        var color = AddSetAttribute(init, "color", false);
        float k = Mathf.Pow(2f, 4.7f);
        var c = new Color(91f / 255f * k, 191f / 255f * k, 0f, 1f);
        var cs = color.inputSlots.First();
        cs.value = cs.property.type == typeof(Vector3) ? (object)new Vector3(c.r, c.g, c.b) : c;

        SetTurbulence(update.children.OfType<Turbulence>().First(), 0.6f, 0.4f, 1f);

        output.SetSettingValue("blendMode", VFXAbstractRenderedOutput.BlendMode.Additive);
        var colorOverLife = output.children.OfType<AttributeFromCurve>().First(b => (string)b.GetSetting("attribute").value == "color");
        SlotOfType<Gradient>(colorOverLife, WhiteGradient(new[] { 0f, 1f / 6f, 2f / 6f, 3f / 6f, 4f / 6f, 5f / 6f, 1f }, new[] { 0f, 1f, 0f, 1f, 0f, 1f, 0f }));

        Save(res, FireflyPath, "firefly");
    }

    // ---------- scene ----------
    static void BuildScene()
    {
        // the S26 ProBuilder scene: pavilion table with last week's cup, house, pyramid, diamond and PB fire bowl
        var scene = EditorSceneManager.OpenScene("Assets/S26/S26_ProBuilder.unity");
        EditorSceneManager.SaveScene(scene, Root + "S27_Landscape.unity", false);
        scene = EditorSceneManager.OpenScene(Root + "S27_Landscape.unity");
        // on the pavilion floor right beside the cup: the 3 m spawn box (centre 1.5 m up) then wraps the table and cup
        Bounds cup = GameObject.Find("PB_Cup").GetComponent<Renderer>().bounds;
        Vector3 beside = new Vector3(cup.center.x - 0.35f, 0f, cup.center.z - 0.1f);
        float floorY = 0.86f;
        if (Physics.Raycast(beside + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore))
            floorY = hit.point.y;
        if (floorY > cup.min.y - 0.3f) floorY = 0.86f;             // hit the table, not the floor
        var centre = new Vector3(beside.x, floorY, beside.z);
        foreach (var (name, path) in new[] { ("S27_Dust", DustPath), ("S27_Firefly", FireflyPath) })
        {
            var go = new GameObject(name);
            go.transform.position = centre;
            go.AddComponent<VisualEffect>().visualEffectAsset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path);
        }
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"S27 scene (from S26_ProBuilder): effects beside the cup at {centre}, cup {cup.center}");
    }

    static Bounds Enc(Bounds a, Bounds b) { a.Encapsulate(b); return a; }

    // ---------- helpers ----------
    static T Ctx<T>(VFXGraph g) where T : VFXContext => g.children.OfType<T>().First();
    static T Block<T>(VFXContext c) where T : VFXBlock => c.children.OfType<T>().First();

    // the block's on/off toggle in the graph window is its activation slot
    static void Disable(VFXBlock b) { b.activationSlot.value = false; }

    static SetAttribute AddSetAttribute(VFXContext ctx, string attribute, bool randomUniform)
    {
        var b = ScriptableObject.CreateInstance<SetAttribute>();
        b.SetSettingValue("attribute", attribute);
        if (randomUniform) b.SetSettingValue("Random", RandomMode.Uniform);
        ctx.AddChild(b);
        return b;
    }

    static void SetTurbulence(Turbulence t, float intensity, float frequency, float drag)
    {
        Slot(t, "Intensity", intensity);
        Slot(t, "Drag", drag);
        // frequency lives in the noise sub-settings (slot name varies by version)
        var f = t.inputSlots.FirstOrDefault(s => s.name.Equals("frequency", StringComparison.OrdinalIgnoreCase));
        if (f != null) f.value = frequency;
        Debug.Log("S27 turbulence slots: " + string.Join(", ", t.inputSlots.Select(s => $"{s.name}={s.value}")));
    }

    static void Slot(VFXModel m, string name, object v)
    {
        var slots = m is VFXBlock b ? b.inputSlots : ((VFXContext)m).inputSlots;
        var s = slots.FirstOrDefault(x => x.name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (s == null) throw new Exception($"{m.name}: no slot '{name}' (has {string.Join(",", slots.Select(x => x.name))})");
        s.value = v;
    }

    static void SlotOfType<T>(VFXModel m, T v)
    {
        var slots = m is VFXBlock b ? b.inputSlots : ((VFXContext)m).inputSlots;
        var s = slots.First(x => x.property.type == typeof(T));
        s.value = v;
    }

    static Gradient WhiteGradient(float[] times, float[] alphas)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  times.Select((t, i) => new GradientAlphaKey(alphas[i], t)).ToArray());
        return g;
    }

    // lay the contexts out in columns (Spawn above Initialize | Update | Output) so the graph reads at a larger zoom
    static void Layout(VFXGraph g)
    {
        Ctx<VFXBasicSpawner>(g).position = new Vector2(0f, -260f);
        Ctx<VFXBasicInitialize>(g).position = new Vector2(0f, 0f);
        Ctx<VFXBasicUpdate>(g).position = new Vector2(430f, 0f);
        g.children.OfType<VFXAbstractParticleOutput>().First().position = new Vector2(860f, 0f);
    }

    static void Save(VisualEffectResource res, string path, string label)
    {
        Layout(res.GetGraph());
        res.GetGraph().SetExpressionGraphDirty();
        res.WriteAssetWithSubAssets();                       // what the graph window's Save does
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var asset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path);
        Debug.Log($"S27 saved {label}: {path} asset={(asset != null)}");
        // dump for verification
        foreach (var ctx in res.GetGraph().children.OfType<VFXContext>())
        foreach (var blk in ctx.children.OfType<VFXBlock>())
            Debug.Log($"S27 {label} {ctx.GetType().Name}/{blk.name} enabled={blk.enabled} " +
                      string.Join(" ", blk.inputSlots.Select(s => $"{s.name}={(s.value is Gradient ? "Gradient" : s.value)}")));
    }
}
