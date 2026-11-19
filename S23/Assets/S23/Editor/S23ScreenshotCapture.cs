using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class S23ScreenshotCapture
{
    private const string PendingKey = "S23.ScreenshotPending";
    private const string FilenameKey = "S23.ScreenshotFilename";
    private static string outputPath;
    private static double startedAt;
    private static bool capturing;
    private static bool requested;

    static S23ScreenshotCapture()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += Update;
    }

    [MenuItem("S23/Capture main Game view")]
    public static void CaptureMain() => Begin("S23_PavilionVineCanopy", "S23_PavilionVineCanopy_GameView.png");

    [MenuItem("S23/Capture canopy underside")]
    public static void CaptureUnderside() => Begin("S23_CanopyUnderside", "S23_CanopyUnderside_GameView.png");

    [MenuItem("S23/Capture vine leaf closeup")]
    public static void CaptureLeaf() => Begin("S23_VineLeafCloseup", "S23_VineLeafCloseup_GameView.png");

    [MenuItem("S23/Capture shader comparison")]
    public static void CaptureComparison() => Begin("S23_ShaderComparison", "S23_ShaderComparison_GameView.png");

    private static void Begin(string sceneName, string filename)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before capturing.");
        string scenePath = "Assets/S23/" + sceneName + ".unity";
        if (SceneManager.GetActiveScene().path != scenePath)
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        SessionState.SetString(FilenameKey, filename);
        SessionState.SetBool(PendingKey, true);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
        SessionState.SetBool(PendingKey, false);
        outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", SessionState.GetString(FilenameKey, "S23_GameView.png")));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        if (File.Exists(outputPath)) File.Delete(outputPath);
        startedAt = EditorApplication.timeSinceStartup;
        capturing = true;
        requested = false;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private static void Update()
    {
        if (!capturing || !EditorApplication.isPlaying) return;
        if (EditorApplication.timeSinceStartup - startedAt < 1.5d) return;
        if (!requested)
        {
            ScreenCapture.CaptureScreenshot(outputPath);
            requested = true;
            return;
        }
        if (!File.Exists(outputPath)) return;
        capturing = false;
        Debug.Log("S23 Game view screenshot: " + outputPath);
        EditorApplication.isPlaying = false;
    }
}
