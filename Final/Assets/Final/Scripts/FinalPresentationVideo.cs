using System.Collections;
using System.IO;
using UnityEngine;

// Presentation video (added at runtime by FinalPlayCheckRunner.RunVideoAndQuit): 120 s, 1920x1080, 30 fps, one JPG per
// frame in Recordings/Video (ffmpeg joins them and adds the song).
//   0-30   check: the camera stops at each of the 12 graded items in the slide order (2.5 s each)
//   30-44  in the tunnel, the door opens and the camera walks into the club
//   44-84  the ⑥ camera path (one loop)
//   84-104 walking among the crowd, with two jumps
//   104-120 DJ close-up (leaf rubbing the acorn), then a wide shot
public class FinalPresentationVideo : MonoBehaviour
{
    public string outDir;
    public const int Fps = 30, W = 1920, H = 1080;
    public const float Length = 120f;
    public static bool Done;
    public float length = Length;         // <120: record only the start (e.g. 30 = the name-tag check part)
    public int stride = 1;                // >1: save only every n-th frame (quick framing check)

    struct Pose { public Vector3 pos, look; public Pose(Vector3 p, Vector3 l) { pos = p; look = l; } }

    Camera cam, pathCam;
    SplineCameraPath path;
    Transform stand;
    Pose[] items;
    Quaternion pathRot;
    Vector3 tunnelStart, pathStart;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var walker = FindFirstObjectByType<SceneWalker>(); walker.enabled = false;
        cam = walker.cameraTransform.GetComponent<Camera>();
        path = FindFirstObjectByType<SplineCameraPath>(); pathCam = path.pathCamera;
        stand = GameObject.Find("DJ_StandPoint").transform;
        var door = FindFirstObjectByType<CaveDoor>();
        var music = FindFirstObjectByType<ClubMusic>();
        tunnelStart = walker.transform.position + Vector3.up * 0.45f;
        pathStart = path.path.EvaluatePosition(0f);
        items = CheckPoses();
        yield return new WaitForSeconds(1f);

