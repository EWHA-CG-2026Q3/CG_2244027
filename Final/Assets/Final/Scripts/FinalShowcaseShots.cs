using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Close-up stills of the objects made for the project, for the report and slides (Recordings/Showcase).
// Added at runtime by FinalPlayCheckRunner.RunShowcaseAndQuit. Some shots hide the crowd or the DJ so the
// object itself is visible; everything is shown again afterwards.
public class FinalShowcaseShots : MonoBehaviour
{
    public string outDir;
    public static bool Done;
    Camera cam;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var walker = FindFirstObjectByType<SceneWalker>(); walker.enabled = false;
        cam = walker.cameraTransform.GetComponent<Camera>();
        var door = FindFirstObjectByType<CaveDoor>();
        var entrance = FindFirstObjectByType<CaveEntrance>();
        Directory.CreateDirectory(outDir);

        // --- entrance tunnel and round door (closed, then open) ---
        door.ResetClosed();
        yield return new WaitForSeconds(0.5f);
        Vector3 doorC = new Vector3(0f, 1.25f, entrance.frontZ);
        Shot(doorC + new Vector3(0.9f, 0.15f, -3.6f), doorC, 55f, "01_entrance_door_closed.png");
        door.Open();
        yield return new WaitForSeconds(3.0f);
        Shot(doorC + new Vector3(-0.8f, 0.1f, -3.0f), doorC + Vector3.forward * 2f, 55f, "02_entrance_door_open.png");

        Transform stand = GameObject.Find("DJ_StandPoint").transform;
        GameObject crowd = GameObject.Find("Crowd");
                Transform seat = GameObject.Find("DJ_Seat_ProBuilder").transform;
        Vector3 top = stand.position;

        // --- DJ, acorn and leaf ---
        Shot(top + new Vector3(0.9f, 1.15f, -2.3f), top + new Vector3(0f, 0.7f, 0f), 42f, "03_dj_acorn_leaf.png");
        var acorn = GameObject.Find("DJ_Acorn").transform;
        Shot(acorn.position + new Vector3(0.35f, 0.25f, -0.75f), acorn.position, 30f, "04_acorn_closeup.png");

