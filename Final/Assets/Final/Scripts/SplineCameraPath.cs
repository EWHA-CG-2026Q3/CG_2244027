using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// [기말] ⑥ 카메라 경로: 클럽을 도는 곡선 경로
// A separate camera travels along the SplineContainer (control points placed for this club: entrance -> aisle ->
// stage front -> booth side -> crowd -> overview) and looks at the point of interest set for each stretch.
// Press C in Play to switch between the walker and this camera.
public class SplineCameraPath : MonoBehaviour
{
    public SplineContainer path;
    public Camera pathCamera;
    public Camera walkerCamera;
    public float duration = 40f;
    public Transform[] lookTargets;            // spread evenly along the path
    public bool startOnPath;
    float t;
    bool active;

    void Start() => SetActive(startOnPath);

    void SetActive(bool on)
    {
        active = on;
        if (pathCamera) pathCamera.enabled = on;
        if (walkerCamera) walkerCamera.enabled = !on;
        var walker = walkerCamera ? walkerCamera.GetComponentInParent<SceneWalker>() : null;
        if (walker) walker.enabled = !on;
        if (pathCamera) pathCamera.tag = on ? "MainCamera" : "Untagged";
        if (walkerCamera) walkerCamera.tag = on ? "Untagged" : "MainCamera";
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) { SetActive(!active); t = 0f; }
        if (!active || !path || !pathCamera) return;
        t = (t + Time.deltaTime / duration) % 1f;
        Vector3 pos = path.EvaluatePosition(t);
        pathCamera.transform.position = pos;
        Vector3 look;
        if (lookTargets != null && lookTargets.Length > 0)
        {
            float f = t * (lookTargets.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), lookTargets.Length - 2);
            float blend = Mathf.SmoothStep(0f, 1f, f - Mathf.Max(i, 0));
            look = lookTargets.Length == 1 ? lookTargets[0].position : Vector3.Lerp(lookTargets[Mathf.Max(i, 0)].position, lookTargets[Mathf.Max(i, 0) + 1].position, blend);
        }
        else look = pos + (Vector3)path.EvaluateTangent(t);
        var target = Quaternion.LookRotation(look - pos, Vector3.up);
        pathCamera.transform.rotation = Quaternion.Slerp(pathCamera.transform.rotation, target, Time.deltaTime * 2.5f);
    }
}
