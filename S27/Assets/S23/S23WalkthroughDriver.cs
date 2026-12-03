using System.Collections;
using System.IO;
using UnityEngine;

// Verification only: walks the S15 SceneWalker's CharacterController (real collisions and gravity)
// through the pavilion and saves Game-camera frames along the way. Added at runtime by S23WalkVerifier.
public class S23WalkthroughDriver : MonoBehaviour
{
    struct Stop
    {
        public Vector2 xz; public Vector3 look; public string shot;
        public Stop(float x, float z, Vector3 look, string shot) { xz = new Vector2(x, z); this.look = look; this.shot = shot; }
    }

    public string outputFolder;
    CharacterController controller;
    SceneWalker walker;
    Camera eye;
    float verticalSpeed;
    public static bool Finished;
    public static string Report = "";

    IEnumerator Start()
    {
        Application.runInBackground = true;
        walker = FindFirstObjectByType<SceneWalker>();
        walker.enabled = false;
        controller = walker.GetComponent<CharacterController>();
        eye = walker.cameraTransform.GetComponent<Camera>();
        yield return new WaitForSeconds(0.5f);

        var vineFront = GameObject.Find("Vine_-1_-1_SplineExtrude").GetComponent<Renderer>().bounds;
        var canopy = GameObject.Find("Roof_Canopy_Bilinear").transform;
        Bounds roof = new Bounds(canopy.GetChild(0).GetComponent<Renderer>().bounds.center, Vector3.zero);
        foreach (Renderer r in canopy.GetComponentsInChildren<Renderer>()) roof.Encapsulate(r.bounds);

        Stop[] stops =
        {
            new Stop(-0.65f, -9.0f, new Vector3(roof.center.x, 2.6f, roof.center.z - 1.5f), "S23_01_WalkApproach.png"),
            new Stop(-0.60f, -6.6f, Vector3.zero, null),
            new Stop(-0.45f, -4.2f, Vector3.zero, null),
            new Stop(-0.40f, -2.2f, Vector3.zero, null),
            new Stop(vineFront.center.x + 0.95f, vineFront.min.z - 0.55f,
                     new Vector3(vineFront.center.x, 0f, vineFront.center.z), "S23_02_VineLeaves_EyeLevel.png"),
            new Stop(roof.center.x + 0.9f, roof.center.z - 1.6f,
                     new Vector3(roof.center.x - 0.3f, roof.max.y, roof.center.z + 0.6f), "S23_03_InsideCanopyUnderside.png"),
        };

        for (int s = 0; s < stops.Length; s++)
        {
            Stop stop = stops[s];
            float started = Time.time;
            Vector3 last = walker.transform.position; float stuckSince = Time.time;
            while (true)
            {
                Vector3 pos = walker.transform.position;
                Vector3 to = new Vector3(stop.xz.x - pos.x, 0f, stop.xz.y - pos.z);
                if (to.magnitude < 0.12f) break;
                if (Time.time - started > 25f) break;
                if ((pos - last).magnitude > 0.02f) { last = pos; stuckSince = Time.time; }
                else if (Time.time - stuckSince > 3f) break;
                Vector3 dir = to.normalized;
                walker.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
                verticalSpeed += -9.8f * Time.deltaTime;
                Vector3 move = dir * Mathf.Min(walker.moveSpeed, to.magnitude / Mathf.Max(Time.deltaTime, 1e-3f));
                move.y = verticalSpeed;
                controller.Move(move * Time.deltaTime);
                yield return null;
            }
            // settle onto the floor
            for (int k = 0; k < 20; k++) { controller.Move(Vector3.down * 0.05f); yield return null; }
            Vector3 p = walker.transform.position;
            bool reached = new Vector2(stop.xz.x - p.x, stop.xz.y - p.z).magnitude < 0.2f;
            string line = $"stop {s}: target ({stop.xz.x:F2},{stop.xz.y:F2}) reached={reached} walker=({p.x:F2},{p.y:F2},{p.z:F2}) eyeY={eye.transform.position.y:F2} grounded={controller.isGrounded}";
            Report += line + "\n";
            Debug.Log("S23WALK " + line);

            if (stop.shot != null)
            {
                Vector3 look = stop.look;
                if (look.y == 0f) look.y = eye.transform.position.y - 0.05f;
                Vector3 flat = look - walker.transform.position; flat.y = 0f;
                walker.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                eye.transform.rotation = Quaternion.LookRotation(look - eye.transform.position, Vector3.up);
                yield return new WaitForSeconds(0.3f);
                yield return new WaitForEndOfFrame();
                Capture(eye, Path.Combine(outputFolder, stop.shot));
                if (stop.shot.Contains("VineLeaves"))
                {
                    // Same standing spot, narrower lens on the leaf nearest eye height: shows the PBR leaf surface.
                    Transform vineT = GameObject.Find("Vine_-1_-1_SplineExtrude").transform;
                    Renderer nearest = null; float bestDy = 99f;
                    foreach (Renderer r in vineT.GetComponentsInChildren<Renderer>())
                    {
                        if (!r.name.StartsWith("Leaf_")) continue;
                        float dy = Mathf.Abs(r.bounds.center.y - (eye.transform.position.y - 0.25f));
                        if (dy < bestDy) { bestDy = dy; nearest = r; }
                    }
                    if (nearest != null)
                    {
                        float fov = eye.fieldOfView;
                        eye.fieldOfView = 14f;
                        eye.transform.rotation = Quaternion.LookRotation(nearest.bounds.center - eye.transform.position, Vector3.up);
                        yield return new WaitForEndOfFrame();
                        Capture(eye, Path.Combine(outputFolder, "S23_02b_LeafPBR_Zoom.png"));
                        eye.fieldOfView = fov;
                    }
                }
                eye.transform.localRotation = Quaternion.identity;
            }
        }
        Finished = true;
    }

    public static void Capture(Camera camera, string path)
    {
        const int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture previous = camera.targetTexture;
        camera.targetTexture = rt;
        camera.aspect = (float)w / h;
        camera.Render();   // warm-up: URP's first frame after a scene load uses stale light/probe data (red cast)
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        camera.targetTexture = previous;
        camera.ResetAspect();
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("S23WALK saved " + path);
    }
}
