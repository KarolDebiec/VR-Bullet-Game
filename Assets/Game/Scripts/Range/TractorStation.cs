using UnityEngine;

// A laser in the left hand, and a bullet that turns towards the point it touches.
// The right hand only fires: the shot leaves dead straight and from then on it chases the red dot.
// The laser looks through bars, the bullet has to find the gap.
public class TractorStation : RangeStation
{
    public Transform emitter; // sits on the left hand
    public LineRenderer laser;
    public Transform dot; // where the laser touches something
    public Transform[] seeThrough;
    public Vector3 emitterOffset = new Vector3(0f, 0.03f, 0.08f);
    public float laserLength = 30f;
    public float turnSpeed = 130f; // degrees per second
    public float dotSize = 0.012f; // for each metre away from the eyes, so it looks the same everywhere
    public float smallestDot = 0.03f;

    private const float Depth = 0.05f; // a recorded path ends inside the thing it is meant to hit

    private static readonly RaycastHit[] hits = new RaycastHit[32];
    private Transform head;
    private Vector3 point;
    private bool touching;

    public bool Touching { get { return touching; } }
    public Vector3 Point { get { return point; } }

    private void Awake()
    {
        head = Camera.main.transform;
    }

    public override void Live(float delta)
    {
        Aim();
    }

    public override void Rehearse(float time, float delta)
    {
        RangeShot shot = range.MainShot;
        if (!shot.flying || !touching)
        {
            return;
        }
        Vector3 goal = point + emitter.forward * Depth;
        Vector3 way = goal - shot.position;
        float distance = way.magnitude;
        float speed = range.Station.flightSpeed;
        if (distance <= speed * delta)
        {
            shot.position = goal;
            shot.distanceLeft = 0f; // it arrived
            range.Buzz(true, 0.6f, 0.06f);
            return;
        }
        Vector3 heading = shot.rotation * Vector3.forward;
        // close to the dot it has to turn faster, or it would circle around it
        float needed = 2.2f * speed * Mathf.Sin(Mathf.Min(Vector3.Angle(heading, way), 90f) * Mathf.Deg2Rad) / distance * Mathf.Rad2Deg;
        heading = Vector3.RotateTowards(heading, way, Mathf.Max(turnSpeed, needed) * Mathf.Deg2Rad * delta, 0f);
        shot.rotation = Quaternion.LookRotation(heading);
    }

    private void Aim()
    {
        Transform hand = range.LeftHand;
        emitter.SetPositionAndRotation(hand.TransformPoint(emitterOffset), hand.rotation);
        Vector3 from = emitter.position;
        int count = Physics.RaycastNonAlloc(from, emitter.forward, hits, laserLength, Physics.AllLayers, QueryTriggerInteraction.Collide);
        float closest = laserLength;
        touching = false;
        for (int i = 0; i < count; i++)
        {
            Collider other = hits[i].collider;
            if (hits[i].distance < closest && (other.CompareTag("Target") || other.CompareTag("Obstacle") || other.CompareTag("Protected"))
                && System.Array.IndexOf(seeThrough, other.transform) < 0)
            {
                closest = hits[i].distance;
                touching = true;
            }
        }
        point = from + emitter.forward * closest;
        laser.SetPosition(0, from);
        laser.SetPosition(1, point);
        dot.gameObject.SetActive(touching);
        dot.position = point;
        dot.localScale = Vector3.one * Mathf.Max(smallestDot, Vector3.Distance(head.position, point) * dotSize);
    }

    public override string Status()
    {
        return range.Phase != RangePhase.Recording ? "" : touching ? "Follows the laser" : "Straight on";
    }

    public override string Tip()
    {
        return range.Phase == RangePhase.Ready ? "Point the laser,\nthe bullet follows its dot" : "";
    }
}
