using System.Collections.Generic;
using UnityEngine;

// Fills the club floor with a crowd facing the DJ stage: staggered rows, small random turn/scale/offset,
// and a clear aisle down the middle for the walker. Each spot uses one of `crowdPrefabs` (cycled), or a neutral
// placeholder figure while no prefab is assigned. Rebuild from the component's context menu.
[ExecuteAlways]
public class CrowdPlacer : MonoBehaviour
{
    public GameObject[] crowdPrefabs;
    public GameObject placeholder;
    public Transform faceTarget;                 // the DJ
    public enum Layout { Rows, Rings }
    public Layout layout = Layout.Rings;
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
    public float scaleJitter = 0.08f, turnJitter = 18f, posJitter = 0.15f;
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
        if (layout == Layout.Rings)
        {
            Vector3 aisle = new Vector3(aisleDirection.x, 0f, aisleDirection.z).normalized;
            for (int ring = 0; ring < rings; ring++)
            {
                float radius = firstRadius + ring * ringGap;
                int n = Mathf.Max(6, Mathf.FloorToInt(2f * Mathf.PI * radius / spacing));
                float offset = (ring % 2) * 0.5f / n * Mathf.PI * 2f;          // stagger neighbouring rings
                for (int i = 0; i < n; i++)
                {
                    float a = offset + i / (float)n * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    if (Vector3.Angle(dir, aisle) < aisleHalfAngle) continue;     // walking gap toward the entrance
                    var local = dir * (radius + R() * posJitter) + new Vector3(R(), 0f, R()) * posJitter * 0.5f;
                    Place(local, ring, i, k++, R);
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

    void Place(Vector3 local, int row, int index, int k, System.Func<float> R)
    {
        GameObject prefab = crowdPrefabs != null && crowdPrefabs.Length > 0 && crowdPrefabs[k % crowdPrefabs.Length]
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
