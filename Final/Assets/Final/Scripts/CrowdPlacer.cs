using System.Collections.Generic;
using UnityEngine;

// Fills the club floor with a crowd facing the DJ stage: staggered rows, small random turn/scale/offset,
// and a clear aisle down the middle for the walker. Each spot uses one of `crowdPrefabs` (cycled), or a neutral
// placeholder figure while no prefab is assigned. Rebuild from the component's context menu.
[ExecuteAlways]
public class CrowdPlacer : MonoBehaviour
{
    public GameObject[] crowdPrefabs;
    [Tooltip("Placed once each, spread evenly around the front ring (rings layout). The other spots use crowdPrefabs.")]
    public GameObject[] featuredPrefabs;
    public GameObject placeholder;
    public Transform faceTarget;                 // the DJ
    [System.Serializable] public struct Pair { public GameObject a, b; }
    [Tooltip("Friends that always stand side by side (placed first, at random spots).")]
    public Pair[] pairs;
    public enum Layout { Rows, Rings, Scatter }
    public Layout layout = Layout.Scatter;
    [Header("Scatter (random spots between the inner and outer radius, at least minGap apart)")]
    [Range(0, 120)] public int scatterCount = 27;
    public float minGap = 1.25f;
    [Header("Rings (DJ in the middle)")]
    [Range(1, 8)] public int rings = 3;
    public float firstRadius = 3.5f, ringGap = 1.45f;
    [Tooltip("Direction of the walking gap through the rings (toward the entrance).")]
    public Vector3 aisleDirection = Vector3.back;
    [Range(0f, 60f)] public float aisleHalfAngle = 16f;
    [Header("Rows")]
    [Range(1, 10)] public int rows = 6;
    [Range(2, 20)] public int perRow = 11;
    public float spacing = 1.6f, rowSpacing = 1.3f;   // ~1 m between figures so the walker fits through
    public float aisleHalfWidth = 0.75f;
    public float scaleJitter = 0f, turnJitter = 18f, posJitter = 0.15f;
    public int seed = 3;
    public bool addColliders = true;

