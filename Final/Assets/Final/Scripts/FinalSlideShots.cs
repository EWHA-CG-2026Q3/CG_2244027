using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Screenshots for the presentation slides (added at runtime by FinalPlayCheckRunner.RunSlideShotsAndQuit), with the
// music on so the lights and dancers are in their club state. Also writes map.json: the screen position (0..1, y down)
// of each graded item in map.png and the camera path drawn as a polyline, for the numbered markers on the map slides.
public class FinalSlideShots : MonoBehaviour
{
    public string outDir;
    public static bool Done;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var walker = FindFirstObjectByType<SceneWalker>(); walker.enabled = false;
        var cam = walker.cameraTransform.GetComponent<Camera>();
        FindFirstObjectByType<CaveDoor>().Open();
        yield return new WaitForSeconds(3.2f);
        Transform stand = GameObject.Find("DJ_StandPoint").transform;

        // concept: the whole club from behind the crowd
        Shot(cam, new Vector3(-1.2f, 2.7f, -6.4f), new Vector3(0f, 1.6f, 0f), 60f, 1560, 1200, "concept.png");
        // best part: lights and dancing crowd around the DJ
        Shot(cam, new Vector3(2.6f, 1.75f, -4.6f), stand.position + Vector3.up * 0.9f, 58f, 1560, 1200, "best.png");
        // DJ close-up (spare)
        Shot(cam, stand.position + new Vector3(0.7f, 1.05f, -1.9f), stand.position + Vector3.up * 0.75f, 50f, 1560, 1200, "dj.png");

        // map: high overview, square-ish for the 4.0 x 3.7 in box
        Vector3 mapPos = new Vector3(0f, 4.4f, -6.2f), mapLook = new Vector3(0f, 0.9f, 0.8f);
        const int MW = 1300, MH = 1200; const float fov = 72f;
        Shot(cam, mapPos, mapLook, fov, MW, MH, "map.png");
        cam.transform.SetPositionAndRotation(mapPos, Quaternion.LookRotation(mapLook - mapPos));
        cam.fieldOfView = fov; cam.aspect = MW / (float)MH;

        var cave = FindFirstObjectByType<CaveSurface>();
        Vector3 Wall(float deg, float t) => cave.transform.TransformPoint(cave.SurfacePoint(deg * Mathf.Deg2Rad, t));
        Transform beam = null;
        foreach (var tr in GameObject.Find("MovingLight_2").GetComponentsInChildren<Transform>()) if (tr.name == "Beam") beam = tr;
        // a crowd plush near the front-left of the view for ⑤ 조명 2
        Vector3 plush = stand.position + Vector3.up * 1.1f; float best = 1e9f;
        foreach (Transform c in GameObject.Find("Crowd").transform)
        {
            Vector3 v = cam.WorldToViewportPoint(c.position + Vector3.up * 0.7f);
            float d = (new Vector2(v.x, v.y) - new Vector2(0.28f, 0.42f)).sqrMagnitude;
            if (v.z > 0 && d < best) { best = d; plush = c.position + Vector3.up * 0.7f; }
        }
        var path = FindFirstObjectByType<SplineCameraPath>();
        var items = new (int n, Vector3 p)[]
        {
            (1, GameObject.Find("DJ_Acorn").transform.position),
            (2, GameObject.Find("MovingLight_0").transform.position),
            (3, beam ? beam.position + beam.forward * 3.2f : GameObject.Find("MovingLight_2").transform.position),
            (4, new Vector3(0f, 0.35f, -2.3f)),
            (5, GameObject.Find("DJ_Seat_ProBuilder").transform.position + Vector3.up * 0.15f),
            (6, Wall(60f, 0.28f)),
            (7, plush),
            (8, path.path.EvaluatePosition(0.42f)),
            (9, Wall(125f, 0.55f)),
            (10, new Vector3(2.2f, 0.02f, -2.6f)),
            (12, new Vector3(-1.6f, 3.6f, 1.2f)),
        };
        var sb = new StringBuilder("{\"items\":{");
        for (int i = 0; i < items.Length; i++)
        {
            Vector3 v = cam.WorldToViewportPoint(items[i].p);
            sb.Append($"{(i > 0 ? "," : "")}\"{items[i].n}\":[{v.x:0.0000},{1f - v.y:0.0000},{v.z:0.00}]");
        }
        sb.Append("},\"path\":[");
        for (int i = 0; i <= 80; i++)
        {
            Vector3 v = cam.WorldToViewportPoint(path.path.EvaluatePosition(i / 80f));
            sb.Append($"{(i > 0 ? "," : "")}[{v.x:0.0000},{1f - v.y:0.0000},{v.z:0.00}]");
        }
        sb.Append("]}");
        File.WriteAllText(Path.Combine(outDir, "map.json"), sb.ToString());
        cam.ResetAspect();
        Debug.Log("[Slides] done " + outDir);
        Done = true;
    }

    void Shot(Camera cam, Vector3 pos, Vector3 look, float fov, int W, int H, string file)
    {
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
        float oldFov = cam.fieldOfView; cam.fieldOfView = fov;
        var rt = RenderTexture.GetTemporary(W, H, 24);
        cam.targetTexture = rt; cam.aspect = W / (float)H;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
        cam.targetTexture = null; cam.ResetAspect(); cam.fieldOfView = oldFov; RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt); Destroy(tex);
    }
}
