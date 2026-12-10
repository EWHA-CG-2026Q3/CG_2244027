using UnityEngine;
using UnityEngine.InputSystem;

// DJ slot on the stage. Put any character prefab in `djPrefab`; it is placed on `standPoint`,
// and the acorn is held between `leftHand` / `rightHand` offsets (set them to the model's hand positions).
// Walking up to the booth and pressing E rubs the acorn (back-and-forth twist) and toggles the music + lights.
public class DJBooth : MonoBehaviour
{
    public const float SeatHeight = 0.4f;     // top of the DJ stool (DJ_Seat_ProBuilder); the DJ prefab sits at this height

    [Header("Slot")]
    public GameObject djPrefab;
    public Transform standPoint;
    public Vector3 handsCentre = new Vector3(0f, 0.35f, 0.22f);   // acorn position relative to the stand point
    public Transform acorn;
    public Vector3 holdTilt = new Vector3(0f, 0f, -70f);              // acorn lies on its side, cap toward the body

    [Header("Interaction")]
    public ClubMusic music;
    public Transform player;
    public float interactDistance = 3.2f;
    public GameObject promptUI;

    GameObject dj;
    float rub;

    void Start()
    {
        if (djPrefab && standPoint)
        {
            dj = Instantiate(djPrefab, standPoint.position, standPoint.rotation, standPoint);
            dj.name = djPrefab.name + "_DJ";
        }
        if (acorn && standPoint) { acorn.position = standPoint.TransformPoint(handsCentre); acorn.rotation = standPoint.rotation * Quaternion.Euler(holdTilt); }
    }

    void Update()
    {
        bool near = player && Vector3.Distance(player.position, transform.position) < interactDistance;
        if (promptUI) promptUI.SetActive(near && (music == null || !music.playing));
        if (near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && music) music.Toggle();

        // rubbing: the acorn twists back and forth in time with the music while it plays
        bool on = music && music.playing;
        rub = on ? rub + Time.deltaTime : Mathf.MoveTowards(rub, 0f, Time.deltaTime);
        if (acorn && standPoint)
        {
            // in step with the leaf stroke (BeatDancer.rubLeaf: one stroke per beat), the acorn rocks under it
            float w = on ? Mathf.Sin(2f * Mathf.PI * (float)music.Beats) : 0f;
            float fade = Mathf.Clamp01(rub);
            acorn.position = standPoint.TransformPoint(handsCentre + new Vector3(0f, Mathf.Abs(w) * 0.01f, 0f) * fade);
            acorn.rotation = standPoint.rotation * Quaternion.Euler(w * 6f * fade, w * 14f * fade, 0f) * Quaternion.Euler(holdTilt);
        }
    }
}
