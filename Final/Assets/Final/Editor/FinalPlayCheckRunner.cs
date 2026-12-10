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
        EditorApplication.update += () => { if (EditorApplication.isPlaying && FinalPlayCheck.Done) { FinalPlayCheck.Done = false; Debug.Log("[ClubClip] stopping play"); EditorApplication.isPlaying = false; } };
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
