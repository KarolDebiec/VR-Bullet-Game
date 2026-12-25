using TMPro;
using UnityEngine;

// Hangs in front of whatever stands between a pistol and the target it is pointed at, for as long as a straight shot would
// end there, with a line from the muzzle to it. It is gone as soon as any part of the target can be reached, and while a
// shot is on its way. Where the target has to be found first, the sign only shows where the line ends that is being aimed.
public class BlockedSign : MonoBehaviour
{
    public RangeRoom range;
    public bool leftHand;
    public TextMeshPro word;
    public LineRenderer line; // the straight way, up to where it ends
    public bool hidden; // the room does not say where its target is
    public Transform outside; // the walls around the room. Every shot ends there, so they need no sign
    public string blockedWord = "BLOCKED";
    public string sparedWord = "NOT ME"; // on something that must not be hit
    public float size = 0.3f; // for every metre it is away, so it always looks equally big

    private const float InFront = 0.09f;
    private const float FadeTime = 0.12f;
    private const float SparedSize = 0.6f; // it should not hide who it is about
    private const float Far = 15f;
    private static readonly RaycastHit[] hits = new RaycastHit[32];
    private static readonly Vector2[] parts = { Vector2.zero, new Vector2(0f, 0.75f), new Vector2(0f, -0.75f), new Vector2(0.75f, 0f), new Vector2(-0.75f, 0f) };

    private Transform head;
    private Vector3 place;
    private float wanted;
    private float shown;

    public bool Blocked { get; private set; }

    private void Start()
    {
        head = Camera.main.transform;
        transform.localScale = Vector3.zero;
        line.enabled = false;
    }

    private void LateUpdate()
    {
        RangeTake take = leftHand ? range.LeftTake : range.RightTake;
        Blocked = take.phase == RangePhase.Ready && range.CanFire(leftHand) && Look(take);
        shown = Mathf.MoveTowards(shown, Blocked ? 1f : 0f, Time.deltaTime / FadeTime);
        transform.localScale = Vector3.one * wanted * shown;
        line.enabled = shown > 0f;
        if (shown > 0f)
        {
            transform.SetPositionAndRotation(place, Quaternion.LookRotation(place - head.position));
            line.SetPosition(0, take.Muzzle);
            line.SetPosition(1, Vector3.Lerp(take.Muzzle, place, shown));
        }
    }

    // Whether no part of the target can be reached in a straight line.
    private bool Look(RangeTake take)
    {
        Vector3 from = take.Muzzle;
        RaycastHit first = new RaycastHit();
        if (hidden)
        {
            Vector3 aim = take.Aim * Vector3.forward;
            return !Reach(from, from + aim * Far, out first) && first.transform != outside && Show(first, aim);
        }
        Collider target = Meant(take);
        if (target == null)
        {
            return false;
        }
        Bounds bounds = target.bounds;
        Vector3 across = Vector3.Cross(Vector3.up, bounds.center - from).normalized;
        float wide = Mathf.Min(bounds.extents.x, bounds.extents.z);
        for (int i = 0; i < parts.Length; i++)
        {
            Vector3 goal = bounds.center + across * parts[i].x * wide + Vector3.up * parts[i].y * bounds.extents.y;
            RaycastHit hit;
            if (Reach(from, goal, out hit))
            {
                return false;
            }
            if (i == 0)
            {
                first = hit;
            }
        }
        return Show(first, (bounds.center - from).normalized);
    }

    private bool Show(RaycastHit first, Vector3 way)
    {
        bool spared = first.collider.CompareTag("Protected");
        word.text = spared ? sparedWord : blockedWord;
        place = first.point - way * InFront;
        wanted = size * Vector3.Distance(head.position, place) * (spared ? SparedSize : 1f);
        return true;
    }

    // The target closest to where the pistol points.
    private Collider Meant(RangeTake take)
    {
        Vector3 aim = take.Aim * Vector3.forward;
        Collider best = null;
        float smallest = float.PositiveInfinity;
        foreach (Collider target in range.Targets)
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                continue;
            }
            float angle = Vector3.Angle(aim, target.bounds.center - take.Muzzle);
            if (angle < smallest)
            {
                smallest = angle;
                best = target;
            }
        }
        return best;
    }

    // The same box and the same rules as the real bullet.
    private bool Reach(Vector3 from, Vector3 goal, out RaycastHit first)
    {
        first = new RaycastHit();
        Vector3 way = goal - from;
        int count = Physics.BoxCastNonAlloc(from, range.bulletSize * 0.5f, way.normalized, hits, Quaternion.LookRotation(way),
            way.magnitude, Physics.AllLayers, QueryTriggerInteraction.Collide);
        float closest = Mathf.Infinity;
        for (int i = 0; i < count; i++)
        {
            Collider other = hits[i].collider;
            if (hits[i].distance < closest && range.Station.Stops(other)
                && (other.CompareTag("Obstacle") || other.CompareTag("Protected") || other.CompareTag("Target")))
            {
                closest = hits[i].distance;
                first = hits[i];
            }
        }
        return first.collider == null || first.collider.CompareTag("Target");
    }
}
