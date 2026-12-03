using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

// 1) Play mode: camera looks into the pavilion, Recorder (Movie, Game View, MP4, Time Interval 0-10 s) -> Desktop.
// 2) Edit mode: opens the S27_Firefly graph window framed on all contexts, then waits for an outside window capture.
[InitializeOnLoad]
public static class S27Capture
{
    const string Pending = "S27.Pending", Quit = "S27.Quit";
    static RecorderController controller;
    static double recordStart;
    static EditorWindow graphWindow;
    static int graphFrames = -1;

    static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    static string Marker => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "s27_graph_ready"));
    static string Done => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "s27_graph_done"));

    static S27Capture()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Update;
    }

    [MenuItem("S27/Record Game view 10 s + open Firefly graph")]
    public static void Run() => Begin(false);
    public static void RunAndQuit() => Begin(true);

    static void Begin(bool quit)
    {
        PlayerSettings.runInBackground = true;
        File.Delete(Marker); File.Delete(Done);
        EditorSceneManager.OpenScene("Assets/S27/S27_Landscape.unity");
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Quit, quit);
        EditorApplication.isPlaying = true;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
        {
            SessionState.SetBool(Pending, false);
            var walker = UnityEngine.Object.FindFirstObjectByType<SceneWalker>();
            walker.enabled = false;
            Camera cam = walker.cameraTransform.GetComponent<Camera>();
            // framed on the table: the cup in front, the house / pyramid / diamond and fire bowl behind, particles drifting around
            Bounds cup = GameObject.Find("PB_Cup").GetComponent<Renderer>().bounds;
            cam.fieldOfView = 55f;
            cam.transform.position = cup.center + new Vector3(0.45f, 0.42f, -1.15f);
            cam.transform.rotation = Quaternion.LookRotation(cup.center + new Vector3(0.2f, 0.12f, 0.25f) - cam.transform.position, Vector3.up);

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "S27 Movie";
            movie.Enabled = true;
            movie.OutputFormat = MovieRecorderSettings.VideoRecorderOutputFormat.MP4;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.AudioInputSettings.PreserveAudio = false;
            movie.OutputFile = Path.Combine(Desktop, "S27_Dust_Firefly");
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToTimeInterval(0f, 10f);
            settings.FrameRate = 30f;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            controller.StartRecording();
            recordStart = EditorApplication.timeSinceStartup;
            Debug.Log("S27 recording started -> " + movie.OutputFile + ".mp4");
        }
        if (state == PlayModeStateChange.EnteredEditMode && controller != null)
        {
            controller = null;
            graphWindow = S27GraphWindow.OpenFirefly();
            graphWindow.position = new Rect(0f, 30f, 1440f, 840f);
            graphFrames = 0;
        }
    }

    static void Update()
    {
        if (EditorApplication.isPlaying && controller != null)
        {
            if (!controller.IsRecording() && EditorApplication.timeSinceStartup - recordStart > 3)
            {
                Debug.Log("S27 recording finished");
                EditorApplication.isPlaying = false;
            }
            return;
        }
        if (graphFrames < 0 || graphWindow == null) return;
        graphFrames++;
        graphWindow.Repaint();
        if (graphFrames == 30) S27GraphWindow.HideBlackboard(graphWindow);
        if (graphFrames == 40 || graphFrames == 90) S27GraphWindow.FrameAll(graphWindow);
        if (graphFrames == 140) { File.WriteAllText(Marker, graphWindow.titleContent.text); Debug.Log("S27 graph window ready: " + graphWindow.titleContent.text); }
        if (graphFrames > 140 && File.Exists(Done))
        {
            graphFrames = -1;
            Debug.Log("S27 graph captured");
            if (SessionState.GetBool(Quit, false)) EditorApplication.Exit(0);
        }
    }
}
