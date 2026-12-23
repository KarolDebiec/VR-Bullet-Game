using UnityEngine;

// A drone the left hand flies during the recording. It carries one object at a time.
public class CargoStation : RangeStation
{
    public Transform drone;
    public Transform[] cargo;
    public LineRenderer beam;
    public HandFlight flight = new HandFlight();
    public float grabRange = 1.3f;
    public float hang = 0.75f; // how far below the drone the cargo hangs
    public float liftSpeed = 4f;
    public float gravity = 6f;

    private readonly RangeTrack droneTrack = new RangeTrack();
    private RangeTrack[] tracks;
    private Vector3 droneHome;
    private Quaternion droneHomeRotation;
    private Vector3[] homes;
    private float[] fall;
    private float[] rest;
    private int carried = -1;
    private int lastCarried = -1;

    private void Awake()
    {
        droneHome = drone.position;
        droneHomeRotation = drone.rotation;
        homes = new Vector3[cargo.Length];
        fall = new float[cargo.Length];
        rest = new float[cargo.Length];
        tracks = new RangeTrack[cargo.Length];
        for (int i = 0; i < cargo.Length; i++)
        {
            homes[i] = cargo[i].position;
            tracks[i] = new RangeTrack();
        }
    }

    public override void Clear()
    {
        droneTrack.Clear();
        drone.SetPositionAndRotation(droneHome, droneHomeRotation);
        flight.Park(drone);
        for (int i = 0; i < cargo.Length; i++)
        {
            tracks[i].Clear();
            cargo[i].position = homes[i];
            rest[i] = homes[i].y;
            fall[i] = 0f;
        }
        carried = -1;
        lastCarried = -1;
        beam.enabled = false;
    }

    public override void Rehearse(float time, float delta)
    {
        flight.Fly(range, drone, delta);
        if (range.LeftTriggerDown)
        {
            if (carried >= 0)
            {
                rest[carried] = LandingHeight(cargo[carried]);
                carried = -1;
            }
            else
            {
                carried = Closest();
            }
        }
        for (int i = 0; i < cargo.Length; i++)
        {
            Vector3 position = cargo[i].position;
            if (i == carried)
            {
                position = Vector3.MoveTowards(position, drone.position + Vector3.down * hang, liftSpeed * delta);
                fall[i] = 0f;
            }
            else if (position.y > rest[i])
            {
                fall[i] += gravity * delta;
                position.y = Mathf.Max(rest[i], position.y - fall[i] * delta);
            }
            cargo[i].position = position;
            tracks[i].Add(time, position, Quaternion.identity, i == carried);
        }
        droneTrack.Add(time, drone.position, drone.rotation);
        DrawBeam(carried);
    }

    public override void Replay(float time)
    {
        if (droneTrack.Empty)
        {
            return;
        }
        Vector3 position;
        Quaternion rotation;
        droneTrack.Read(time, out position, out rotation);
        drone.SetPositionAndRotation(position, rotation);
        int held = -1;
        for (int i = 0; i < cargo.Length; i++)
        {
            if (tracks[i].Read(time, out position, out rotation))
            {
                held = i;
            }
            cargo[i].position = position;
        }
        DrawBeam(held);
    }

    public override string Status()
    {
        return lastCarried >= 0 ? "Carrying" : Closest() >= 0 ? "In reach" : "";
    }

    private int Closest()
    {
        int closest = -1;
        float distance = grabRange;
        for (int i = 0; i < cargo.Length; i++)
        {
            float current = Vector3.Distance(cargo[i].position, drone.position + Vector3.down * hang);
            if (current < distance)
            {
                closest = i;
                distance = current;
            }
        }
        return closest;
    }

    private float LandingHeight(Transform item)
    {
        BoxCollider box = item.GetComponent<BoxCollider>();
        Vector3 half = Vector3.Scale(box.size, item.lossyScale) * 0.5f;
        Vector3 inner = new Vector3(half.x * 0.9f, 0.01f, half.z * 0.9f);
        Physics.SyncTransforms();
        float height = half.y;
        foreach (RaycastHit hit in Physics.BoxCastAll(item.position, inner, Vector3.down, Quaternion.identity,
            10f, Physics.AllLayers, QueryTriggerInteraction.Collide))
        {
            if (hit.collider != box && hit.distance > 0f && hit.collider.CompareTag("Obstacle"))
            {
                height = Mathf.Max(height, hit.point.y + half.y);
            }
        }
        return Mathf.Min(height, item.position.y);
    }

    private void DrawBeam(int item)
    {
        lastCarried = item;
        beam.enabled = item >= 0;
        if (item >= 0)
        {
            beam.SetPosition(0, drone.position);
            beam.SetPosition(1, cargo[item].position);
        }
    }
}
