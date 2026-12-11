using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FinalPlayCheckRunner
{
    static FinalPlayCheckRunner()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Final.Showcase", false))
            {
                SessionState.SetBool("Final.Showcase", false); SessionState.SetBool("Final.Check", false);
                FinalShowcaseShots.Done = false;
                new GameObject("FinalShowcaseShots").AddComponent<FinalShowcaseShots>().outDir = Path.GetFullPath("Recordings/Showcase");
            }
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Final.Slides", false))
            {
                SessionState.SetBool("Final.Slides", false); SessionState.SetBool("Final.Check", false);
                FinalSlideShots.Done = false;
                new GameObject("FinalSlideShots").AddComponent<FinalSlideShots>().outDir = Path.GetFullPath("Recordings/Slides");
            }
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Final.Video", false))
            {
                SessionState.SetBool("Final.Video", false); SessionState.SetBool("Final.Check", false);
                FinalPresentationVideo.Done = false;
                var v = new GameObject("FinalPresentationVideo").AddComponent<FinalPresentationVideo>();
                v.stride = SessionState.GetInt("Final.VideoStride", 1); SessionState.SetInt("Final.VideoStride", 1);
                v.length = SessionState.GetFloat("Final.VideoLength", FinalPresentationVideo.Length); SessionState.SetFloat("Final.VideoLength", FinalPresentationVideo.Length);
                v.outDir = Path.GetFullPath(v.stride > 1 ? "Recordings/VideoPreview" : "Recordings/Video");
            }
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Final.Check", false))
            {
                SessionState.SetBool("Final.Check", false);
                FinalPlayCheck.Done = false;
                var chk = new GameObject("FinalPlayCheck").AddComponent<FinalPlayCheck>();
                chk.clip = SessionState.GetBool("Final.Clip", false);
                SessionState.SetBool("Final.Clip", false);
                chk.outDir = Path.GetFullPath(chk.clip ? "Recordings/ClubClip" : "Recordings/PlayCheck");
            }
            if (s == PlayModeStateChange.ExitingPlayMode) Debug.Log("[ClubClip] exiting play mode");
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("Final.Quit", false))
            { SessionState.SetBool("Final.Quit", false); EditorApplication.Exit(0); }
        };
        EditorApplication.update += () => { if (EditorApplication.isPlaying && (FinalPlayCheck.Done || FinalPresentationVideo.Done || FinalSlideShots.Done || FinalShowcaseShots.Done)) { FinalShowcaseShots.Done = false; FinalPlayCheck.Done = false; FinalPresentationVideo.Done = false; FinalSlideShots.Done = false; Debug.Log("[ClubClip] stopping play"); EditorApplication.isPlaying = false; } };
    }

    // the 2-minute presentation video (frames in Recordings/Video)
    public static void RunVideoAndQuit()
    {
        SessionState.SetBool("Final.Video", true);
        RunAndQuit();
    }

    // screenshots + item positions for the presentation slides (Recordings/Slides)
    // close-up stills of the objects made for the project (Recordings/Showcase)
    public static void RunShowcaseAndQuit()
    {
        SessionState.SetBool("Final.Showcase", true);
        RunAndQuit();
    }

    public static void RunSlideShotsAndQuit()
    {
        SessionState.SetBool("Final.Slides", true);
        RunAndQuit();
    }

    // only the first 30 s (name-tag check part) into Recordings/Video
    public static void RunVideoCheckPartAndQuit()
    {
        SessionState.SetFloat("Final.VideoLength", 30f);
        RunVideoAndQuit();
    }

    public static void RunVideoPreviewAndQuit()
    {
        SessionState.SetInt("Final.VideoStride", 15);
        RunVideoAndQuit();
    }

    public static void RunClipAndQuit()
    {
        SessionState.SetBool("Final.Clip", true);
        RunAndQuit();
    }

    public static void RunAndQuit()
    {
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Final/Scenes/Final_AcornClub.unity");
        SessionState.SetBool("Final.Check", true);
        SessionState.SetBool("Final.Quit", true);
        EditorApplication.isPlaying = true;
    }
}