        // --- ProBuilder seat alone (DJ hidden) ---
        var hidden = new List<Renderer>();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Vector3 d = r.bounds.center - top; d.y = 0f;
            if (r.enabled && d.magnitude < 1.3f && !r.transform.IsChildOf(seat) && r.name != "DJ_Stage" && r.bounds.size.x < 3f)
            { r.enabled = false; hidden.Add(r); }
        }
        crowd.SetActive(false);
        yield return null;
        Bounds sb = seat.GetComponent<Renderer>().bounds;
        Shot(sb.center + new Vector3(0.9f, 0.7f, -1.3f), sb.center, 40f, "05_probuilder_seat.png");

        // --- code mesh stage alone (crowd hidden, DJ hidden) ---
        Shot(new Vector3(3.4f, 2.3f, -4.2f), new Vector3(0f, 0.25f, 0f), 50f, "06_code_mesh_stage.png");
        Shot(new Vector3(1.6f, 0.9f, -2.3f), new Vector3(0.6f, 0.3f, -0.9f), 45f, "07_stage_texture_closeup.png");
        foreach (var r in hidden) r.enabled = true;

        // --- decal from above (crowd hidden) ---
        Shot(new Vector3(0f, 7.6f, -3.2f), new Vector3(0f, 0f, 0f), 60f, "08_decal_rings_top.png");
        crowd.SetActive(true);
        yield return null;

        // --- moving light rig (base, yoke, head + beam) ---
        var ml = GameObject.Find("MovingLight_0").transform;
        Vector3 toC = (new Vector3(0f, ml.position.y, 0f) - ml.position).normalized;
        Bounds mb = new Bounds(ml.position, Vector3.zero);
        foreach (var r in ml.GetComponentsInChildren<MeshRenderer>()) if (r.name != "Beam") mb.Encapsulate(r.bounds);
        Vector3 mcam = mb.center + toC * (mb.extents.magnitude * 3.2f + 0.4f) + Vector3.down * mb.extents.magnitude * 1.2f + Vector3.Cross(Vector3.up, toC) * mb.extents.magnitude * 1.5f;
        Light fill = Fill(mcam, 6f, 2.5f);
        Shot(mcam, mb.center, 45f, "09_moving_light_rig.png");
        Destroy(fill.gameObject);
        crowd.SetActive(false); yield return null;
        Shot(new Vector3(0.6f, 1.3f, -6.6f), new Vector3(0f, 2.7f, 0.5f), 72f, "10_light_beams.png");
        crowd.SetActive(true); yield return null;

        // --- cave wall shader and rocks ---
        crowd.SetActive(false); yield return null;
        var rocks = GameObject.Find("Cave_Rocks").transform;
        Transform rock = null; float best = 1e9f;
        foreach (Transform r in rocks) { float d = Mathf.Abs(r.position.z + 3.5f) + Mathf.Abs(r.position.x - 3.5f); if (d < best) { best = d; rock = r; } }
        if (rock)
        {
            var rb = rock.GetComponent<Renderer>().bounds;
            Vector3 dir = (new Vector3(0f, rb.center.y, 0f) - rb.center).normalized;
            Vector3 rcam = rb.center + dir * (rb.extents.magnitude * 2.6f) + Vector3.up * rb.extents.y * 1.2f;
            fill = Fill(rcam + Vector3.up * 0.6f, 8f, 1.5f);
            Shot(rcam, rb.center, 45f, "12_rocks.png");
            Destroy(fill.gameObject);
        }
        crowd.SetActive(true); yield return null;
        // cave overview (revolved surface) from high up
        Shot(new Vector3(-5.5f, 6.0f, -7.0f), new Vector3(0f, 2.2f, 0.5f), 70f, "13_cave_surface_overview.png");

        // --- plush felt shader on the characters ---
        Transform friend = null; best = 1e9f;
        foreach (Transform c in crowd.transform) { float d = (c.position - new Vector3(-1.6f, 0f, -2.6f)).sqrMagnitude; if (d < best) { best = d; friend = c; } }
        if (friend)
        {
            var off = new List<GameObject>();
            foreach (Transform c in crowd.transform)
                if ((c.position - friend.position).magnitude > 1.4f && c.gameObject.activeSelf) { c.gameObject.SetActive(false); off.Add(c.gameObject); }
            yield return null;
            Vector3 toStage = (new Vector3(0f, 0f, 0f) - friend.position); toStage.y = 0f; toStage.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toStage);
            Shot(friend.position - toStage * 2.0f + side * 0.5f + Vector3.up * 1.0f, friend.position + Vector3.up * 0.65f, 45f, "14_plush_felt_shader.png");
            foreach (var g in off) g.SetActive(true);
            yield return null;
        }

        // --- VFX sparkle from below, looking up past the DJ ---
        Shot(new Vector3(1.4f, 1.3f, -3.4f), new Vector3(0f, 3.4f, 0f), 62f, "15_vfx_sparkle.png");

        // --- post-processing off / on from the same view ---
        var vol = GameObject.Find("Final_Volume").GetComponent<Volume>();
        Vector3 pp = new Vector3(-1.0f, 2.3f, -6.0f), ppl = new Vector3(0f, 1.5f, 0f);
        float w = vol.weight; vol.weight = 0f; yield return null;
        Shot(pp, ppl, 58f, "16_postprocess_off.png");
        vol.weight = w; yield return null;
        Shot(pp, ppl, 58f, "17_postprocess_on.png");

        // --- a frame from the camera path ---
        var path = FindFirstObjectByType<SplineCameraPath>();
        Vector3 p0 = path.path.EvaluatePosition(0.30f), p1 = path.path.EvaluatePosition(0.31f);
        Shot(p0, Vector3.Lerp(p1, new Vector3(0f, 1.2f, 0f), 0.7f), 60f, "18_camera_path_view.png");

        Debug.Log("[Showcase] done " + outDir);
        Done = true;
    }

    // a soft white point light placed for the photo only (the rig and the cave walls are very dark in the club light)
    Light Fill(Vector3 pos, float range, float intensity)
    {
        var l = new GameObject("PhotoFill", typeof(Light)).GetComponent<Light>();
        l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = new Color(1f, 0.95f, 0.9f);
        l.transform.position = pos; return l;
    }

    void Shot(Vector3 pos, Vector3 look, float fov, string file)
    {
        const int W = 1920, H = 1080;
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
        float oldFov = cam.fieldOfView; cam.fieldOfView = fov;
        var rt = RenderTexture.GetTemporary(W, H, 24);
        cam.targetTexture = rt; cam.aspect = W / (float)H;
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
        cam.targetTexture = null; cam.ResetAspect(); cam.fieldOfView = oldFov; RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt); Destroy(tex);
    }
}
