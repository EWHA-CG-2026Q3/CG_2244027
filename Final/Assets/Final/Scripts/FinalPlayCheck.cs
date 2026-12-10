using System.Collections;
using System.IO;
using UnityEngine;

// Verification only (added at runtime by the editor FinalPlayCheckRunner): starts the club music like pressing E,
// then saves frames of the lights, VFX, decal, camera path and name tags.
public class FinalPlayCheck : MonoBehaviour
{
    public string outDir;
    public static bool Done;
    public bool clip;                    // record a short orbit clip instead of the stills
    public int clipFrames = 300, clipFps = 30;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var walker = FindFirstObjectByType<SceneWalker>(); walker.enabled = false;
        var cam = walker.cameraTransform.GetComponent<Camera>();
        var music = FindFirstObjectByType<ClubMusic>();
        yield return new WaitForSeconds(1f);
        if (clip) { yield return Clip(cam, music); Done = true; yield break; }
        var door = FindFirstObjectByType<CaveDoor>();
        Vector3 start = walker.transform.position + Vector3.up * 0.45f;
        Shot(cam, start, start + new Vector3(0f, -0.1f, 4f), "Play_00_Tunnel_DoorClosed.png");
        Debug.Log($"[DoorCheck] before: music playing={music.playing}");
        door.Open();                                    // same call as clicking the door
        yield return new WaitForSeconds(2f);
        Shot(cam, start, start + new Vector3(0f, -0.1f, 4f), "Play_00b_Tunnel_DoorOpen.png");
        Debug.Log($"[DoorCheck] after: music playing={music.playing} door yaw={door.transform.localEulerAngles.y:0}");
        Shot(cam, new Vector3(0f, 1.6f, -7f), new Vector3(0f, 1.8f, 0f), "Play_01_Inside.png");
        int beats = 0; music.OnBeat += _ => beats++;
        music.Play();                                   // same call DJBooth makes on E
        float t0 = Time.realtimeSinceStartup;
        yield return new WaitForSeconds(4f);
        var src = music.GetComponent<AudioSource>();
        Debug.Log($"[MusicCheck] clip={src.clip.name} len={src.clip.length:0.0}s isPlaying={src.isPlaying} time={src.time:0.00}s " +
                  $"beats={beats} in {Time.realtimeSinceStartup - t0:0.00}s (expect ~{(Time.realtimeSinceStartup - t0) * music.bpm / 60f:0.0}) bpm={music.bpm}");
        Shot(cam, new Vector3(0f, 1.6f, -7f), new Vector3(0f, 2.2f, 0f), "Play_02_MusicOn_Lights.png");
        yield return new WaitForSeconds(1.3f);
        Shot(cam, new Vector3(-5.2f, 2.4f, -5.2f), new Vector3(0f, 2.6f, 0f), "Play_03_Lights_VFX.png");
        Shot(cam, new Vector3(0f, 7.5f, -6.5f), new Vector3(0f, 0f, -0.5f), "Play_04_Decal.png");
        var acorn = GameObject.Find("DJ_Acorn").transform;
        Shot(cam, acorn.position + new Vector3(0.6f, 0.9f, -1.1f), acorn.position, "Play_05_DJ_Acorn.png");
        NameTag.SetAllVisible(true);
        yield return null;
        Shot(cam, new Vector3(0f, 2.6f, -7f), new Vector3(0f, 2f, 0f), "Play_06_NameTags.png");
        NameTag.SetAllVisible(false);
        Shot(cam, new Vector3(1.5f, 1.4f, 4.6f), new Vector3(-1f, 0.9f, 8.5f), "Play_08_BackWall_Rocks.png");
        Shot(cam, new Vector3(-4.5f, 1.3f, -3.6f), new Vector3(-8f, 0.8f, 0.5f), "Play_09_SideWall_Rocks.png");
        Shot(cam, new Vector3(2f, 1.7f, -5.5f), new Vector3(-0.5f, 5.2f, 1.5f), "Play_10_Ceiling_Stalactites.png");
        Shot(cam, new Vector3(1.2f, 1.7f, -3f), new Vector3(0f, 1.2f, -7.6f), "Play_11_Door_FromInside.png");
        // camera path: sample the path camera at three points
        var path = FindFirstObjectByType<SplineCameraPath>();
        var pc = path.pathCamera;
        for (int i = 0; i < 3; i++)
        {
            float t = 0.15f + i * 0.3f;
            pc.transform.position = path.path.EvaluatePosition(t);
            pc.transform.LookAt(GameObject.Find("DJ_StandPoint").transform.position + Vector3.up);
            Shot(pc, pc.transform.position, pc.transform.position + pc.transform.forward, $"Play_07_Path_{i}.png");
        }
        // jump: walker back on, let it land, then Jump() (what Space calls) and track the height
        walker.enabled = true;
        yield return new WaitForSeconds(1f);
        float y0 = walker.transform.position.y, top = y0;
        walker.Jump();
        for (float t = 0f; t < 1.2f; t += Time.deltaTime) { top = Mathf.Max(top, walker.transform.position.y); yield return null; }
        Debug.Log($"[JumpCheck] start {y0:0.00} top {top:0.00} (+{top - y0:0.00} m) end {walker.transform.position.y:0.00} autoplay={music.playOnStart}");
        Done = true;
    }

    // music on, then the camera drifts around the club between the crowd rings and the wall, one PNG per frame
    IEnumerator Clip(Camera cam, ClubMusic music)
    {
        music.Play();
        yield return new WaitForSeconds(0.5f);
        Time.captureFramerate = clipFps;
        for (int f = 0; f < clipFrames; f++)
        {
            yield return null;
            if (f % 60 == 0) Debug.Log($"[ClubClip] frame {f}");
            float k = f / (float)clipFrames;
            float a = Mathf.Lerp(-110f, -20f, k) * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Cos(a) * 6.3f, 2.0f + 0.5f * Mathf.Sin(k * Mathf.PI), Mathf.Sin(a) * 6.3f);
            Shot(cam, pos, new Vector3(0f, 2.3f, 0f), $"clip_{f:0000}.png", 1280, 720, 1);
        }
        Time.captureFramerate = 0;
        Debug.Log("[ClubClip] done");
    }

    void Shot(Camera cam, Vector3 pos, Vector3 look, string file) => Shot(cam, pos, look, file, 1600, 900, 2);

    void Shot(Camera cam, Vector3 pos, Vector3 look, string file, int W, int H, int renders)
    {
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        var rt = RenderTexture.GetTemporary(W, H, 24);
        var prev = cam.targetTexture; bool en = cam.enabled;
        cam.targetTexture = rt; cam.aspect = 16f / 9f;
        for (int i = 0; i < renders; i++) cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
        cam.targetTexture = prev; cam.ResetAspect(); RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt); Destroy(tex);
    }
}
