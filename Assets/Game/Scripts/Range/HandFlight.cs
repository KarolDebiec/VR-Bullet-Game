using UnityEngine;

// Flying a drone by hand. Squeeze the grip to grab a stick out of the air: from then on the way the hand has moved
// from that point is the way the drone flies, and the way the hand has twisted is the way it turns.
// A small move is a slow flight, and it keeps going until the hand comes back or lets go.
public class HandFlight : MonoBehaviour
{
    [Header("Hand")]
    public float deadZone = 0.015f;
    public float fullPush = 0.14f; // metres from the grab point for full speed
    public float turnDeadZone = 10f;
    public float fullTurn = 45f; // degrees of twist for the fastest turn

    [Header("Drone")]
    public float maxSpeed = 2.4f;
    public float acceleration = 7f;
    public float maxTurn = 90f;
    public float size = 0.22f;
    public Vector3 lowest = new Vector3(-3.5f, 0.4f, 1.2f);
    public Vector3 highest = new Vector3(3.5f, 3.4f, 9f);
    public Transform[] passes; // things the drone does not bump into

    [Header("Stick")]
    public Transform model; // the small drone on the hand
    public Transform grabMark;
    public LineRenderer arrow;
    public Vector3 modelOffset = new Vector3(0f, 0.08f, 0.02f);

    private static readonly RaycastHit[] hits = new RaycastHit[32];
    private Vector3 grabPoint;
    private Vector3 grabAngles;
    private Vector3 velocity;
    private Vector2 turning;
    private float yaw;

    public Vector3 Position { get; private set; }
    public float Pitch { get; private set; }
    public bool Holding { get; private set; }
    public bool Moving { get { return velocity != Vector3.zero || turning != Vector2.zero; } }
    public Quaternion View { get { return Quaternion.Euler(Pitch, yaw, 0f); } }

    // Leans into the flight, so the drone itself shows where it is going.
    public Quaternion Lean
    {
        get
        {
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * velocity;
            return Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(local.z * 9f, 0f, -local.x * 9f);
        }
    }

    public void Park(Vector3 position, float heading)
    {
        Position = position;
        yaw = heading;
        velocity = Vector3.zero;
        turning = Vector2.zero;
        Holding = false; // a grip that is still held grabs again from where the hand is now
    }

    public void Fly(ShootingRange range, float delta)
    {
        Transform hand = range.LeftHand;
        if (range.left.grip && !Holding)
        {
            grabPoint = hand.position;
            grabAngles = hand.eulerAngles;
            range.Buzz(true, 0.4f, 0.05f);
        }
        Holding = range.left.grip;
        Vector3 push = Vector3.zero;
        Vector2 twist = Vector2.zero;
        if (Holding)
        {
            push = hand.position - grabPoint;
            push = push.normalized * Mathf.Pow(Mathf.InverseLerp(deadZone, fullPush, push.magnitude), 1.4f);
            twist.x = Twist(Mathf.DeltaAngle(grabAngles.x, hand.eulerAngles.x));
            twist.y = Twist(Mathf.DeltaAngle(grabAngles.y, hand.eulerAngles.y));
        }
        velocity = Vector3.MoveTowards(velocity, Quaternion.Euler(0f, yaw, 0f) * push * maxSpeed, acceleration * delta);
        turning = Vector2.MoveTowards(turning, twist * maxTurn, maxTurn * 5f * delta);
        yaw += turning.y * delta;
        Pitch = Mathf.Clamp(Pitch + turning.x * delta, -60f, 80f);
        Position = Vector3.Max(lowest, Vector3.Min(highest, Slide(Position, velocity * delta)));
    }

    private float Twist(float angle)
    {
        return Mathf.Sign(angle) * Mathf.InverseLerp(turnDeadZone, fullTurn, Mathf.Abs(angle));
    }

    // Stops at walls and slides along them.
    private Vector3 Slide(Vector3 from, Vector3 move)
    {
        for (int i = 0; i < 2; i++)
        {
            float distance = move.magnitude;
            if (distance < 0.0001f)
            {
                break;
            }
            Vector3 direction = move / distance;
            int count = Physics.SphereCastNonAlloc(from, size, direction, hits, distance + 0.01f,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            float free = distance;
            Vector3 wall = Vector3.zero;
            for (int k = 0; k < count; k++)
            {
                // distance 0 means it is already touching, and it has to be able to leave
                if (hits[k].distance > 0f && hits[k].distance - 0.01f < free && hits[k].collider.CompareTag("Obstacle") && !Passes(hits[k].transform))
                {
                    free = Mathf.Max(0f, hits[k].distance - 0.01f);
                    wall = hits[k].normal;
                }
            }
            from += direction * free;
            if (wall == Vector3.zero)
            {
                break;
            }
            move = Vector3.ProjectOnPlane(direction * (distance - free), wall);
            velocity = Vector3.ProjectOnPlane(velocity, wall);
        }
        return from;
    }

    private bool Passes(Transform item)
    {
        return System.Array.IndexOf(passes, item) >= 0;
    }

    public void ShowStick(ShootingRange range, bool visible)
    {
        model.gameObject.SetActive(visible);
        grabMark.gameObject.SetActive(visible && Holding);
        arrow.enabled = visible && Holding;
        if (!visible)
        {
            return;
        }
        Transform hand = range.LeftHand;
        Vector3 offset = Quaternion.Euler(0f, hand.eulerAngles.y, 0f) * modelOffset;
        Vector3 twist = Holding ? hand.eulerAngles - grabAngles : Vector3.zero;
        model.SetPositionAndRotation(hand.position + offset, Quaternion.Euler(0f, twist.y, 0f) * Quaternion.Euler(twist.x, 0f, 0f));
        if (Holding)
        {
            grabMark.position = grabPoint + offset;
            arrow.SetPosition(0, grabPoint + offset);
            arrow.SetPosition(1, model.position);
        }
    }
}
