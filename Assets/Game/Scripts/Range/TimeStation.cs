using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

// Everything that moves in this room has its own clock. The left hand points at one of them: the trigger stops it and keeps
// the time it would have spent, the grip gives that time to whatever it points at then, which runs twice as fast.
// The clocks are recorded with the shot, so the real shot sees the same moments again.
public class TimeStation : RangeStation
{
    [Header("Time")]
    public RangeMover[] movers;
    public bool steals = true; // off: things move, but nobody can stop them
    public float capacity = 5f; // seconds the device holds
    public float fast = 2f;
    public float cone = 9f; // how far beside a thing the hand can point, in degrees

    [Header("On the left hand")]
    public Transform device;
    public Vector3 deviceOffset = new Vector3(0f, 0.05f, 0.05f);
    public Vector3 deviceTurn;
    public Renderer[] dots;
    public Material dotEmpty;
    public Material dotFull;
    public TextMeshPro number;
    public LineRenderer pointer;

    [Header("On the thing it holds")]
    public TextMeshPro badge;
    public float badgeSize = 0.09f; // for each metre away
    public RangeTimeline timeline; // how fast every clock ran, drawn out. Not every room has one

    private const int Images = 2;
    private const float Sticks = 2f; // degrees, so that the choice does not flicker
    private const float ImageGap = 0.07f;
    private static readonly int inkProperty = Shader.PropertyToID("_Ink");
    private static readonly int glowProperty = Shader.PropertyToID("_EmissionColor");
    private static readonly Color green = new Color(0.05f, 0.85f, 0.3f, 1f);
    private static readonly Color frost = new Color(0.1f, 0.42f, 0.24f, 1f);

    private readonly List<RangeMover> steered = new List<RangeMover>();
    private readonly RangeTrack storedTrack = new RangeTrack();
    private RangeTrack[] tracks;
    private float[] rates;
    private Transform[][] images; // of a thing that runs fast, a moment ago
    private MaterialPropertyBlock marked;
    private RangeMover marking;
    private int markingLook;
    private RangeMover aimed;
    private RangeMover held;
    private float stored;
    private Transform head;
    private bool prepared;

    public float Stored { get { return stored; } }
    public RangeMover Aimed { get { return aimed; } }
    public RangeMover Held { get { return held; } }