    [ContextMenu("Rebuild crowd")]
    public void Rebuild()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble() * 2f - 1f;
        int k = 0;
        if (layout == Layout.Scatter) { Scatter(R); return; }
        if (layout == Layout.Rings)
        {
            Vector3 aisle = new Vector3(aisleDirection.x, 0f, aisleDirection.z).normalized;
            for (int ring = 0; ring < rings; ring++)
            {
                float radius = firstRadius + ring * ringGap;
                int n = Mathf.Max(6, Mathf.FloorToInt(2f * Mathf.PI * radius / spacing));
                float offset = (ring % 2) * 0.5f / n * Mathf.PI * 2f;          // stagger neighbouring rings
                var spots = new System.Collections.Generic.List<(Vector3 local, int i)>();
                for (int i = 0; i < n; i++)
                {
                    float a = offset + i / (float)n * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    if (Vector3.Angle(dir, aisle) < aisleHalfAngle) continue;     // walking gap toward the entrance
                    spots.Add((dir * (radius + R() * posJitter) + new Vector3(R(), 0f, R()) * posJitter * 0.5f, i));
                }
                int featured = ring == 0 && featuredPrefabs != null ? featuredPrefabs.Length : 0;
                float step = featured > 0 ? spots.Count / (float)featured : 0f;
                int next = 0;
                for (int s = 0; s < spots.Count; s++)
                {
                    GameObject special = null;
                    if (next < featured && s >= Mathf.RoundToInt(next * step + step * 0.5f)) special = featuredPrefabs[next++];
                    if (special) Place(spots[s].local, ring, spots[s].i, k, R, special);
                    else Place(spots[s].local, ring, spots[s].i, k++, R);
                }
            }
            return;
        }
        for (int r = 0; r < rows; r++)
        {
            float z = -r * rowSpacing;
            float stagger = (r % 2) * spacing * 0.5f;
            for (int i = 0; i < perRow; i++)
            {
                float x = (i - (perRow - 1) * 0.5f) * spacing + stagger;
                if (Mathf.Abs(x) < aisleHalfWidth) continue;          // walking aisle
                var local = new Vector3(x + R() * posJitter, 0f, z + R() * posJitter);
                Place(local, r, i, k, R);
                k++;
            }
        }
    }

    // random layout: pairs first (side by side), then the featured friends in the inner part, then mobs everywhere,
    // every spot at least minGap from the others and outside the walking aisle
    void Scatter(System.Func<float> R)
    {
        Vector3 aisle = new Vector3(aisleDirection.x, 0f, aisleDirection.z).normalized;
        float r0 = firstRadius, r1 = firstRadius + (rings - 1) * ringGap + 0.3f;
        var taken = new System.Collections.Generic.List<Vector3>();
        bool Free(Vector3 p, float gap)
        {
            if (Vector3.Angle(new Vector3(p.x, 0f, p.z), aisle) < aisleHalfAngle) return false;
            float r = new Vector2(p.x, p.z).magnitude;
            if (r < r0 - 0.05f || r > r1 + 0.05f) return false;
            foreach (var q in taken) if ((q - p).sqrMagnitude < gap * gap) return false;
            return true;
        }
        Vector3 Spot(float inner)                                       // inner: share of the band to use (from r0)
        {
            float rr = Mathf.Sqrt(Mathf.Lerp(r0 * r0, Mathf.Pow(Mathf.Lerp(r0, r1, inner), 2f), (R() + 1f) * 0.5f));
            float a = (R() + 1f) * Mathf.PI;
            return new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr);
        }
        int n = 0, k = 0;
        if (pairs != null)
            foreach (var pr in pairs)
                for (int t = 0; t < 400; t++)
                {
                    var p = Spot(0.6f);
                    var side = Vector3.Cross(Vector3.up, p.normalized) * (minGap * 0.4f);   // shoulder to shoulder
                    Vector3 pa = p - side, pb = p + side;
                    if (!Free(pa, minGap) || !Free(pb, minGap)) continue;
                    taken.Add(pa); taken.Add(pb);
                    if (pr.a) Place(pa, 0, n++, k, R, pr.a);
                    if (pr.b) Place(pb, 0, n++, k, R, pr.b);
                    break;
                }
        if (featuredPrefabs != null)
            foreach (var f in featuredPrefabs)
                for (int t = 0; t < 400; t++)
                {
                    var p = Spot(0.6f);
                    if (!Free(p, minGap)) continue;
                    taken.Add(p); Place(p, 0, n++, k, R, f); break;
                }
        for (int t = 0, placed = 0; placed < scatterCount && t < scatterCount * 60; t++)
        {
            var p = Spot(1f);
            if (!Free(p, minGap)) continue;
            taken.Add(p); Place(p, 1, n++, k++, R); placed++;
        }
    }

    void Place(Vector3 local, int row, int index, int k, System.Func<float> R, GameObject special = null)
    {
        GameObject prefab = special ? special
            : crowdPrefabs != null && crowdPrefabs.Length > 0 && crowdPrefabs[k % crowdPrefabs.Length]
            ? crowdPrefabs[k % crowdPrefabs.Length] : placeholder;
        if (!prefab) return;
        var go = Instantiate(prefab, transform);
        go.name = $"Crowd_{row}_{index}";
        go.transform.localPosition = local;
        Vector3 world = transform.TransformPoint(local);
        Vector3 look = faceTarget ? faceTarget.position - world : -local;
        look.y = 0f;
        go.transform.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : transform.forward) * Quaternion.Euler(0f, R() * turnJitter, 0f);
        go.transform.localScale = prefab.transform.localScale * (1f + R() * scaleJitter);
        if (addColliders && !go.GetComponentInChildren<Collider>())
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.5f, 0f); cap.radius = 0.28f; cap.height = 1f;
        }
    }
}
