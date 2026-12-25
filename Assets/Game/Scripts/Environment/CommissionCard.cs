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
    [Header("Only on contracts from the book")]
    public TextMeshPro titleText;
    public TextMeshPro numberText;
    public MeshFilter portrait;
    public Vector2 portraitSize = new Vector2(0.15f, 0.125f);
    public Vector3 portraitPlace = new Vector3(0f, 0.009f, 0.034f);
    public Renderer folderLook;
    public Material blackFolder; // for the last chapter
    public Color blackWords = Color.white;
    public string leafHint = "Trigger: next";
    [HideInInspector] public ContractDesk desk;

    [Header("How it moves")]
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
    private bool wasHeld;
    private float glide = 1f;

    public ContractBook.Entry Entry { get; private set; }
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
        grab.activated.AddListener(_ => Leaf());
    }

    // Another contract from the same pile.
    private void Leaf()
    {
        if (desk != null && !inserted && desk.Leaf(this))
        {
            transform.localScale = Vector3.one * 0.85f; // it grows back at once, so the hand sees that something happened
            desk.menu.Buzz(grab);
        }
    }

    // Makes this the contract from the book.
    public void Show(ContractBook.Entry entry)
    {
        Entry = entry;
        number = entry.number;
        title = entry.title;
        brief = entry.brief;
        name = entry.number.ToString("000") + " - " + entry.title;
        GetComponent<CommissionScript>().levelPath = entry.level;
        titleText.text = entry.title;
        numberText.text = "No. " + entry.number;
        if (ContractBook.ChapterOf(number) == desk.book.chapters.Length - 1)
        {
            folderLook.sharedMaterial = blackFolder;
            titleText.color = numberText.color = stamp.color = blackWords;
        }
        // pressed flat, as large as the space on the folder allows
        Bounds bounds = entry.figure.bounds;
        float scale = Mathf.Min(portraitSize.x / bounds.size.x, portraitSize.y / bounds.size.y);
        Transform picture = portrait.transform;
        portrait.sharedMesh = entry.figure;
        portrait.GetComponent<Renderer>().sharedMaterial = entry.paint;
        picture.localScale = new Vector3(scale, scale, 0.010f / bounds.size.z);
        picture.localRotation = Quaternion.LookRotation(entry.turned ? Vector3.up : Vector3.down, Vector3.forward);
        picture.localPosition = portraitPlace - picture.localRotation * Vector3.Scale(bounds.center, picture.localScale);
        ShowStamp(false);
    }

    private void ShowStamp(bool held)
    {
        stamp.text = Done ? "DONE" : held && desk != null && desk.CanLeaf(this) ? leafHint : "";
    }

    private void OnEnable()
    {
        inserted = false;
        filing = null;
        glide = 1f;
        Approved = false;
        ShowStamp(false);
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

    // Straight to where it belongs, without the way there.
    public void PutInPlace()
    {
        glide = 1f;
        Place(1f);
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
        if (held != wasHeld)
        {
            wasHeld = held;
            if (!Approved)
            {
                ShowStamp(held);
            }
        }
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
