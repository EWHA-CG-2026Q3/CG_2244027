using UnityEngine;
using UnityEngine.InputSystem;

// The club's front door. Click it (crosshair in the middle while the mouse is locked, or the pointer otherwise) from
// close by: it swings open into the cave and the music starts. Outside, the music sounds muffled and quiet (low-pass);
// it opens up to full as the player walks through the doorway into the cave.
public class CaveDoor : MonoBehaviour
{
    public ClubMusic music;
    public Transform player;
    public Camera viewCamera;
    public float clickDistance = 3.5f;
    public float openAngle = 100f;            // degrees about the hinge (+ swings into the cave, +Z)
    public float openTime = 1.4f;
    [Tooltip("Muffled level outside / full level inside")]
    public float outsideGain = 0.35f, outsideCutoff = 900f;

    public bool IsOpen { get; private set; }
    Quaternion closed; float t; bool aimed;

    void Start() { closed = transform.localRotation; if (!viewCamera) viewCamera = Camera.main; }

    // recording: shut the door again without touching the music
    public void ResetClosed() { IsOpen = false; t = 0f; transform.localRotation = closed; }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (music) music.Play();
    }

    void Update()
    {
        aimed = false;
        if (!IsOpen && viewCamera && Mouse.current != null)
        {
            Vector2 screen = Cursor.lockState == CursorLockMode.Locked
                ? new Vector2(viewCamera.pixelWidth * 0.5f, viewCamera.pixelHeight * 0.5f)
                : Mouse.current.position.ReadValue();
            if (Physics.Raycast(viewCamera.ScreenPointToRay(screen), out var hit, clickDistance) && hit.transform.IsChildOf(transform))
            {
                aimed = true;
                if (Mouse.current.leftButton.wasPressedThisFrame) Open();
            }
        }
        if (IsOpen)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / openTime);
            float e = 1f - Mathf.Pow(1f - t, 3f);                    // eases out, like a heavy door
            transform.localRotation = closed * Quaternion.Euler(0f, openAngle * e, 0f);
            if (music && player)
            {
                // how far through the doorway: -3 m outside .. +1 m inside
                float s = Vector3.Dot(player.position - transform.position, transform.parent ? transform.parent.forward : Vector3.forward);
                float k = Mathf.InverseLerp(-3f, 1f, s);
                music.SetLevel(Mathf.Lerp(outsideGain, 1f, k), Mathf.Lerp(outsideCutoff, 22000f, k * k));
            }
        }
    }

    void OnGUI()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
            GUI.Label(new Rect(Screen.width / 2f - 4f, Screen.height / 2f - 10f, 20f, 20f), "+");
        if (aimed && !IsOpen)
        {
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18 };
            GUI.Box(new Rect(Screen.width / 2f - 120f, Screen.height * 0.62f, 240f, 34f), "클릭해서 문 열기", style);
        }
    }
}
