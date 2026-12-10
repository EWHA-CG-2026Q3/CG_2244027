using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Name tag for a graded object: "[구분] 항목 이름: 내가 만든 것". Press L in Play to show / hide all tags.
// (Temporary until the class S30 name-tag script is handed out; the label text format is the same.)
public class NameTag : MonoBehaviour
{
    [TextArea] public string label = "[기말] 항목: 내용";
    public Vector3 offset = new Vector3(0f, 1.2f, 0f);
    public float size = 0.05f;
    static readonly List<NameTag> all = new List<NameTag>();
    static bool visible;
    static int toggledFrame = -1;
    TextMesh text;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    void Start()
    {
        var go = new GameObject("NameTag_Label");
        go.transform.SetParent(transform, false);
        text = go.AddComponent<TextMesh>();
        text.text = label; text.characterSize = size; text.fontSize = 48; text.anchor = TextAnchor.LowerCenter;
        text.color = new Color(1f, 0.95f, 0.75f);
        go.SetActive(visible);
    }

    // used by the play check / recording to show all tags without a key press
    public static void SetAllVisible(bool on)
    {
        visible = on;
        foreach (var t in all) if (t.text) t.text.gameObject.SetActive(on);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame && toggledFrame != Time.frameCount)
        {
            toggledFrame = Time.frameCount;
            visible = !visible;
            foreach (var t in all) if (t.text) t.text.gameObject.SetActive(visible);
        }
        if (text && text.gameObject.activeSelf)
        {
            var cam = Camera.main;
            text.transform.position = transform.position + offset;
            if (cam) text.transform.rotation = cam.transform.rotation;   // billboard: same facing as the camera, so the text reads left-to-right
        }
    }
}
