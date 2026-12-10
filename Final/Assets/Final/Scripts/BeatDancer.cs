using UnityEngine;

// Makes a character move to the music. The Mid models have no bones, so the parts (NeckPivot, Arm*, Foot*) are
// rotated or lifted about pivots worked out from their bounds at start (shoulder, top of the foot, neck).
// Every dancer differs: its own timing offset, half-time or on-beat, sway size and period, nodding or tilting the head,
// and its arm move (6 kinds) and leg move (3 kinds) change every 8 beats. Without music it only breathes slowly.
// The DJ (rubLeaf) sits still and rubs the acorn with the leaf in its +x paw.
public class BeatDancer : MonoBehaviour
{
    [Range(0f, 0.2f)] public float bounce = 0.06f;      // metres at scale 1
    [Range(0f, 20f)] public float sway = 6f;             // degrees
    [Range(0f, 30f)] public float nod = 10f;             // degrees
    [Range(0f, 90f)] public float armLift = 60f;         // degrees
    [Range(0f, 0.1f)] public float step = 0.04f;         // metres at scale 1
    [Range(0f, 40f)] public float kick = 28f;            // degrees
    public bool moveRoot = true;                         // false for the seated DJ
    [Header("DJ")]
    public bool rubLeaf = false;                         // +x arm and the "Leaf" child sweep back and forth over the acorn
    [Range(0f, 30f)] public float rubAngle = 16f;
    [Tooltip("0 = random from the position")] public int seed = 0;

    [Tooltip("How fast the parts follow their target pose (higher = snappier)")] public float smoothing = 14f;

    struct Part { public Transform t; public Vector3 pos, pivot, fwd, right, upDir, up; public Quaternion rot; public float side; public Vector4 cur; }

    static ClubMusic music;
    Part neck, leaf; Part[] arms, feet;
    Vector3 rootPos; Quaternion rootRot;
    int id; float phase, amp, tempo, swayAmt, swayBeats, idleT; bool twist, tiltHead;

