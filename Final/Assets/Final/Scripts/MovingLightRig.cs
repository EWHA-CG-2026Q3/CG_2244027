using UnityEngine;

// [중간] ④ 변환: 무빙 라이트
// Three-level hierarchy: base (on the cave wall) -> yoke (pans, Yaw) -> head (tilts, Pitch) -> spot light + beam.
// The yoke and head local matrices are built with Matrix4x4 (rotation about y, then the head offset combined with a
// rotation about x), and the transforms are set from those matrices every frame.
// With the music on, the heads sweep fast and every beat picks a new colour, like club moving heads.
public class MovingLightRig : MonoBehaviour
{
    public Transform yoke, head;
    public Light spot;
    public Renderer beam;
    public ClubMusic music;
    public float panRange = 55f, tiltRange = 22f, speed = 0.6f, phase;
    public Vector3 headOffset = new Vector3(0f, -0.25f, 0f);
    public Color colorA = new Color(0.4f, 0.8f, 1f);
    public float baseIntensity = 90f;
    float pulse, hue;
    Color current;
    MaterialPropertyBlock block;
    static readonly int BeamColor = Shader.PropertyToID("_BeamColor"), Intensity = Shader.PropertyToID("_Intensity");

    void OnEnable()
    {
        if (music) music.OnBeat += Beat;
        current = colorA;
        Color.RGBToHSV(colorA, out hue, out _, out _);
    }
    void OnDisable() { if (music) music.OnBeat -= Beat; }

    void Beat(int i)
    {
        pulse = 1f;
        // every beat a new saturated colour, jumping around the hue circle
        hue = Mathf.Repeat(hue + 0.23f + 0.31f * Mathf.Sin(i * 1.7f + phase), 1f);
        current = Color.HSVToRGB(hue, 0.85f, 1f);
    }

    static Matrix4x4 Yaw(float deg) => Matrix4x4.Rotate(Quaternion.Euler(0f, deg, 0f));
    static Matrix4x4 Pitch(float deg) => Matrix4x4.Rotate(Quaternion.Euler(deg, 0f, 0f));

    static void Apply(Transform t, Matrix4x4 m)
    {
        t.localPosition = m.GetColumn(3);
        t.localRotation = m.rotation;
    }

    void Update()
    {
        bool on = music == null || music.playing;
        float time = Time.time * speed * (on ? 2.2f : 0.5f) + phase;
        float pan = Mathf.Sin(time) * panRange * (on ? 1f : 0.4f);
        // negative pitch tips the beam toward the stage (the rig faces +z = the centre)
        float tilt = -(52f + Mathf.Sin(time * 1.7f + 0.8f) * tiltRange * (on ? 1f : 0.3f));
        if (yoke) Apply(yoke, Yaw(pan));
        if (head) Apply(head, Matrix4x4.Translate(headOffset) * Pitch(tilt));
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
        float level = on ? 0.6f + 0.4f * pulse : 0.15f;
        Color c = on ? current : colorA;
        if (spot) { spot.intensity = baseIntensity * level; spot.color = c; }
        if (beam)
        {
            block ??= new MaterialPropertyBlock();
            beam.GetPropertyBlock(block);
            block.SetColor(BeamColor, c);
            block.SetFloat(Intensity, on ? 1.2f + 1.2f * pulse : 0.35f);
            beam.SetPropertyBlock(block);
        }
    }
}
