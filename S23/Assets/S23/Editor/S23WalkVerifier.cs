using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds S23, renders the still views, then enters Play mode and lets S23WalkthroughDriver
// walk the first-person CharacterController into the pavilion while capturing frames.
[InitializeOnLoad]
public static class S23WalkVerifier
{
    const string Pending = "S23.WalkPending";
    const string QuitAfter = "S23.WalkQuit";

    static S23WalkVerifier()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += Update;
    }

    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));

    [MenuItem("S23/Rebuild + walkthrough verify + screenshots")]
    public static void RunInteractive() => Start(false);

    public static void RunAndQuit() => Start(true);

    static void Start(bool quit)
    {
        PlayerSettings.runInBackground = true;   // keep Play mode ticking when the editor window is not in front
        S23SceneBuilder.Build();
        Directory.CreateDirectory(Output);

        EditorSceneManager.OpenScene("Assets/S23/S23_ShaderComparison.unity");
        S23WalkthroughDriver.Capture(Camera.main, Path.Combine(Output, "S23_05_ShaderComparison.png"));

        EditorSceneManager.OpenScene("Assets/S23/S23_PavilionVineCanopy.unity");
        Camera shot = GameObject.Find("ShotCamera").GetComponent<Camera>();
        shot.enabled = true;
        S23WalkthroughDriver.Capture(shot, Path.Combine(Output, "S23_04_CanopyTop_Overview.png"));
        shot.enabled = false;

        SessionState.SetBool(Pending, true);
        SessionState.SetBool(QuitAfter, quit);
        EditorApplication.isPlaying = true;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
        {
            SessionState.SetBool(Pending, false);
            S23WalkthroughDriver.Finished = false;
            S23WalkthroughDriver.Report = "";
            var driver = new GameObject("S23_WalkthroughDriver").AddComponent<S23WalkthroughDriver>();
            driver.outputFolder = Output;
        }
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(QuitAfter, false))
        {
            SessionState.SetBool(QuitAfter, false);
            EditorApplication.Exit(0);
        }
    }

    static void Update()
    {
        if (!EditorApplication.isPlaying || !S23WalkthroughDriver.Finished) return;
        S23WalkthroughDriver.Finished = false;
        File.WriteAllText(Path.Combine(Output, "S23_walkthrough_log.txt"), S23WalkthroughDriver.Report);
        EditorApplication.isPlaying = false;
    }
}
