using System.Globalization;
using UnityEngine;

// A drone that carries one thing at a time and has nothing to do with the pistol, like the second gun of Dual Shots.
// The left hand flies a green double of it from its place on the floor. Every move, pickup and drop is added to its track,
// and time only runs while something moves or the hand holds on, so the flight can be built up in pieces.
// One button sends the real drone along the track, another one clears it. What the real drone did stays that way,
// however many shots are fired.
public class CargoStation : RangeStation
{
    public Transform drone;
    public Transform[] cargo;
    public LineRenderer beam;
    public LineRenderer planBeam;
    public Material lineMaterial;
    public HandFlight flight;
    public float grabRange = 1.3f;
    public float hang = 0.75f; // how far below the drone the cargo hangs
    public float liftSpeed = 4f;
    public float gravity = 6f;

    private const float SamePlace = 0.03f;

    private readonly RangeTrack droneTrack = new RangeTrack();
    private readonly RaycastHit[] below = new RaycastHit[32];
    private RangeTrack[] tracks;
    private Transform droneGhost;
    private Transform[] ghosts;
    private BulletTrack line;
    private Vector3 droneHome;
    private Quaternion droneHomeTurn;
    private Vector3[] homes;
    private Vector3[] halves;
    private float[] fall;
    private float[] rest;
    private int carried = -1;
    private int realCarried = -1;
    private bool moving;
    private float length; // of the track, in seconds
    private float clock; // of the real drone
    private float flown;

    public bool Running { get; private set; }
    public float Length { get { return length; } }
    public float Clock { get { return clock; } }

    private void Awake()
    {
        droneHome = drone.position;
        droneHomeTurn = drone.rotation;
        droneGhost = MakeGhost(drone);
        int count = cargo.Length;
        ghosts = new Transform[count];
        homes = new Vector3[count];
        halves = new Vector3[count];
        fall = new float[count];
        rest = new float[count];
        tracks = new RangeTrack[count];
        for (int i = 0; i < count; i++)
        {
            ghosts[i] = MakeGhost(cargo[i]);
            homes[i] = cargo[i].position;
            halves[i] = Vector3.Scale(cargo[i].GetComponent<BoxCollider>().size, cargo[i].lossyScale) * 0.5f;
            tracks[i] = new RangeTrack();
        }
    }

    private void OnEnable()
    {
        ClearTrack();
    }

    public override void Leave()
    {
        ClearTrack();
        Destroy(line.gameObject);
    }

    // The shot does not touch the drone.
    public override void Begin() { }
    public override void Commit() { }

    public override void Live(float delta)
    {
        if (range.LeftSecondaryDown)
        {
            ClearTrack();
            range.Buzz(true, 0.3f, 0.08f);
        }
        Record(delta);
        if (range.LeftPrimaryDown && length > 0f)
        {
            Running = true;
            clock = 0f;
            flown = 0f;
            Place(0f);
            range.Buzz(true, 0.8f, 0.08f);
        }
        if (Running)
        {
            clock = Mathf.Min(clock + delta * RangeTake.SpeedOf(this), length);
            Place(clock);
            Running = clock < length;
        }
        ShowPlan();
    }

    private void ClearTrack()
    {
        if (line == null)
        {
            line = Instantiate(range.track, range.transform);
            line.Paint(lineMaterial);
        }
        line.Clear();
        droneTrack.Clear();
        flight.Park(droneHome, droneHomeTurn.eulerAngles.y);
        carried = -1;
        length = 0f;
        moving = false;
        for (int i = 0; i < cargo.Length; i++)
        {
            tracks[i].Clear();
            ghosts[i].position = homes[i];
            rest[i] = homes[i].y;
            fall[i] = 0f;
        }
        Remember();
        Running = false;
        clock = 0f;
        flown = 0f;
        Place(0f);
        ShowPlan();
    }

    // ---------------------------------------------------------------- the plan

    private void Record(float delta)
    {
        flight.Fly(range, delta);
        if (range.LeftTriggerDown)
        {
            Claw();
        }
        if (flight.Holding || flight.Moving || moving)
        {
            length += delta;
            MoveCargo(delta);
            Remember();
        }
    }

    private void Claw()
    {
        int before = carried;
        if (carried >= 0)
        {
            rest[carried] = LandingHeight(carried);
            carried = -1;
        }
        else
        {
            carried = Closest();
        }
        if (carried != before)
        {
            moving = true;
            line.Mark();
            range.Buzz(true, 0.6f, 0.06f);
        }
    }

