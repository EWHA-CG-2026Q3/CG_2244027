using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class S23_BilinearPatch : MonoBehaviour
{
    public Transform corner00;
    public Transform corner10;
    public Transform corner01;
    public Transform corner11;
    [Range(1, 24)] public int uSegments = 12;
    [Range(1, 24)] public int vSegments = 12;
    public bool doubleSided = true;
    public bool rotateTexture90;

    private Mesh mesh;

    private void OnEnable() => Rebuild();
    private void OnValidate() => Rebuild();

    public void Rebuild()
    {
        if (!corner00 || !corner10 || !corner01 || !corner11) return;
        if (!mesh)
        {
            mesh = new Mesh { name = name + "_BilinearMesh" };
            mesh.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        }

        int width = Mathf.Max(1, uSegments) + 1;
        int height = Mathf.Max(1, vSegments) + 1;
        int oneSide = width * height;
        int count = oneSide * (doubleSided ? 2 : 1);
        var vertices = new Vector3[count];
        var uv = new Vector2[count];
        var colors = new Color[count];

        for (int j = 0; j < height; j++)
        {
            float v = (float)j / (height - 1);
            for (int i = 0; i < width; i++)
            {
                float u = (float)i / (width - 1);
                Vector3 world = (1 - u) * (1 - v) * corner00.position
                              + u * (1 - v) * corner10.position
                              + (1 - u) * v * corner01.position
                              + u * v * corner11.position;
                int index = j * width + i;
                vertices[index] = transform.InverseTransformPoint(world);
                uv[index] = rotateTexture90 ? new Vector2(v, u) : new Vector2(u, v);
                colors[index] = Color.Lerp(new Color(0.12f, 0.44f, 0.34f), new Color(0.65f, 0.89f, 0.56f), v);
                if (doubleSided)
                {
                    vertices[index + oneSide] = vertices[index];
                    uv[index + oneSide] = uv[index];
                    colors[index + oneSide] = colors[index];
                }
            }
        }

        int cells = (width - 1) * (height - 1);
        var triangles = new int[cells * 6 * (doubleSided ? 2 : 1)];
        int t = 0;
        for (int j = 0; j < height - 1; j++)
        for (int i = 0; i < width - 1; i++)
        {
            int a = j * width + i, b = a + 1, c = a + width, d = c + 1;
            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            if (!doubleSided) continue;
            a += oneSide; b += oneSide; c += oneSide; d += oneSide;
            triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
            triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();   // needed so the Normal Map is read in the right tangent frame
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
