using UnityEngine;

// A room where things move by themselves, each on its own clock.
// Usually the clocks are recorded with the shot, so the real shot sees the same moments again.
// In a room that goes on nothing is turned back. There it is the moment the trigger is let go that counts.
public class MovingStation : RangeStation
{
    [Header("What moves")]
    public RangeMover[] movers;
    public bool goesOn;

    protected float[] rates; // how fast every clock runs right now

    private const float LetsGo = 0.6f; // how far a handle has to come before it releases something

    private RangeTrack[] tracks;
    private int[] leads; // whose clock it runs on, usually its own
    private bool[] begun; // for everything that waits for a hit or a handle
    private float[] begunAt;
    private bool[] fallen; // targets that walk stop when they are hit

    protected virtual void Prepare()
    {
        int count = movers.Length;
        rates = new float[count];
        tracks = new RangeTrack[count];
        leads = new int[count];
        begun = new bool[count];
        begunAt = new float[count];
        fallen = new bool[count];
        for (int i = 0; i < count; i++)
        {
            tracks[i] = new RangeTrack();
            leads[i] = i;
            while (movers[leads[i]].driver != null)
            {
                leads[i] = System.Array.IndexOf(movers, movers[leads[i]].driver);
            }
        }
    }

    public override void Clear()
    {
        bool first = rates == null;
        if (first)
        {
            Prepare();
        }
        for (int i = 0; i < movers.Length; i++)
        {
            if (goesOn && !first && !movers[leads[i]].waitsForShot)
            {
                continue;
            }
            rates[i] = 1f;
            if (!goesOn || first)
            {
                begun[i] = false;
                fallen[i] = false;
            }
            movers[i].Show(Waits(leads[i], false) ? 0f : movers[leads[i]].Clock, 1f);
        }
        Physics.SyncTransforms();
    }

    // Whether it still stands at its start.
    private bool Waits(int i, bool shooting)
    {
        RangeMover item = movers[i];
        return (item.waitsForShot && !shooting) || ((item.startedBy != null || item.releasedBy != null) && !begun[i]);
    }

    public override void Live(float delta)
    {
        if (goesOn)
        {
            Work(delta, range.Phase != RangePhase.Ready || range.LeftTake.phase != RangePhase.Ready, false);
        }
        else if (range.Phase == RangePhase.Ready)
        {
            Work(delta, false, false);
        }
    }

    public override void Begin()
    {
        base.Begin();
        if (goesOn)
        {
            return;
        }
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i].Clear();
            begun[i] = false;
            fallen[i] = false;
            if (Waits(leads[i], true))
            {
                movers[i].Show(0f, 1f);
            }
        }
        Write(0f);
    }

    public override void Rehearse(float time, float delta)
    {
        if (!goesOn)
        {
            Work(delta, true, true);
            Write(time);
        }
    }

    private void Write(float time)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i].Add(time, new Vector3(movers[i].Clock, rates[i], 0f), Quaternion.identity);
        }
    }

    public override void Replay(float time)
    {
        if (goesOn)
        {
            return;
        }
        float speed = RangeTake.SpeedOf(range.Station);
        for (int i = 0; i < movers.Length; i++)
        {
            float clock = ClockAt(leads[i], time, out rates[i]);
            if (!fallen[i])
            {
                movers[i].Show(clock, rates[i] * speed);
            }
        }
    }

    private float ClockAt(int i, float time, out float rate)
    {
        if (movers[i].startedBy != null)
        {
            rate = begun[i] ? 1f : 0f;
            return begun[i] ? Mathf.Max(0f, time - begunAt[i]) : 0f;
        }
        Vector3 value;
        Quaternion none;
        tracks[i].Read(time, out value, out none);
        rate = value.y;
        float after = time - tracks[i].End;
        if (after <= 0f || Waits(i, true))
        {
            return value.x;
        }
        rate = 1f; // the recording is over and the branches of a split still fly, so the room goes on as usual
        return value.x + after;
    }

    // The shot is over and everything stays as it was at that moment.
    public override void Finish(RangeTake take)
    {
        for (int i = 0; i < movers.Length && !goesOn; i++)
        {
            if (!fallen[i])
            {
                movers[i].Show(movers[i].Clock, 0f);
            }
        }
    }

    public override void Struck(Collider item, RangeTake take)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            if (movers[i].startedBy == item && !begun[i])
            {
                begun[i] = true;
                begunAt[i] = take.clock;
                movers[i].Show(0f, 1f);
            }
            fallen[i] |= movers[i].transform == item.transform;
        }
    }

    public override void Restored(Collider item)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            if (movers[i].startedBy == item)
            {
                begun[i] = false;
                movers[i].Show(0f, 1f);
            }
            if (movers[i].transform == item.transform)
            {
                fallen[i] = false;
            }
        }
    }

    // Lets the time of this frame pass. Shooting means that a shot is on its way.
    private void Work(float delta, bool shooting, bool recording)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            Release(i, shooting);
            rates[i] = Waits(i, shooting) || fallen[i] ? 0f : 1f;
        }
        Steer(delta, recording);
        for (int i = 0; i < movers.Length; i++)
        {
            if (leads[i] == i && !fallen[i])
            {
                movers[i].Show(movers[i].Clock + rates[i] * delta, Waits(i, shooting) ? 1f : rates[i]);
            }
        }
        for (int i = 0; i < movers.Length; i++)
        {
            if (leads[i] != i && !fallen[i])
            {
                rates[i] = rates[leads[i]];
                movers[i].Show(movers[leads[i]].Clock, Waits(leads[i], shooting) ? 1f : rates[i]);
            }
        }
        Physics.SyncTransforms(); // lasers and bullets look for these things in the same frame
    }

    // Pulling its handle lets it go. Between shots it goes back when it has come to the end, to be tried again.
    private void Release(int i, bool shooting)
    {
        RangeControl handle = movers[i].releasedBy;
        if (handle == null)
        {
            return;
        }
        if (!begun[i])
        {
            begun[i] = handle.Value >= LetsGo;
        }
        else if (!shooting && handle.Value <= 0f && movers[i].Clock > movers[i].Length + 1f)
        {
            begun[i] = false;
            movers[i].Show(0f, 1f);
        }
    }

    // The left hand's say in how fast the clocks run.
    protected virtual void Steer(float delta, bool recording) { }
}