    private void MoveCargo(float delta)
    {
        moving = false;
        for (int i = 0; i < cargo.Length; i++)
        {
            Vector3 position = ghosts[i].position;
            if (i == carried)
            {
                position = Vector3.MoveTowards(position, flight.Position + Vector3.down * hang, liftSpeed * delta);
                fall[i] = 0f;
            }
            else if (position.y > rest[i])
            {
                fall[i] += gravity * delta;
                position.y = Mathf.Max(rest[i], position.y - fall[i] * delta);
            }
            moving |= position != ghosts[i].position;
            ghosts[i].position = position;
        }
    }

    private void Remember()
    {
        droneGhost.SetPositionAndRotation(flight.Position, flight.Lean);
        droneTrack.Add(length, flight.Position, flight.Lean);
        line.Add(flight.Position, length);
        for (int i = 0; i < cargo.Length; i++)
        {
            tracks[i].Add(length, ghosts[i].position, Quaternion.identity, i == carried);
        }
    }

    // A double is only there while it is somewhere else than the real thing.
    private void ShowPlan()
    {
        ShowApart(droneGhost, drone);
        for (int i = 0; i < cargo.Length; i++)
        {
            ShowApart(ghosts[i], cargo[i]);
        }
        Draw(planBeam, droneGhost, carried >= 0 && ghosts[carried].gameObject.activeSelf ? ghosts[carried] : null);
        Draw(beam, drone, realCarried >= 0 ? cargo[realCarried] : null);
    }

    private static void ShowApart(Transform ghost, Transform real)
    {
        ghost.gameObject.SetActive(Vector3.Distance(ghost.position, real.position) > SamePlace);
    }

    private int Closest()
    {
        int closest = -1;
        float distance = grabRange;
        for (int i = 0; i < ghosts.Length; i++)
        {
            float current = Vector3.Distance(ghosts[i].position, flight.Position + Vector3.down * hang);
            if (current < distance)
            {
                closest = i;
                distance = current;
            }
        }
        return closest;
    }

    // What a dropped crate comes to rest on: something in the room, or another green crate.
    private float LandingHeight(int item)
    {
        Vector3 from = ghosts[item].position;
        Vector3 half = halves[item];
        float height = half.y;
        Vector3 inner = new Vector3(half.x * 0.9f, 0.01f, half.z * 0.9f);
        int count = Physics.BoxCastNonAlloc(from, inner, Vector3.down, below, Quaternion.identity, 10f,
            Physics.AllLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            if (below[i].distance > 0f && below[i].collider.CompareTag("Obstacle")
                && System.Array.IndexOf(cargo, below[i].transform) < 0)
            {
                height = Mathf.Max(height, below[i].point.y + half.y);
            }
        }
        for (int i = 0; i < ghosts.Length; i++)
        {
            Vector3 apart = ghosts[i].position - from;
            float top = ghosts[i].position.y + halves[i].y;
            if (i != item && top <= from.y && Mathf.Abs(apart.x) < halves[i].x + inner.x && Mathf.Abs(apart.z) < halves[i].z + inner.z)
            {
                height = Mathf.Max(height, top + half.y);
            }
        }
        return Mathf.Min(height, from.y);
    }

    // ---------------------------------------------------------------- the real drone

    private void Place(float time)
    {
        Vector3 position;
        Quaternion rotation;
        droneTrack.Read(time, out position, out rotation);
        flown += Vector3.Distance(drone.position, position);
        flown = time <= 0f ? 0f : flown;
        drone.SetPositionAndRotation(position, rotation);
        line.Show(flown, false);
        realCarried = -1;
        for (int i = 0; i < cargo.Length; i++)
        {
            if (tracks[i].Read(time, out position, out rotation))
            {
                realCarried = i;
            }
            cargo[i].position = position;
        }
    }

    private static void Draw(LineRenderer line, Transform from, Transform to)
    {
        line.enabled = to != null;
        if (to != null)
        {
            line.SetPosition(0, from.position);
            line.SetPosition(1, to.position);
        }
    }

    // ---------------------------------------------------------------- what the player reads

    public override string Board(string shot)
    {
        string track = length.ToString("0.0", CultureInfo.InvariantCulture) + " s";
        string state = flight.Holding ? "recording " + track
            : Running ? "running"
            : length <= 0f ? "ready"
            : clock > 0f ? "done, X runs it again"
            : track + " recorded, X runs it";
        return "Drone: " + state + "  |  Pistol: " + (shot == "" ? "ready" : shot);
    }

    public override string Tip()
    {
        string claw = carried >= 0 ? "Trigger: drop" : Closest() >= 0 ? "Trigger: pick up" : "";
        if (flight.Holding)
        {
            return claw == "" ? "Fly over a crate" : claw;
        }
        string fly = length > 0f ? "Grip: fly on\nX: run   Y: clear" : "Grip: grab the drone";
        return claw == "" ? fly : claw + "\n" + fly;
    }

    private void LateUpdate()
    {
        flight.ShowStick(range, true);
    }
}
