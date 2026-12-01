using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds S25, enters Play mode and lets S25DemoDriver stamp puddles, take the screenshots and record the shield frames.
[InitializeOnLoad]
public static class S25Capture
{
    const string Pending = "S25.CapturePending", Quit = "S25.CaptureQuit";
    static S25Capture()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Update;
    }

    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));

    [MenuItem("S25/Rebuild + capture screenshots and shield frames")]
    public static void Run() => Begin(false);
    public static void RunAndQuit() => Begin(true);

    // For a screen recording (Cmd+Shift+5): plays the same shield sequence in real time,
    // with the missions material selected so its Opacity slider moves in the Inspector.
    [MenuItem("S25/Play shield demo for screen recording (Inspector)")]
    public static void LiveDemo()
    {
        EditorSceneManager.OpenScene("Assets/S25/S25_Landscape.unity");
        SessionState.SetBool("S25.Live", true);
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Quit, false);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Material>("Assets/S25/Mat_S25_Shield_Missions.mat");
        ShowInspector();
        EditorApplication.isPlaying = true;
    }

    // This project's layout has only the Game view, so open an Inspector window on the right side of the screen
    static void ShowInspector()
    {
        var type = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        var window = EditorWindow.GetWindow(type, false, "Inspector", true);
        Rect screen = new Rect(0, 0, Screen.currentResolution.width / EditorGUIUtility.pixelsPerPoint, Screen.currentResolution.height / EditorGUIUtility.pixelsPerPoint);
        if (window.position.width < 300f || window.position.x < screen.width * 0.5f)
            window.position = new Rect(screen.width - 430f, 140f, 400f, 640f);
        window.Show();
        window.Focus();
    }

    static void Begin(bool quit)
    {
        PlayerSettings.runInBackground = true;
        S25Builder.Build();
        if (Directory.Exists(Path.Combine(Output, "video_frames"))) Directory.Delete(Path.Combine(Output, "video_frames"), true);
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene("Assets/S25/S25_Landscape.unity");
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Quit, quit);
        EditorApplication.isPlaying = true;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
        {
            SessionState.SetBool(Pending, false);
            S25DemoDriver.Finished = false;
            S25DemoDriver.Log.Clear();
            var d = new GameObject("S25_DemoDriver").AddComponent<S25DemoDriver>();
            d.outputFolder = Output;
            d.liveDemo = SessionState.GetBool("S25.Live", false);
            SessionState.SetBool("S25.Live", false);
            if (d.liveDemo) { Selection.activeObject = AssetDatabase.LoadAssetAtPath<Material>("Assets/S25/Mat_S25_Shield_Missions.mat"); ShowInspector(); }
            d.originalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/S25/Mat_S25_Shield_Original.mat");
            d.missionsMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/S25/Mat_S25_Shield_Missions.mat");
        }
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Quit, false))
        {
            SessionState.SetBool(Quit, false);
            EditorApplication.Exit(0);
        }
    }

    static void Update()
    {
        if (!EditorApplication.isPlaying || !S25DemoDriver.Finished) return;
        S25DemoDriver.Finished = false;
        Debug.Log("S25 capture done:\n" + S25DemoDriver.Log);
        EditorApplication.isPlaying = false;
    }
}