    void Start()
    {
        if (!music) music = FindFirstObjectByType<ClubMusic>();
        rootPos = transform.localPosition; rootRot = transform.localRotation;
        var rnd = new System.Random(seed != 0 ? seed : Mathf.RoundToInt(transform.position.x * 97f + transform.position.z * 31f));
        float R() => (float)rnd.NextDouble();
        id = rnd.Next();
        phase = R() * 0.35f;                             // early/late by up to a third of a beat
        tempo = R() < 0.3f ? 0.5f : 1f;                  // some groove at half time
        amp = 0.65f + R() * 0.7f;
        swayAmt = sway * (0.3f + R() * 1.4f);
        swayBeats = R() < 0.5f ? 2f : 4f;
        twist = R() < 0.35f;                             // twist (yaw) instead of rocking (roll)
        tiltHead = R() < 0.35f;                          // head tilts side to side instead of nodding
        idleT = R() * 10f;

        Vector3 right = transform.right, fwd = transform.forward, up = transform.up;
        Bounds body = default; bool hasBody = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.name.StartsWith("Body")) { if (hasBody) body.Encapsulate(r.bounds); else { body = r.bounds; hasBody = true; } }
        Vector3 centre = hasBody ? body.center : transform.position;
        var arm = new System.Collections.Generic.List<Part>(); var foot = new System.Collections.Generic.List<Part>();
        Vector3 rubShoulder = centre;
        foreach (var t in GetComponentsInChildren<Transform>())
            if (t.name == "NeckPivot") neck = Make(t, t.position, 0f);
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            var b = r.bounds;
            float side = Mathf.Sign(Vector3.Dot(b.center - centre, right));
            if (r.name.StartsWith("Arm"))
            {
                Vector3 shoulder = b.center - right * side * b.extents.x * 0.6f + up * b.extents.y * 0.5f;   // top inner end
                arm.Add(Make(r.transform, shoulder, side));
                if (side > 0f) rubShoulder = shoulder;
            }
            else if (r.name.StartsWith("Foot")) foot.Add(Make(r.transform, b.center + up * b.extents.y, side));
        }
        arms = arm.ToArray(); feet = foot.ToArray();
        var lt = transform.Find("Leaf");
        if (rubLeaf && lt) leaf = Make(lt, rubShoulder, 1f);
    }

    // pivot and axes stored in the part's parent space, so the parent's scale and rotation are handled
    Part Make(Transform t, Vector3 worldPivot, float side)
    {
        var p = t.parent;
        Vector3 D(Vector3 w) => (p ? p.InverseTransformDirection(w) : w).normalized;
        return new Part
        {
            t = t, pos = t.localPosition, rot = t.localRotation, side = side,
            pivot = p ? p.InverseTransformPoint(worldPivot) : worldPivot,
            fwd = D(transform.forward), right = D(transform.right), upDir = D(transform.up),
            up = p ? p.InverseTransformVector(transform.up) : transform.up,
        };
    }

    // pitch about the character's right axis (+ = top tips forward), roll about forward (+ lifts a +x arm), yaw about up
    // eases the part toward the target pose, so beats and move changes never snap
    void Pose(ref Part p, float pitch, float roll, float yaw, float lift = 0f)
    {
        if (!p.t) return;
        float a = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        p.cur = Vector4.Lerp(p.cur, new Vector4(pitch, roll, yaw, lift), a);
        pitch = p.cur.x; roll = p.cur.y; yaw = p.cur.z; lift = p.cur.w;
        var q = Quaternion.AngleAxis(yaw, p.upDir) * Quaternion.AngleAxis(pitch, p.right) * Quaternion.AngleAxis(roll, p.fwd);
        p.t.localRotation = q * p.rot;
        p.t.localPosition = p.pivot + q * (p.pos - p.pivot) + p.up * lift;
    }

    static int Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 0x5bd1e995; return h & 0x7fffffff; } }

    void Update()
    {
        bool on = music && music.playing;
        float songBeats = on ? (float)music.Beats : (Time.time + idleT) * 0.9f;
        float beats = on ? songBeats * tempo - phase : songBeats;
        float k = on ? amp : 0.2f;
        int n = Mathf.FloorToInt(beats);
        float p = beats - n;                                   // 0 on the beat .. 1 just before the next
        float hop = Mathf.Sin(Mathf.PI * p);                   // up between beats, lands on the beat
        float dip = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * (p - 0.12f));   // smooth: head lowest just after the beat
        float s = transform.lossyScale.y;
        int h = Hash(id, Mathf.FloorToInt(songBeats / 8f));    // the move changes every 8 beats
        int armMove = on ? h % 6 : 5, legMove = on ? (h / 7) % 3 : 2;

        if (moveRoot)
        {
            float sw = swayAmt * k * Mathf.Sin(2f * Mathf.PI * beats / swayBeats);
            transform.localPosition = rootPos + Vector3.up * bounce * k * hop * s;
            transform.localRotation = rootRot * (twist ? Quaternion.Euler(0f, sw * 2f, 0f) : Quaternion.Euler(0f, 0f, sw));
        }
        if (tiltHead) Pose(ref neck, nod * 0.3f * k * dip, nod * 0.8f * k * Mathf.Sin(Mathf.PI * beats), 0f);
        else Pose(ref neck, nod * k * dip, 0f, 0f);

        float ka = on ? k : k * 0.3f;
        float rub = rubLeaf && on ? rubAngle * Mathf.Sin(2f * Mathf.PI * songBeats) : 0f;   // one stroke per beat
        for (int i = 0; i < arms.Length; i++)
        {
            ref Part a = ref arms[i];
            if (rubLeaf) { if (a.side > 0f) Pose(ref a, 0f, 0f, rub); continue; }
            bool odd = (n & 1) == 1, mine = a.side > 0f;
            float liftDeg = 0f, fwdDeg = 0f;
            switch (armMove)
            {
                case 0: liftDeg = hop; break;                                          // both up
                case 1: liftDeg = (odd != mine) ? hop : 0f; break;                     // left/right in turn
                case 2: liftDeg = ((h & 1) == 0) == mine ? hop * 1.2f : 0.15f; break;  // one arm pumping
                case 3: liftDeg = 0.45f + 0.45f * Mathf.Sin(Mathf.PI * beats + (mine ? 0f : Mathf.PI)); break;   // waving
                case 4: fwdDeg = hop; liftDeg = 0.2f; break;                           // punching forward
                default: liftDeg = 0.25f + 0.1f * hop; break;                          // loose, by the sides
            }
            Pose(ref a, -armLift * ka * fwdDeg, a.side * armLift * ka * liftDeg, 0f);
        }
        if (rubLeaf) Pose(ref leaf, 0f, 0f, rub);

        for (int i = 0; i < feet.Length; i++)
        {
            ref Part f = ref feet[i];
            bool mine = ((n & 1) == 0) == (f.side > 0f);
            switch (legMove)
            {
                case 0: Pose(ref f, 0f, 0f, 0f, mine ? step * ka * hop * s : 0f); break;                            // stepping
                case 1: Pose(ref f, mine ? -kick * ka * hop : 0f, 0f, 0f, mine ? step * 0.5f * ka * hop * s : 0f); break; // kicking
                default: Pose(ref f, 0f, 0f, 0f); break;                                                           // planted
            }
        }
    }
}
