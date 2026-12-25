using UnityEngine;

// Speed Instructions: a lever, a slider and a wheel, each tied to one thing in the way.
// They spring back when let go and there is only one left hand, so the order and the timing are the puzzle.
public class LeversStation : RangeStation
{
    public RangeControl[] handles;
    public RangeTimeline timeline; // the recording, drawn out

    private RangeControl held;
    private RangeControl near;

    private void Awake()
    {
        foreach (RangeControl handle in handles)
        {
            handle.Prepare(handle.prop != null ? MakeGhost(handle.prop) : null);
        }
    }

    public override void Clear()
    {
        held = null;
        near = null;
        foreach (RangeControl handle in handles)
        {
            handle.Rest();
        }
    }

    // Between shots the handles move the real things, to find out what they do.
    public override void Live(float delta)
    {
        if (range.Phase == RangePhase.Ready)
        {
            Move(delta);
            foreach (RangeControl handle in handles)
            {
                handle.MoveProp();
            }
        }
    }

    public override void Begin()
    {
        base.Begin();
        foreach (RangeControl handle in handles)
        {
            handle.StartRecording();
        }
        if (timeline != null)
        {
            timeline.Clear();
            Draw(0f);
        }
    }

    public override void Rehearse(float time, float delta)
    {
        RangeControl before = held;
        Move(delta);
        if (held != before)
        {
            range.MainShot.track.Mark();
        }
        foreach (RangeControl handle in handles)
        {
            handle.Record(time);
        }
        if (timeline != null)
        {
            Draw(time);
        }
    }

    private void Draw(float time)
    {
        RangeShot shot = range.MainShot;
        for (int i = 0; i < handles.Length; i++)
        {
            timeline.Add(i, time, handles[i].Value);
        }
        timeline.Bullet(shot.flying ? time : shot.path.End);
        timeline.Now(time);
    }

    public override void Commit()
    {
        base.Commit();
        held = null;
        near = null;
        foreach (RangeControl handle in handles)
        {
            handle.Light(false);
        }
    }

    public override void Replay(float time)
    {
        foreach (RangeControl handle in handles)
        {
            handle.Replay(time);
        }
        if (timeline != null)
        {
            timeline.Now(time);
        }
    }

    private void Move(float delta)
    {
        Vector3 hand = range.LeftHand.position;
        if (held == null)
        {
            RangeControl closest = null;
            foreach (RangeControl handle in handles)
            {
                if (handle.Distance(hand) < handle.reach && (closest == null || handle.Distance(hand) < closest.Distance(hand)))
                {
                    closest = handle;
                }
            }
            if (closest != null && closest != near)
            {
                range.Buzz(true, 0.2f, 0.03f);
            }
            near = closest;
        }
        if (!range.left.grip)
        {
            held = null;
        }
        else if (range.LeftGripDown && near != null)
        {
            held = near;
            held.Grab(hand);
            range.Buzz(true, 0.6f, 0.05f);
        }
        foreach (RangeControl handle in handles)
        {
            handle.Move(handle == held, hand, delta);
            handle.Light(handle == held || (held == null && handle == near));
        }
    }

    public override string Status()
    {
        return range.Phase == RangePhase.Recording && held != null ? held.title : "";
    }

    public override string Tip()
    {
        if (range.Phase != RangePhase.Ready && range.Phase != RangePhase.Recording)
        {
            return "";
        }
        return held != null ? held.hint : near != null ? "Grip: hold " + near.title : "Reach for a handle";
    }
}
