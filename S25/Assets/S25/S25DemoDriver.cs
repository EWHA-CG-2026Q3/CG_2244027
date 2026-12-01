using System.Collections;
using System.IO;
using UnityEngine;

// Verification / recording only (added at runtime by the editor S25Capture).
// Fires the course scripts' own click and drag events through camera raycasts, the same path a mouse click takes,
// and saves Game-camera frames at a fixed 30 fps for the video and the screenshots.
public class S25DemoDriver : MonoBehaviour
{
    public string outputFolder;
    public Material originalMat, missionsMat;
    public bool liveDemo;   // true: no files, real-time playback for a screen recording with the Inspector visible
    public static bool Finished;
    Camera cam;
    int frame;
    bool recording;
    public static System.Text.StringBuilder Log = new System.Text.StringBuilder();

    IEnumerator Start()
    {
        Application.runInBackground = true;
        Time.captureFramerate = liveDemo ? 0 : 30;
        var walker = FindFirstObjectByType<SceneWalker>();
        walker.enabled = false;
        cam = walker.cameraTransform.GetComponent<Camera>();
        cam.transform.SetParent(null, true);
        yield return null;

        // ---------- puddles + low-angle screenshot ----------
        if (!liveDemo) {
        Vector3[] spots = { new Vector3(-0.9f, 3f, -3.4f), new Vector3(0.1f, 3f, -2.9f), new Vector3(-0.3f, 3f, -4.2f) };
        foreach (var s in spots) ClickWorld(s);
        // drag a short stream of puddles across the deck
        for (int i = 0; i <= 6; i++) DragWorld(new Vector3(-1.6f + i * 0.35f, 3f, -2.2f - i * 0.08f), i == 6);
        yield return null;
        Shot(new Vector3(-0.35f, 1.13f, -5.6f), new Vector3(-0.35f, 1.05f, -2.2f), "S25_Puddle_LowAngle.png", 55f);
        Shot(new Vector3(-0.35f, 1.6f, -6.4f), new Vector3(-0.35f, 0.95f, -2.8f), "S25_Puddle_Overview.png", 55f);
        // the table with the glossy props, seen from the deck: what a single baked probe can't reflect correctly
        Shot(new Vector3(-0.35f, 1.12f, -4.6f), new Vector3(-0.3f, 1.4f, 1.9f), "S25_ProbeLimit.png", 50f);
        }

        // ---------- shield video (30 s) ----------
        Renderer shield = GameObject.Find("S25_WaveShield").GetComponent<Renderer>();
        Vector3 c = shield.bounds.center;
        cam.fieldOfView = 50f;
        cam.transform.position = c + new Vector3(-0.55f, 0.2f, -2.35f);
        cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position, Vector3.up);
        shield.sharedMaterial = originalMat;
        originalMat.SetFloat("_Opacity", 0.5f);
        missionsMat.SetFloat("_Opacity", 0.5f);
        recording = !liveDemo;
        if (liveDemo) { Debug.Log("S25 live demo: starts in 10 s"); yield return new WaitForSeconds(10f); }
        Vector2[] hits = { new Vector2(0.42f, 0.62f), new Vector2(0.6f, 0.42f), new Vector2(0.5f, 0.75f), new Vector2(0.36f, 0.4f) };
        // 0-9 s: original shield, three clicks
        yield return Wait(1.0f); ClickScreen(hits[0]); yield return Wait(2.6f); ClickScreen(hits[1]); yield return Wait(2.6f); ClickScreen(hits[2]); yield return Wait(2.8f);
        // 9-17 s: mission A: same graph with the new alpha, Opacity 0.5 -> 0, rim only
        shield.sharedMaterial = missionsMat; Log.AppendLine($"t={frame / 30f:F2} switch to missions material");
        yield return Wait(1.0f);
        for (int i = 0; i <= 120; i++) { missionsMat.SetFloat("_Opacity", Mathf.Lerp(0.5f, 0f, i / 120f)); yield return liveDemo ? new WaitForSeconds(1f / 30f) : null; }
        yield return Wait(3.0f);
        // 17-30 s: mission B: rings fade out while they spread
        for (int i = 0; i <= 30; i++) { missionsMat.SetFloat("_Opacity", Mathf.Lerp(0f, 0.35f, i / 30f)); yield return liveDemo ? new WaitForSeconds(1f / 30f) : null; }
        ClickScreen(hits[0]); yield return Wait(2.4f); ClickScreen(hits[1]); yield return Wait(2.4f); ClickScreen(hits[3]); yield return Wait(2.4f); ClickScreen(hits[2]); yield return Wait(2.6f);
        recording = false;
        originalMat.SetFloat("_Opacity", 0.5f); missionsMat.SetFloat("_Opacity", 0.5f);
        if (!liveDemo) File.WriteAllText(Path.Combine(outputFolder, "video_frames", "timeline.txt"), Log.ToString());
        Finished = true;
    }

    IEnumerator Wait(float seconds)
    {
        if (liveDemo) { yield return new WaitForSeconds(seconds); yield break; }
        int n = Mathf.RoundToInt(seconds * 30f); for (int i = 0; i < n; i++) yield return null;
    }

    void ClickWorld(Vector3 above)
    {
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 5f)) return;
        var t = hit.collider.GetComponent<Trigger_OnClickSurface>();
        if (t) { t.OnClick.Invoke(hit.point, hit.normal); Log.AppendLine($"puddle click on {hit.collider.name} at {hit.point}"); }
    }

    void DragWorld(Vector3 above, bool last)
    {
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 5f)) return;
        var t = hit.collider.GetComponent<Trigger_OnDragSurface>();
        if (!t) return;
        t.OnDrag.Invoke(hit.point, hit.normal);
        if (last) t.OnDragEnd.Invoke();
    }

    void ClickScreen(Vector2 viewport)
    {
        // same as Trigger_OnClickPoint: ray from the camera through the pointer, first hit must be the shield
        Ray ray = cam.ViewportPointToRay(viewport);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            var t = hit.collider.GetComponent<Trigger_OnClickPoint>();
            if (t) t.OnClick.Invoke(hit.point);
            Log.AppendLine($"t={frame / 30f:F2} click {viewport} -> {hit.collider.name}");
        }
    }

    void Shot(Vector3 pos, Vector3 look, string file, float fov)
    {
        cam.fieldOfView = fov;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        Capture(cam, Path.Combine(outputFolder, file), 1920, 1080);
    }

    // video frames: render the camera to a texture at the end of every frame while recording
    void OnEnable() { StartCoroutine(FrameLoop()); }

    IEnumerator FrameLoop()
    {
        var wait = new WaitForEndOfFrame();
        while (true)
        {
            yield return wait;
            if (!recording) continue;
            Capture(cam, Path.Combine(outputFolder, "video_frames", $"f{frame:D4}.png"), 1280, 720);
            frame++;
        }
    }

    public static void Capture(Camera camera, string path, int w, int h)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prev = camera.targetTexture;
        camera.targetTexture = rt;
        camera.aspect = (float)w / h;
        camera.Render();
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        camera.targetTexture = prev;
        camera.ResetAspect();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(tex);
    }
}
