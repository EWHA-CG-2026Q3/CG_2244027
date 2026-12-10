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
                new GameObject("FinalPlayCheck").AddComponent<FinalPlayCheck>().outDir = Path.GetFullPath("Recordings/PlayCheck");
            }
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("Final.Quit", false))
            { SessionState.SetBool("Final.Quit", false); EditorApplication.Exit(0); }
        };
        EditorApplication.update += () => { if (EditorApplication.isPlaying && FinalPlayCheck.Done) { FinalPlayCheck.Done = false; EditorApplication.isPlaying = false; } };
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
