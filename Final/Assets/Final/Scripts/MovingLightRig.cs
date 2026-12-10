using UnityEngine;

// [기말/중간] ④ 변환: 무빙 라이트
// Three-level hierarchy: base (on the cave wall) -> yoke (pans, Yaw) -> head (tilts, Pitch) -> spot light.
// The yoke and head local matrices are built with Matrix4x4 (rotation about y, then about x, combined with
// the head's offset), and the transforms are set from those matrices every frame.
public class MovingLightRig : MonoBehaviour
{
    public Transform yoke, head;
    public Light spot;
    public ClubMusic music;
    public float panRange = 55f, tiltRange = 30f, speed = 0.6f, phase;
    public Vector3 headOffset = new Vector3(0f, -0.25f, 0f);
    public Color colorA = new Color(0.4f, 0.8f, 1f), colorB = new Color(1f, 0.55f, 0.15f);
    public float baseIntensity = 60f;
    float pulse;

    void OnEnable() { if (music) music.OnBeat += Beat; }
    void OnDisable() { if (music) music.OnBeat -= Beat; }
    void Beat(int i) { pulse = 1f; if (spot) spot.color = (i / 4) % 2 == 0 ? colorA : colorB; }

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
        float time = Time.time * speed + phase;
        float pan = on ? Mathf.Sin(time) * panRange : 0f;
        float tilt = on ? 35f + Mathf.Sin(time * 1.7f + 0.8f) * tiltRange : 60f;
        if (yoke) Apply(yoke, Yaw(pan));
        if (head) Apply(head, Matrix4x4.Translate(headOffset) * Pitch(tilt));
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
        if (spot) spot.intensity = on ? baseIntensity * (0.55f + 0.45f * pulse) : baseIntensity * 0.4f;
    }
}
