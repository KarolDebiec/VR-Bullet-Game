using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A contract in the menu. It can be carried anywhere, but once let go it is always in one of two places:
// in the machine when it was dropped there, or back in its own place on the desk. So none can get lost on the floor.
public class CommissionCard : MonoBehaviour
{
    public string title;
    [TextArea] public string brief;
    public GameObject figure; // the target, shown on the machine while this contract is in it
    public ChooseBoxController box;
    public Transform slot; // where it sits in the machine
    public float glideTime = 0.3f;

    private XRGrabInteractable grab;
    private Vector3 home;
    private Quaternion homeTurn;
    private Vector3 from;
    private Quaternion fromTurn;
    private bool inserted;
    private float glide = 1f;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        home = transform.position;
        homeTurn = transform.rotation;
    }

    private void OnEnable()
    {
        transform.SetPositionAndRotation(home, homeTurn);
        inserted = false;
        glide = 1f;
    }

    private void Update()
    {
        bool chosen = box.Chosen == this;
        if (grab.isSelected || chosen != inserted)
        {
            inserted = chosen;
            from = transform.position;
            fromTurn = transform.rotation;
            glide = 0f;
        }
        if (grab.isSelected || glide >= 1f)
        {
            return;
        }
        glide = Mathf.MoveTowards(glide, 1f, Time.deltaTime / glideTime);
        float part = Mathf.SmoothStep(0f, 1f, glide);
        transform.SetPositionAndRotation(
            Vector3.Lerp(from, inserted ? slot.position : home, part),
            Quaternion.Slerp(fromTurn, inserted ? slot.rotation : homeTurn, part));
    }
}