    private void Prepare()
    {
        prepared = true;
        head = Camera.main.transform;
        marked = new MaterialPropertyBlock();
        tracks = new RangeTrack[movers.Length];
        rates = new float[movers.Length];
        images = new Transform[movers.Length][];
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i] = new RangeTrack();
            rates[i] = 1f;
            images[i] = new Transform[0];
            if (steals && movers[i].steered)
            {
                steered.Add(movers[i]);
                images[i] = new Transform[Images];
                for (int k = 0; k < Images; k++)
                {
                    images[i][k] = MakeDouble(movers[i].transform);
                }
            }
        }
    }

    public override void Clear()
    {
        if (!prepared)
        {
            Prepare();
        }
        stored = 0f;
        held = null;
        for (int i = 0; i < movers.Length; i++)
        {
            rates[i] = 1f;
            movers[i].Show(movers[i].waitsForShot ? 0f : ClockOf(i), 1f);
        }
        ShowState();
    }

    private float ClockOf(int i)
    {
        return movers[i].driver != null ? movers[i].driver.Clock : movers[i].Clock;
    }

    // Between shots the room goes on, and the device can be tried out.
    public override void Live(float delta)
    {
        if (range.Phase == RangePhase.Ready)
        {
            Work(delta, false);
        }
        ShowState();
    }

    public override void Begin()
    {
        base.Begin();
        stored = 0f;
        storedTrack.Clear();
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i].Clear();
        }
        Write(0f);
        if (timeline != null)
        {
            timeline.Clear();
        }
    }

    public override void Rehearse(float time, float delta)
    {
        Work(delta, true);
        Write(time);
        if (timeline != null)
        {
            for (int i = 0; i < steered.Count; i++)
            {
                timeline.Add(i, time, rates[System.Array.IndexOf(movers, steered[i])] / fast);
            }
            RangeShot shot = range.MainShot;
            timeline.Bullet(shot.flying ? time : shot.path.End);
            timeline.Now(time);
        }
    }

    private void Write(float time)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i].Add(time, new Vector3(movers[i].Clock, rates[i], 0f), Quaternion.identity);
        }
        storedTrack.Add(time, new Vector3(stored, 0f, 0f), Quaternion.identity);
    }

    public override void Commit()
    {
        base.Commit();
        held = null;
        aimed = null;
    }

    public override void Replay(float time)
    {
        Vector3 value;
        Quaternion none;
        for (int i = 0; i < movers.Length; i++)
        {
            tracks[i].Read(time, out value, out none);
            rates[i] = value.y;
            movers[i].Show(value.x, value.y * RangeTake.SpeedOf(this));
        }
        storedTrack.Read(time, out value, out none);
        stored = value.x;
        if (timeline != null)
        {
            timeline.Now(time);
        }
    }

    // The shot is over and everything stays as it was at that moment.
    public override void Finish(RangeTake take)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            movers[i].Show(movers[i].Clock, 0f);
        }
    }

    // ---------------------------------------------------------------- the left hand

    private void Work(float delta, bool recording)
    {
        for (int i = 0; i < movers.Length; i++)
        {
            rates[i] = movers[i].waitsForShot && !recording ? 0f : 1f;
        }
        if (steals)
        {
            Aim();
            Take(delta, recording);
        }
        for (int i = 0; i < movers.Length; i++)
        {
            RangeMover item = movers[i];
            if (item.driver != null)
            {
                int other = System.Array.IndexOf(movers, item.driver); // stands before it in the list
                rates[i] = rates[other];
                item.Show(item.driver.Clock, rates[i]);
            }
            else
            {
                item.Show(item.Clock + rates[i] * delta, item.waitsForShot && !recording ? 1f : rates[i]);
            }
        }
    }

    private void Take(float delta, bool recording)
    {
        bool stop = range.left.trigger;
        bool give = range.left.grip && !stop;
        if (!stop && !give)
        {
            held = null;
            return;
        }
        if (held == null)
        {
            if (aimed == null || !(range.LeftTriggerDown || range.LeftGripDown))
            {
                return;
            }
            held = aimed;
            range.Buzz(true, 0.6f, 0.05f);
            if (recording)
            {
                range.MainShot.track.Mark();
            }
        }
        int index = System.Array.IndexOf(movers, held);
        if (rates[index] == 0f)
        {
            return; // it has not started yet
        }
        float before = stored;
        if (stop && stored < capacity)
        {
            rates[index] = 0f;
            stored = Mathf.Min(capacity, stored + delta);
        }
        else if (give && stored > 0f)
        {
            rates[index] = fast;
            stored = Mathf.Max(0f, stored - delta * (fast - 1f));
        }
        if (Mathf.Ceil(before) != Mathf.Ceil(stored) || (before != stored && (stored <= 0f || stored >= capacity)))
        {
            range.Buzz(true, 0.35f, 0.03f); // one tick for every second
        }
    }

    // The thing closest to where the hand points, seen from the hand.
    private void Aim()
    {
        if (held != null)
        {
            aimed = held;
            return;
        }
        RangeMover before = aimed;
        aimed = null;
        float closest = cone;
        Vector3 from = range.LeftHand.position;
        foreach (RangeMover item in steered)
        {
            Bounds bounds = item.Bounds;
            Vector3 way = bounds.center - from;
            float size = Mathf.Atan(Mathf.Min(bounds.extents.x, bounds.extents.y) / way.magnitude) * Mathf.Rad2Deg;
            float angle = Mathf.Max(0f, Vector3.Angle(range.LeftHand.forward, way) - (item == before ? Sticks : 0f));
            // something small behind something big can still be chosen: the middle that is hit better wins
            float beside = angle < size ? angle / size - 1f : angle - size;
            if (beside < closest)
            {
                closest = beside;
                aimed = item;
            }
        }
        if (aimed != null && aimed != before)
        {
            range.Buzz(true, 0.2f, 0.03f);
        }
    }

    // ---------------------------------------------------------------- what the player sees

    // Green edges: chosen. Frosted with a pause sign: stopped. Arrows and doubles behind it: fast.
    private void ShowState()
    {
        if (device != null)
        {
            Transform hand = range.LeftHand;
            device.SetPositionAndRotation(hand.TransformPoint(deviceOffset), hand.rotation * Quaternion.Euler(deviceTurn));
        }
        if (!steals)
        {
            return;
        }
        ShowStock(stored, stored.ToString("0.0", CultureInfo.InvariantCulture) + " s");
        RangeMover changed = null;
        int look = 0;
        for (int i = 0; i < movers.Length; i++)
        {
            bool runs = !movers[i].waitsForShot || range.Phase != RangePhase.Ready;
            bool quick = steered.Contains(movers[i]) && rates[i] > 1.5f;
            if (steered.Contains(movers[i]) && runs && (quick || rates[i] < 0.5f))
            {
                changed = movers[i];
                look = quick ? 3 : 2;
            }
            for (int k = 0; k < images[i].Length; k++)
            {
                images[i][k].gameObject.SetActive(quick);
                if (quick)
                {
                    movers[i].Place(images[i][k], movers[i].Clock - ImageGap * (k + 1) * fast);
                }
            }
        }
        RangeMover shown = changed != null ? changed : aimed;
        Mark(shown, shown == null ? 0 : changed != null ? look : 1);
        pointer.enabled = aimed != null && (range.Phase == RangePhase.Ready || range.Phase == RangePhase.Recording);
        if (pointer.enabled)
        {
            pointer.SetPosition(0, device.position);
            pointer.SetPosition(1, aimed.Bounds.center);
        }
        badge.gameObject.SetActive(look > 0);
        if (look > 0)
        {
            Bounds bounds = changed.Bounds;
            Vector3 way = (head.position - bounds.center).normalized;
            Vector3 place = bounds.center + way * (Mathf.Min(bounds.extents.x, bounds.extents.z) + 0.25f);
            badge.text = look == 2 ? "II" : Mathf.Repeat(Time.time * 4f, 1f) < 0.5f ? ">>" : " >>";
            badge.transform.SetPositionAndRotation(place, Quaternion.LookRotation(place - head.position));
            badge.transform.localScale = Vector3.one * badgeSize * Vector3.Distance(head.position, place);
        }
    }

    protected void ShowStock(float amount, string words)
    {
        for (int i = 0; i < dots.Length; i++)
        {
            Material look = i < Mathf.CeilToInt(amount - 0.05f) ? dotFull : dotEmpty;
            if (dots[i].sharedMaterial != look)
            {
                dots[i].sharedMaterial = look;
            }
        }
        number.text = words;
    }

    private void Mark(RangeMover item, int look)
    {
        if (item == marking && look == markingLook)
        {
            return;
        }
        if (marking != null)
        {
            foreach (Renderer part in marking.Looks)
            {
                part.SetPropertyBlock(null);
            }
        }
        marking = item;
        markingLook = look;
        if (item == null)
        {
            return;
        }
        marked.Clear();
        marked.SetColor(inkProperty, green);
        marked.SetColor(glowProperty, look == 2 ? frost : Color.black);
        foreach (Renderer part in item.Looks)
        {
            part.SetPropertyBlock(marked);
        }
    }

    public override string Status()
    {
        if (!steals)
        {
            return "";
        }
        string words = "";
        for (int i = 0; i < movers.Length; i++)
        {
            if (steered.Contains(movers[i]) && (rates[i] < 0.5f || rates[i] > 1.5f))
            {
                words = movers[i].title + (rates[i] < 0.5f ? " stopped" : " twice as fast");
            }
        }
        return words;
    }

    public override string Tip()
    {
        if (!steals || (range.Phase != RangePhase.Ready && range.Phase != RangePhase.Recording))
        {
            return "";
        }
        if (aimed == null)
        {
            return "Point at something\nthat moves";
        }
        if (range.left.grip && stored <= 0f && held != null)
        {
            return aimed.title + "\nNo time left to give";
        }
        if (range.left.trigger && stored >= capacity)
        {
            return aimed.title + "\nThe glass is full";
        }
        return aimed.title + "\nTrigger: stop   Grip: speed up";
    }
}
