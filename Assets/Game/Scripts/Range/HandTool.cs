using UnityEngine;

// What a hand holds in a room, so that every mechanic has something it is done with.
// It only shows what happens: the station it belongs to does the work.
public class HandTool : MonoBehaviour
{
    public bool onMuzzle; // of the right pistol, otherwise it lies in the left hand
    public Vector3 offset; // seen from there
    public Vector3 tilt;

    [Header("What moves")]
    public Transform button; // goes in with the left trigger
    public Vector3 pressed;
    public Transform dial; // turns half round with the world
    public float dialSpeed = 720f; // degrees per second
    public float opens = 1f; // how much wider it gets while the right trigger is held
    public float openTime = 0.12f;

    private RangeRoom room;
    private WorldsStation worlds;
    private Transform hand;
    private Vector3 buttonHome;
    private Vector3 size;
    private float angle;
    private float open;

    private void Awake()
    {
        room = GetComponentInParent<RangeRoom>(true);
        worlds = GetComponentInParent<WorldsStation>(true);
        size = transform.localScale;
        if (button != null)
        {
            buttonHome = button.localPosition;
        }
    }

    // After the hands have moved.
    private void LateUpdate()
    {
        if (hand == null)
        {
            hand = onMuzzle ? room.RightMuzzle : room.LeftHand;
        }
        transform.SetPositionAndRotation(hand.TransformPoint(offset), hand.rotation * Quaternion.Euler(tilt));
        if (button != null)
        {
            button.localPosition = room.left.trigger ? buttonHome + pressed : buttonHome;
        }
        if (dial != null && worlds != null)
        {
            angle = Mathf.MoveTowards(angle, worlds.Shown * 180f, dialSpeed * Time.deltaTime);
            dial.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
        if (opens != 1f)
        {
            open = Mathf.MoveTowards(open, room.right.trigger ? 1f : 0f, Time.deltaTime / openTime);
            float wide = Mathf.Lerp(1f, opens, open);
            transform.localScale = Vector3.Scale(size, new Vector3(wide, wide, 1f));
        }
    }
}
