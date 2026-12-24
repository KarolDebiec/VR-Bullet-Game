using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A contract in the menu. It can be carried anywhere, but once let go it is always in one of two places:
// in the machine when it was dropped there, or back in its own place. So none can get lost on the floor.
// Its place is on the desk until the job is finished, and in a folder of the archive after that.
public class CommissionCard : MonoBehaviour
{
    public int number; // 1 to 110, 0 for practice
    public string title;
    [TextArea] public string brief;
    public GameObject figure; // the target, shown on the machine while this contract is in it
    public TextMeshPro stamp;
    public ChooseBoxController box;
    public Transform slot; // where it sits in the machine
    public float deskSize = 1f; // smaller where many lie next to each other, in a hand it is always full size
    public float glideTime = 0.3f;
    public float filingTime = 0.9f;

    private static readonly Vector3 overTheEdge = new Vector3(0f, 0.12f, -0.2f); // from the desk into the drawer

    private XRGrabInteractable grab;
    private Collider body;
    private Vector3 home;
    private Quaternion homeTurn;
    private ArchiveFolder folder;
    private Transform filing; // on its way from the desk into the drawer
    private Vector3 from;
    private Quaternion fromTurn = Quaternion.identity;
    private float fromSize;
    private bool inserted;
    private float glide = 1f;

    public bool Filed { get { return folder != null; } }
    public bool Done { get { return JobRecord.IsDone(number); } }
    public bool Approved { get; private set; } // the lever was pulled
    public bool Covered { get; set; } // something lies over its place on the desk
    public Vector3 Home { get { return home; } }

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        body = GetComponent<Collider>();
        home = transform.position;
        homeTurn = transform.rotation;
    }

    private void OnEnable()
    {
        inserted = false;
        filing = null;
        glide = 1f;
        Approved = false;
        stamp.text = Done ? "DONE" : "";
        Place(1f);
    }

    // Moves its place to the archive, or back to the desk with null. With a mouth the player sees it slide in there.
    public void File(ArchiveFolder newFolder, Transform mouth)
    {
        folder = newFolder;
        if (mouth != null && !inserted && !grab.isSelected)
        {
            filing = mouth;
            SetOut();
        }
    }

    public void Approve()
    {
        Approved = true;
        stamp.text = Done ? "REPLAY" : "APPROVED";
    }

    private void SetOut()
    {
        from = transform.position;
        fromTurn = transform.rotation;
        fromSize = transform.localScale.x;
        glide = 0f;
    }

    // After the folders have moved.
    private void LateUpdate()
    {
        bool held = grab.isSelected;
        bool chosen = box.Chosen == this;
        if (held || chosen != inserted)
        {
            inserted = chosen;
            filing = null;
            SetOut();
        }
        bool inFolder = folder != null && !inserted;
        // A folder that is carried past the machine drops nothing into it. On its own way out of the machine a contract
        // has to be felt though: switching it off in there would leave it chosen.
        body.enabled = held || !inFolder || glide < 1f || folder.LiesOpen;
        if (held)
        {
            transform.localScale = Vector3.one * Mathf.MoveTowards(fromSize, 1f, Time.deltaTime / glideTime);
            return;
        }
        grab.enabled = !Covered || inserted || inFolder;
        if (glide >= 1f && !inFolder)
        {
            return;
        }
        glide = Mathf.MoveTowards(glide, 1f, Time.deltaTime / (filing != null ? filingTime : glideTime));
        Place(Mathf.SmoothStep(0f, 1f, glide));
        if (glide >= 1f && inFolder && (filing != null || !folder.ShowsContracts))
        {
            filing = null;
            gameObject.SetActive(false); // the folder is shut
        }
    }

    private void Place(float part)
    {
        Vector3 goal = home;
        Quaternion goalTurn = homeTurn;
        float size = deskSize;
        Transform place = inserted ? slot : filing != null ? filing : folder != null ? folder.PlaceOf(number) : null;
        if (place != null)
        {
            goal = place.position;
            goalTurn = place.rotation;
            size = inserted ? 1f : ArchiveFolder.ContractScale;
        }
        Vector3 position = Vector3.Lerp(from, goal, part);
        if (filing != null)
        {
            position += overTheEdge * Mathf.Sin(part * Mathf.PI);
        }
        transform.SetPositionAndRotation(position, Quaternion.Slerp(fromTurn, goalTurn, part));
        transform.localScale = Vector3.one * Mathf.Lerp(fromSize, size, part);
    }
}