        Time.captureFramerate = Fps;
        door.Open();                                    // music, lights and dancing start at frame 0
        int frames = Mathf.RoundToInt(length * Fps);
        NameTag.SetAllVisible(true);                   // 0-30 s: name tags on (same as pressing L in Play)
        bool reset = false, reopened = false;
        for (int f = 0; f < frames; f++)
        {
            float t = f / (float)Fps;
            if (t >= 30f && !reset) { reset = true; door.ResetClosed(); NameTag.SetAllVisible(false); }
            if (t >= 32.5f && !reopened) { reopened = true; door.Open(); }
            Camera c = t >= 44f && t < 84f ? pathCam : cam;
            Pose p = PoseAt(t);
            c.transform.position = p.pos;
            var rot = Quaternion.LookRotation(p.look - p.pos, Vector3.up);
            if (c == pathCam) { pathRot = f == 0 || t < 44f + 1f / Fps ? rot : Quaternion.Slerp(pathRot, rot, 2.5f / Fps); rot = pathRot; }
            c.transform.rotation = rot;
            yield return null;                          // tags face the camera, dancers and lights update
            if (f % stride == 0) Render(c, $"v_{f:00000}.jpg");
            if (f % 150 == 0) Debug.Log($"[Video] frame {f}/{frames}");
        }
        Time.captureFramerate = 0;
        Debug.Log("[Video] done");
        Done = true;
    }

    Pose[] CheckPoses()
    {
        Vector3 acorn = GameObject.Find("DJ_Acorn").transform.position + Vector3.up * 0.1f;
        Vector3 rig0 = GameObject.Find("MovingLight_0").transform.position, rig2 = GameObject.Find("MovingLight_2").transform.position;
        Vector3 In(Vector3 r) => new Vector3(-r.x, 0f, -r.z).normalized;
        Vector3 seat = GameObject.Find("DJ_Seat_ProBuilder").transform.position + Vector3.up * 0.25f;
        Vector3 dj = stand.position + Vector3.up * 0.8f;
        var entrance = FindFirstObjectByType<CaveEntrance>();
        return new[]
        {
            new Pose(acorn + new Vector3(0.45f, 0.35f, -1.5f), acorn),                                         // [중간] ① 반복문 메시
            new Pose(rig0 + In(rig0) * 2.4f + Vector3.down * 1.1f + Vector3.Cross(Vector3.up, In(rig0)) * 1.2f, rig0 + Vector3.down * 0.5f + In(rig0) * 0.6f),                // [중간] ④ 변환
            new Pose(new Vector3(0.9f, 2.0f, entrance.frontZ + 3.6f), new Vector3(0f, 1.6f, entrance.frontZ - 1.5f)),     // [중간] 추가 요소 (아치 통로)
            new Pose(new Vector3(0.8f, 1.4f, -5.4f), new Vector3(0f, 0.5f, -1.5f)),                            // [기말] 코드 메시
            new Pose(seat + new Vector3(1.4f, 0.55f, -1.6f), seat + Vector3.up * 0.3f),                         // [기말] ProBuilder 메시
            new Pose(new Vector3(1.6f, 2.0f, 0.6f), new Vector3(5.5f, 2.1f, 5.5f)),                            // [기말] ⑤ 조명 1
            new Pose(dj + new Vector3(-0.6f, 0.4f, -2.2f), dj),                                                 // [기말] ⑤ 조명 2
            new Pose(new Vector3(1.6f, 2.4f, -3.4f), new Vector3(0f, 1.7f, -7.2f)),                            // [기말] ⑥ 카메라 경로
            new Pose(new Vector3(-1.6f, 2.0f, 0.6f), new Vector3(-5.5f, 2.3f, 5.5f)),                          // [기말] ⑥ 곡면 메시
            new Pose(new Vector3(0f, 7.2f, -5.6f), new Vector3(0f, 0f, -0.5f)),                                // [기말] 심화: 데칼
            new Pose(new Vector3(0f, 2.6f, -6.5f), new Vector3(0f, 2.4f, 0f)),                                 // [기말] 심화: 포스트프로세싱
            new Pose(new Vector3(-2.4f, 1.6f, -5.0f), new Vector3(0f, 3.4f, 0f)),                              // [기말] 심화: 반사 또는 VFX
        };
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static Pose Lerp(Pose a, Pose b, float k) => new Pose(Vector3.Lerp(a.pos, b.pos, k), Vector3.Lerp(a.look, b.look, k));

    Pose PoseAt(float t)
    {
        if (t < 30f)
        {
            // each item: 0.9 s move from the previous one, then a slow push in
            int i = Mathf.Min(11, Mathf.FloorToInt(t / 2.5f));
            float u = t - i * 2.5f;
            Pose cur = items[i], prev = i == 0 ? new Pose(items[0].pos + new Vector3(0f, 0.3f, -1f), items[0].look) : items[i - 1];
            Pose p = Lerp(prev, cur, Ease(u / 0.9f));
            Vector3 push = (cur.look - cur.pos).normalized * 0.25f * Ease((u - 0.9f) / 1.6f);
            p.pos += push;
            return p;
        }
        if (t < 44f)
        {
            Vector3 door = new Vector3(0f, 1.25f, -7.6f), stage = stand.position + Vector3.up * 0.9f;
            if (t < 33.5f) return new Pose(tunnelStart, door);
            float k = Ease((t - 33.5f) / 10.5f);
            Vector3 pos = Vector3.Lerp(tunnelStart, pathStart, k);
            pos.y += Mathf.Sin((t - 33.5f) * Mathf.PI * 3.6f) * 0.025f * (1f - k);                         // walking bob
            float lk = Ease(Mathf.InverseLerp(-9.5f, -7f, pos.z));
            return new Pose(pos, Vector3.Lerp(door, stage, lk));
        }
        if (t < 84f)
        {
            float pt = (t - 44f) / 40f;
            Vector3 pos = path.path.EvaluatePosition(pt);
            var targets = path.lookTargets;
            float f = pt * (targets.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), targets.Length - 2);
            Vector3 look = Vector3.Lerp(targets[i].position, targets[i + 1].position, Mathf.SmoothStep(0f, 1f, f - i));
            return new Pose(pos, look);
        }
        if (t < 104f)
        {
            float k = (t - 84f) / 20f;
            float a = Mathf.Lerp(-95f, 25f, Ease(k)) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 4.7f, 1.7f, Mathf.Sin(a) * 4.7f);
            foreach (float j in new[] { 89f, 96f })                                                           // Space jumps: 0.9 m, 0.86 s
            {
                float s = (t - j) / 0.857f;
                if (s > 0f && s < 1f) pos.y += 0.9f * 4f * s * (1f - s);
            }
            pos.y += Mathf.Sin(t * Mathf.PI * 3.6f) * 0.02f;
            return new Pose(pos, new Vector3(0f, 1.2f, 0f));
        }
        {
            Vector3 dj = stand.position + Vector3.up * 0.75f;
            if (t < 113f)
            {
                float a = Mathf.Lerp(-125f, -60f, Ease((t - 104f) / 9f)) * Mathf.Deg2Rad;
                return new Pose(stand.position + new Vector3(Mathf.Cos(a) * 2.1f, 0.95f, Mathf.Sin(a) * 2.1f), dj);
            }
            float k = Ease((t - 113f) / 7f);
            Vector3 from = stand.position + new Vector3(Mathf.Cos(-60f * Mathf.Deg2Rad) * 2.1f, 0.95f, Mathf.Sin(-60f * Mathf.Deg2Rad) * 2.1f);
            return new Pose(Vector3.Lerp(from, new Vector3(0f, 4.2f, -6f), k), Vector3.Lerp(dj, stand.position + Vector3.up * 0.5f, k));
        }
    }

    void Render(Camera c, string file)
    {
        var rt = RenderTexture.GetTemporary(W, H, 24);
        var prev = c.targetTexture;
        c.targetTexture = rt; c.aspect = 16f / 9f;
        c.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToJPG(92));
        c.targetTexture = prev; c.ResetAspect(); RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt); Destroy(tex);
    }
}
