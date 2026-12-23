using System.Collections.Generic;
using UnityEngine;

// Where something was at every moment of a recording.
public class RangeTrack
{
    private readonly List<float> times = new List<float>();
    private readonly List<Vector3> positions = new List<Vector3>();
    private readonly List<Quaternion> rotations = new List<Quaternion>();
    private readonly List<bool> flags = new List<bool>();

    public bool Empty { get { return times.Count == 0; } }
    public float Start { get { return Empty ? 0f : times[0]; } }
    public float End { get { return Empty ? 0f : times[times.Count - 1]; } }

    public void Clear()
    {
        times.Clear();
        positions.Clear();
        rotations.Clear();
        flags.Clear();
    }

    public void Add(float time, Vector3 position, Quaternion rotation, bool flag = false)
    {
        times.Add(time);
        positions.Add(position);
        rotations.Add(rotation);
        flags.Add(flag);
    }

    // Returns the flag that was stored with the pose.
    public bool Read(float time, out Vector3 position, out Quaternion rotation)
    {
        int next = times.BinarySearch(time);
        if (next < 0)
        {
            next = ~next;
        }
        next = Mathf.Min(next, times.Count - 1);
        int previous = Mathf.Max(next - 1, 0);
        float part = Mathf.InverseLerp(times[previous], times[next], time);
        position = Vector3.Lerp(positions[previous], positions[next], part);
        rotation = Quaternion.Slerp(rotations[previous], rotations[next], part);
        return flags[next];
    }
}

// One bullet: recorded while a hand steers it, then played back.
public class RangeShot
{
    public readonly RangeTrack path = new RangeTrack();
    public bool leftHand;
    public Transform hand; // empty for a split branch, which keeps its direction
    public RangeShot parent; // the bullet a branch split off from
    public Vector3 position;
    public Quaternion rotation;
    public float distanceLeft;
    public float nextDot;
    public bool flying;

    public GameObject bullet;
    public LineController line;
    public bool done;
    public bool stopped; // it hit something before the end of its path
    public Collider target; // what it hit, if that was a target
    public float hitTime;
}
