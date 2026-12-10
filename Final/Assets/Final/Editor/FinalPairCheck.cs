using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Verification only: prints the distance between the paired friends in the crowd.
public static class FinalPairCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Final/Scenes/Final_AcornClub.unity");
        var crowd = Object.FindFirstObjectByType<CrowdPlacer>().transform;
        Vector3 P(string n) => crowd.Cast<Transform>().First(t => t.childCount > 0 && t.GetChild(0).name.StartsWith(n + "_")).position;
        float nearest(string n) => crowd.Cast<Transform>().Where(t => (t.position - P(n)).sqrMagnitude > 0.01f).Min(t => Vector3.Distance(t.position, P(n)));
        Debug.Log($"[Pairs] Momonga-Kani {Vector3.Distance(P("Momonga"), P("Kani")):0.00} m, Hachiware-Chiikawa {Vector3.Distance(P("Hachiware"), P("Chiikawa")):0.00} m, " +
                  $"nearest neighbour of Momonga {nearest("Momonga"):0.00} m, crowd {crowd.childCount}");
    }
}
