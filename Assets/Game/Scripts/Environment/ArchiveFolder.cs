using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Ten jobs of the archive. A folder stands in the drawer, is in a hand, or lies open on the rest above the drawer.
// ArchiveDrawer decides where it belongs, the folder finds its own way there.
public class ArchiveFolder : MonoBehaviour
{
    public const int Size = 10;
    public const float ContractScale = 0.45f;

    public int first = 1; // the number of its first job
    public string chapter;
    public XRGrabInteractable grab;
    public Collider grip; // the tab, the only part a hand can take
    public Transform cover;
    public Transform[] places; // where its ten contracts lie
    public TextMeshPro tab;
    public TextMeshPro label;
    public GameObject[] printed; // the numbers next to the places
    public Color someDone = Color.black;
    public Color noneDone = Color.grey;

    public float rise = 0.085f; // half its height
    public float riseTime = 0.12f;
    public float glideTime = 0.35f;
    public float openTime = 0.35f;

    private static readonly Vector3 swing = new Vector3(0f, 0.10f, -0.08f); // around the edge of the desk, not through it

    private Renderer coverLook;
    private Vector3 home;
    private Quaternion homeTurn;
    private Vector3 from;
    private Quaternion fromTurn;
    private Transform rest;
    private bool held;
    private float glide = 1f;
    private float risen;
    private float open;

    public bool Held { get { return grab.isSelected; } }
    public bool IsHome { get { return !Held && rest == null && glide >= 1f && open <= 0f; } }
    public bool LiesOpen { get { return !Held && !held && rest != null && glide >= 1f; } }
    public bool ShowsContracts { get { return open > 0.25f; } }
    public float TabX { get { return home.x + tab.transform.parent.localPosition.x; } }

    // The folders are where they belong in the scene, with the drawer shut.
    public void Prepare(Transform drawer)
    {
        coverLook = cover.GetComponent<Renderer>();
        home = drawer.InverseTransformPoint(transform.position);
        homeTurn = Quaternion.Inverse(drawer.rotation) * transform.rotation;
    }

    public Transform PlaceOf(int number)
    {
        return places[number - first];
    }

    public bool Contains(int number)
    {
        return number >= first && number < first + Size;
    }

    public void Count()
    {
        int done = 0;
        for (int number = first; number < first + Size; number++)
        {
            done += JobRecord.IsDone(number) ? 1 : 0;
        }
        string numbers = first + "-" + (first + Size - 1);
        tab.text = numbers + "\n<size=70%>" + done + "/" + Size + "</size>";
        tab.color = done > 0 ? someDone : noneDone;
        label.text = "<b>" + numbers + "  " + chapter + "</b>\n<size=75%>" + done + " of " + Size + " done</size>";
    }

    // Straight back into the drawer, for when the menu appears.
    public void PutBack(Transform drawer)
    {
        rest = null;
        held = false;
        glide = 1f;
        risen = 0f;
        open = 0f;
        Place(drawer);
        Turn();
    }

    // newRest is null when the folder belongs in the drawer.
    public void Move(Transform drawer, Transform newRest, bool chosen, float delta)
    {
        grip.enabled = Held || newRest != null || chosen;
        if (Held || held || newRest != rest)
        {
            held = Held;
            rest = newRest;
            from = transform.position;
            fromTurn = transform.rotation;
            glide = 0f;
        }
        open = Mathf.MoveTowards(open, LiesOpen ? 1f : 0f, delta / openTime);
        risen = Mathf.MoveTowards(risen, chosen || held ? 1f : 0f, delta / riseTime);
        if (!held)
        {
            glide = Mathf.MoveTowards(glide, 1f, delta / glideTime);
            Place(drawer);
        }
        Turn();
    }

    private void Place(Transform drawer)
    {
        Vector3 goal;
        Quaternion goalTurn;
        if (rest != null)
        {
            goal = rest.position;
            goalTurn = rest.rotation;
        }
        else
        {
            goalTurn = drawer.rotation * homeTurn;
            goal = drawer.TransformPoint(home) + goalTurn * Vector3.up * rise * Mathf.SmoothStep(0f, 1f, risen);
        }
        if (glide < 1f)
        {
            float part = Mathf.SmoothStep(0f, 1f, glide);
            goal = Vector3.Lerp(from, goal, part) + swing * Mathf.Sin(part * Mathf.PI);
            goalTurn = Quaternion.Slerp(fromTurn, goalTurn, part);
        }
        transform.SetPositionAndRotation(goal, goalTurn);
    }

    private void Turn()
    {
        cover.localRotation = Quaternion.Euler(-180f * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
        bool visible = risen > 0f || !IsHome; // between the other folders only the back of it shows
        coverLook.enabled = visible;
        Show(label.gameObject, visible && open < 0.5f);
        foreach (GameObject text in printed)
        {
            Show(text, open > 0f);
        }
    }

    private static void Show(GameObject item, bool visible)
    {
        if (item.activeSelf != visible)
        {
            item.SetActive(visible);
        }
    }
}
