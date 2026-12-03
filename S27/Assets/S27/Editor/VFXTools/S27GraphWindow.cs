using UnityEditor;
using UnityEditor.VFX.UI;
using UnityEngine;
using UnityEngine.VFX;

// Opens S27_Firefly in the VFX Graph window and frames every context (Spawn, Initialize, Update, Output).
public static class S27GraphWindow
{
    public static EditorWindow OpenFirefly()
    {
        var asset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>("Assets/S27/S27_Firefly.vfx");
        var win = VFXViewWindow.GetWindow(asset, true);
        win.LoadAsset(asset, null);
        win.Show();
        win.Focus();
        return win;
    }

    public static void HideBlackboard(EditorWindow w)
    {
        if (w is VFXViewWindow v && v.graphView != null && v.graphView.blackboard != null && v.graphView.blackboard.parent != null)
            v.graphView.ToggleBlackboard();
    }

    public static void FrameAll(EditorWindow w)
    {
        if (w is VFXViewWindow v && v.graphView != null) v.graphView.FrameAll();
    }
}
