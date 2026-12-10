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
    [Range(1, 10)] public int rows = 6;
    [Range(2, 20)] public int perRow = 11;
    public float spacing = 0.85f, rowSpacing = 0.9f;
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
        for (int r = 0; r < rows; r++)
        {
            float z = -r * rowSpacing;
            float stagger = (r % 2) * spacing * 0.5f;
            for (int i = 0; i < perRow; i++)
            {
                float x = (i - (perRow - 1) * 0.5f) * spacing + stagger;
                if (Mathf.Abs(x) < aisleHalfWidth) continue;          // walking aisle
                var local = new Vector3(x + R() * posJitter, 0f, z + R() * posJitter);
                GameObject prefab = crowdPrefabs != null && crowdPrefabs.Length > 0 && crowdPrefabs[k % crowdPrefabs.Length]
                    ? crowdPrefabs[k % crowdPrefabs.Length] : placeholder;
                if (!prefab) continue;
                var go = Instantiate(prefab, transform);
                go.name = $"Crowd_{r}_{i}";
                go.transform.localPosition = local;
                Vector3 world = transform.TransformPoint(local);
                Vector3 look = faceTarget ? faceTarget.position - world : transform.forward;
                look.y = 0f;
                go.transform.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : transform.forward) * Quaternion.Euler(0f, R() * turnJitter, 0f);
                go.transform.localScale = prefab.transform.localScale * (1f + R() * scaleJitter);
                if (addColliders && !go.GetComponentInChildren<Collider>())
                {
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 0.5f, 0f); cap.radius = 0.28f; cap.height = 1f;
                }
                k++;
            }
        }
    }
}
