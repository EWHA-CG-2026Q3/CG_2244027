using UnityEditor;
using UnityEngine;

// Materials brought over from the Built-in-pipeline Mid project show pink in URP.
// Select materials, prefabs or folders in the Project window and run
// "Final > Convert selected materials to FeltPlush": every material found is switched to Final/FeltPlush,
// keeping its colour and main texture (_Color / _MainTex, which FeltPlush also reads). Undo works.
public static class FinalMaterialTools
{
    [MenuItem("Final/Convert selected materials to FeltPlush")]
    static void Convert()
    {
        var felt = Shader.Find("Final/FeltPlush");
        if (!felt) { Debug.LogError("Final/FeltPlush shader not found."); return; }
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", SelectedFolders()))
            n += ConvertOne(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)), felt);
        foreach (var obj in Selection.objects)
        {
            if (obj is Material m) n += ConvertOne(m, felt);
            if (obj is GameObject go)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    foreach (var sm in r.sharedMaterials) n += ConvertOne(sm, felt);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Final] Converted {n} material(s) to Final/FeltPlush.");
    }

    static string[] SelectedFolders()
    {
        var list = new System.Collections.Generic.List<string>();
        foreach (var obj in Selection.objects)
        {
            string p = AssetDatabase.GetAssetPath(obj);
            if (AssetDatabase.IsValidFolder(p)) list.Add(p);
        }
        return list.Count > 0 ? list.ToArray() : new[] { "Assets/__none__" };
    }

    public static int ConvertOne(Material m, Shader felt)
    {
        if (!m || m.shader == felt || !AssetDatabase.Contains(m)) return 0;
        if (m.shader && m.shader.name.StartsWith("Universal Render Pipeline")) return 0;   // already URP
        Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        Texture t = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        bool fur = m.shader && m.shader.name.Contains("PlushFiber");   // vertex-coloured, double-sided fur strands
        Undo.RecordObject(m, "Convert to FeltPlush");
        m.shader = felt;
        m.SetFloat("_UseVertexColor", fur ? 1f : 0f);
        m.SetFloat("_Cull", fur ? 0f : 2f);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
        // FeltPlush multiplies _BaseColor/_BaseMap with _Color/_MainTex, so the URP pair stays white
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(m);
        return 1;
    }
}
