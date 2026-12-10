// [기말] 심화 VFX: 반짝이 꽃가루(콘페티)
// Built from the VFX Graph "Simple Loop" template, with a different block set from the class dust / firefly:
// spawn on a circle under the cave ceiling, gravity ON (it drifts down), random colour between two colours,
// random rotation angle, additive sparkle, fade in / out over life. No turbulence.
// The VFX Graph editor exposes its graph model only to friend assemblies; this folder's asmdef uses one of those names.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.VFX;
using UnityEditor.VFX.Block;
using UnityEngine;
using UnityEngine.VFX;

public static class FinalVfxBuilder
{
    public const string Path_ = "Assets/Final/VFX_AcornSparkle.vfx";

    public static void Build()
    {
        string template = Path.GetFullPath("Packages/com.unity.visualeffectgraph/Editor/Templates/Simple_Loop.vfx");
        AssetDatabase.DeleteAsset(Path_);
        File.Copy(template, Path.GetFullPath(Path_), true);
        AssetDatabase.ImportAsset(Path_, ImportAssetOptions.ForceUpdate);
        var res = VisualEffectResource.GetResourceAtPath(Path_);
        var g = res.GetGraph();
        var spawn = g.children.OfType<VFXBasicSpawner>().First();
        var init = g.children.OfType<VFXBasicInitialize>().First();
        var update = g.children.OfType<VFXBasicUpdate>().First();
        var output = g.children.OfType<VFXAbstractParticleOutput>().First();

        Slot(spawn.children.OfType<VFXSpawnerConstantRate>().First(), "Rate", 45f);

        init.space = VFXSpace.Local;
        init.SetSettingValue("capacity", 400u);
        init.SetSettingValue("boundsMode", BoundsSettingMode.Manual);
        SlotOfType(init, new AABox { center = new Vector3(0f, 2.8f, 0f), size = new Vector3(10f, 6f, 10f) });
        var life = init.children.OfType<SetAttribute>().First();
        Slot(life, "A", 5f); Slot(life, "B", 8f);
        var pos = init.children.OfType<PositionShape>().First();
        pos.SetSettingValue("shape", PositionShapeBase.Type.Circle);
        pos.SetSettingValue("positionMode", PositionBase.PositionMode.Volume);
        var circle = pos.inputSlots.First(s => s.property.type == typeof(TArcCircle));
        circle.value = new TArcCircle { circle = new TCircle { transform = new UnityEditor.VFX.Transform { position = new Vector3(0f, 5.2f, 0f), angles = new Vector3(90f, 0f, 0f), scale = Vector3.one }, radius = 4.2f }, arc = Mathf.PI * 2f };
        var vel = init.children.OfType<VelocityDirection>().First();
        Slot(vel, "MinSpeed", 0.05f); Slot(vel, "MaxSpeed", 0.35f);
        var size = Add(init, "size", true); Slot(size, "A", 0.035f); Slot(size, "B", 0.07f);
        var color = Add(init, "color", true);
        SlotAt(color, 0, new Vector3(2.4f, 1.6f, 0.5f));      // warm gold (HDR)
        SlotAt(color, 1, new Vector3(0.6f, 1.4f, 2.6f));      // cool cyan (HDR)
        var angle = Add(init, "angleZ", true); Slot(angle, "A", 0f); Slot(angle, "B", 360f);

        // update: gentle gravity (template Gravity block, weaker), linear drag stays
        var grav = update.children.OfType<Gravity>().First();
        grav.inputSlots.First().value = new UnityEditor.VFX.Vector { vector = new Vector3(0f, -0.35f, 0f) };

        output.SetSettingValue("blendMode", VFXAbstractRenderedOutput.BlendMode.Additive);
        var curves = output.children.OfType<AttributeFromCurve>().ToList();
        curves.First(b => (string)b.GetSetting("attribute").value == "size").activationSlot.value = false;
        var col = curves.First(b => (string)b.GetSetting("attribute").value == "color");
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.inputSlots.First(s => s.property.type == typeof(Gradient)).value = gr;

        res.GetGraph().SetExpressionGraphDirty();
        res.WriteAssetWithSubAssets();
        AssetDatabase.ImportAsset(Path_, ImportAssetOptions.ForceUpdate);
        Debug.Log("Final VFX built: " + Path_);
    }

    static SetAttribute Add(VFXContext ctx, string attr, bool random)
    {
        var b = ScriptableObject.CreateInstance<SetAttribute>();
        b.SetSettingValue("attribute", attr);
        if (random) b.SetSettingValue("Random", RandomMode.Uniform);
        ctx.AddChild(b);
        return b;
    }
    static void Slot(VFXBlock b, string name, object v)
    {
        var s = b.inputSlots.FirstOrDefault(x => x.name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (s == null) throw new Exception($"{b.name}: no slot {name} ({string.Join(",", b.inputSlots.Select(x => x.name))})");
        s.value = v;
    }
    static void SlotAt(VFXBlock b, int i, Vector3 c)
    {
        var s = b.inputSlots[i];
        s.value = s.property.type == typeof(Vector3) ? (object)c : new Color(c.x, c.y, c.z, 1f);
    }
    static void SlotOfType<T>(VFXContext c, T v) => c.inputSlots.First(x => x.property.type == typeof(T)).value = v;
}
