using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Captures the real Scene view (Shading Mode: Shaded Wireframe) with the four practice shapes in one frame.
public static class S26SceneViewCapture
{
    static int frames;
    static SceneView captureView;
    static bool quitAfter;

    [MenuItem("S26/Capture Scene view (Shaded Wireframe)")]
    public static void Run() => Start(false);
    public static void RunAndQuit() => Start(true);

    static void Start(bool quit)
    {
        quitAfter = quit;
        if (quit) { S26Builder.BuildLandscape(); S26Builder.BuildPractice(); S26Builder.BuildAndCaptureGameOnly(); S26Builder.CaptureGameObjects(); }
        EditorSceneManager.OpenScene("Assets/S26/S26_ProBuilder.unity");
        Selection.activeObject = null;
        // a fresh floating Scene window at a known screen position (a docked one would not match the crop)
        var view = ScriptableObject.CreateInstance<SceneView>();
        view.titleContent = new GUIContent("Scene");
        view.ShowUtility();   // utility windows stay above the main editor window
        view.position = new Rect(120f, 100f, 1280f, 740f);   // fully on a 1440x900 pt screen
        view.Focus();
        view.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.TexturedWire);
        view.in2DMode = false;
        view.orthographic = false;
        view.sceneLighting = false;   // default Scene view light: the night scene would hide the shapes
        captureView = view;
        view.drawGizmos = false;   // hide the light icon; the grid and wireframe stay
        view.Repaint();
        frames = 0;
        EditorApplication.update += Tick;
    }

    // For a manual screenshot (Cmd+Shift+4): the docked Scene view switched to Shaded Wireframe,
    // framed on the four practice shapes, gizmos hidden, default Scene lighting.
    [MenuItem("S26/Set up Scene view for screenshot (Shaded Wireframe)")]
    public static void SetupForScreenshot()
    {
        EditorSceneManager.OpenScene("Assets/S26/S26_ProBuilder.unity");
        Selection.activeObject = null;
        var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.TexturedWire);
        view.in2DMode = false;
        view.orthographic = false;
        view.sceneLighting = false;
        view.drawGizmos = false;
        view.Focus();
        Frame(view);
        EditorApplication.delayCall += () => Frame(view);   // again once the layout has settled
    }

    static void Frame(SceneView view)
    {
        var names = new[] { "PB_Pyramid", "PB_Diamond", "PB_House", "PB_Cup" };
        Bounds b = GameObject.Find(names[0]).GetComponent<Renderer>().bounds;
        foreach (string n in names) b.Encapsulate(GameObject.Find(n).GetComponent<Renderer>().bounds);
        view.LookAt(b.center, Quaternion.Euler(24f, -18f, 0f), b.extents.magnitude * 0.75f, false, true);
        view.Repaint();
    }

    static void Save(Vector2 pos, int w, int h, string path)
    {
        Color[] px = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(pos, w, h);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static void Tick()
    {
        var view = captureView;
        if (view == null) return;
        view.Repaint();
        if (++frames == 30) Frame(view);   // frame again once the window has its final size
        if (frames % 40 == 0 && frames < 200)
        {
            // the capture reads the screen, so the Scene window must be in front of other apps
            System.Diagnostics.Process.Start("/usr/bin/open", "-a " + EditorApplication.applicationPath);
            view.Focus();
        }
        if (frames < 200) return;
        EditorApplication.update -= Tick;
        Rect r = view.position;                 // screen rect of the window, in points
        float ppp = EditorGUIUtility.pixelsPerPoint;
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));
        Directory.CreateDirectory(outDir);
        // ReadScreenPixel reads screen pixels from the top-left of the screen (points x pixelsPerPoint);
        // read from the origin, then crop the Scene viewport (below the tab bar + toolbar, ~52 pt).
        const float chrome = 52f;
        int fullW = (int)((r.x + r.width) * ppp), fullH = (int)((r.y + r.height) * ppp);
        Color[] all = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(Vector2.zero, fullW, fullH);
        int x0 = (int)(r.x * ppp), yTop = (int)((r.y + chrome) * ppp);
        int w = fullW - x0, h = fullH - yTop;
        var crop = new Color[w * h];
        // texture rows run bottom-up: row 0 is the bottom of the read area
        for (int y = 0; y < h; y++)
            System.Array.Copy(all, y * fullW + x0, crop, y * w, w);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels(crop);
        tex.Apply();
        string path = Path.Combine(outDir, "S26_SceneView_ShadedWireframe.png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log($"S26 scene view captured {w}x{h} mode {view.cameraMode.drawMode} -> {path}");
        if (quitAfter) EditorApplication.Exit(0);
    }
}
