using UnityEngine;

// Generic costume for any model: puts a hat prefab (the acorn cap) on a chosen head transform
// and, optionally, tints the body renderers with one colour. Works at runtime and in the editor (context menu).
public class Costume : MonoBehaviour
{
    public GameObject hatPrefab;
    [Tooltip("Transform the hat follows (e.g. the model's head or neck). Empty = this object.")]
    public Transform headAnchor;
    public Vector3 hatOffset = new Vector3(0f, 0.25f, 0f);
    public Vector3 hatEuler;
    public float hatScale = 1f;
    public bool tintBody;
    public Color bodyColor = new Color(0.62f, 0.64f, 0.68f);
    [Tooltip("Renderers to tint. Empty = every renderer under this object except the hat.")]
    public Renderer[] bodyRenderers;

    GameObject hat;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Color_ = Shader.PropertyToID("_Color");

    void Start() => Apply();

    [ContextMenu("Apply costume")]
    public void Apply()
    {
        if (hat) { if (Application.isPlaying) Destroy(hat); else DestroyImmediate(hat); }
        Transform anchor = headAnchor ? headAnchor : transform;
        if (hatPrefab)
        {
            hat = Instantiate(hatPrefab, anchor);
            hat.name = "Costume_Hat";
            hat.transform.localPosition = hatOffset;
            hat.transform.localRotation = Quaternion.Euler(hatEuler);
            hat.transform.localScale = Vector3.one * hatScale;
        }
        if (!tintBody) return;
        var targets = bodyRenderers != null && bodyRenderers.Length > 0 ? bodyRenderers : GetComponentsInChildren<Renderer>();
        var block = new MaterialPropertyBlock();
        foreach (var r in targets)
        {
            if (hat && r.transform.IsChildOf(hat.transform)) continue;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, bodyColor);
            block.SetColor(Color_, bodyColor);
            r.SetPropertyBlock(block);
        }
    }
}
