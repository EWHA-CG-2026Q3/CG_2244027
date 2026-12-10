using UnityEngine;
using UnityEngine.InputSystem;

// DJ slot on the stage. Put any character prefab in `djPrefab`; it is placed on `standPoint`,
// and the acorn is held between `leftHand` / `rightHand` offsets (set them to the model's hand positions).
// Walking up to the booth and pressing E rubs the acorn (back-and-forth twist) and toggles the music + lights.
public class DJBooth : MonoBehaviour
{
    [Header("Slot")]
    public GameObject djPrefab;
    public Transform standPoint;
    public Vector3 handsCentre = new Vector3(0f, 0.35f, 0.22f);   // acorn position relative to the stand point
    public Transform acorn;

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
        if (acorn && standPoint) acorn.position = standPoint.TransformPoint(handsCentre);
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
            float beat = on ? music.BeatPhase : 0f;
            acorn.position = standPoint.TransformPoint(handsCentre + new Vector3(Mathf.Sin(rub * 12f) * 0.03f, Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 0.02f, 0f));
            acorn.rotation = standPoint.rotation * Quaternion.Euler(0f, Mathf.Sin(rub * 12f) * 25f, Mathf.Sin(rub * 6f) * 8f);
        }
    }
}
