using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The path of the bullet is what does the work. While the left trigger is held the piece being drawn is charged.
// The real bullet flies through everything it is meant for, and when it is done all charged pieces turn into a laser at once.
// So it does not matter who stood there when the path was drawn, only who stands there at the end.
public class LaserStation : TimeStation
{
    [Header("Laser")]
    public float energy = 4f; // metres it can charge
    public bool chargesItself; // the whole path is charged, the left hand is needed for something else
    public float thickness = 0.03f;
    public float glowTime = 1.6f;
    public float afterglow = 0.25f;

    private struct Piece
    {
        public float from; // seconds into the recording
        public float to;
    }

    private static readonly Collider[] touched = new Collider[32];
    private readonly List<Piece> pieces = new List<Piece>();
    private float left;
    private float distanceLeft;
    private bool charging;
    private float glow;

    public override bool BurnsBranches { get { return chargesItself; } }
    public float EnergyLeft { get { return left; } }
    public bool Charging { get { return charging; } }

    public override void Clear()
    {
        base.Clear();
        left = energy;
        charging = false;
        SetGlow(0f);
    }

    public override void Live(float delta)
    {
        base.Live(delta);
        if (glow > afterglow)
        {
            SetGlow(Mathf.MoveTowards(glow, afterglow, delta / glowTime));
        }
        if (!steals && !chargesItself)
        {
            float shown = range.Phase == RangePhase.Ready ? energy : left;
            ShowStock(shown, shown.ToString("0.0", CultureInfo.InvariantCulture) + " m");
        }
    }

    public override void Begin()
    {
        base.Begin();
        pieces.Clear();
        left = energy;
        charging = false;
        distanceLeft = range.MainShot.distanceLeft;
    }

    public override void Rehearse(float time, float delta)
    {
        base.Rehearse(time, delta);
        RangeShot shot = range.MainShot;
        float step = distanceLeft - shot.distanceLeft;
        distanceLeft = shot.distanceLeft;
        bool now = shot.flying && (chargesItself || (range.left.trigger && left > 0f));
        if (now != charging)
        {
            charging = now;
            shot.track.Charge(now);
            if (now)
            {
                pieces.Add(new Piece { from = time - delta, to = time });
            }
            if (!chargesItself)
            {
                range.Buzz(true, now ? 0.6f : 0.3f, 0.05f);
            }
        }
        if (!now)
        {
            return;
        }
        Piece piece = pieces[pieces.Count - 1];
        piece.to = time;
        pieces[pieces.Count - 1] = piece;
        if (!chargesItself)
        {
            left = Mathf.Max(0f, left - step);
            range.Buzz(true, 0.12f, 0.02f);
        }
    }

    public override void Commit()
    {
        base.Commit();
        charging = false;
    }

    public override bool Stops(Collider other)
    {
        return other.CompareTag("Obstacle");
    }

    public override void Finish(RangeTake take)
    {
        base.Finish(take);
        bool any = false;
        foreach (Piece piece in pieces)
        {
            any |= piece.from < take.Shot.ended;
            Burn(take, take.Shot, piece.from, piece.to);
        }
        for (int i = 1; i < take.Shots.Count && chargesItself; i++)
        {
            Burn(take, take.Shots[i], take.Shots[i].path.Start, take.Shots[i].path.End);
        }
        if (any)
        {
            SetGlow(1f);
            range.Buzz(true, 1f, 0.2f);
            range.Buzz(false, 1f, 0.2f);
        }
    }

    // Hits everything that stands on this piece of the way, as far as the bullet got.
    private void Burn(RangeTake take, RangeShot shot, float from, float to)
    {
        Vector3 before;
        Quaternion turn;
        to = Mathf.Min(to, shot.ended);
        shot.path.Read(from, out before, out turn);
        for (float time = from; time < to;)
        {
            time = Mathf.Min(time + 0.02f, to);
            Vector3 next;
            shot.path.Read(time, out next, out turn);
            int count = Physics.OverlapCapsuleNonAlloc(before, next, thickness, touched, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (touched[i].CompareTag("Target") || touched[i].CompareTag("Protected"))
                {
                    take.Strike(touched[i], next, turn);
                }
            }
            before = next;
        }
    }

    private void SetGlow(float value)
    {
        glow = value;
        foreach (RangeShot shot in range.RightTake.Shots)
        {
            if (shot.track != null)
            {
                shot.track.Light(value);
            }
        }
    }

    public override string Status()
    {
        string more = base.Status();
        if (range.Phase == RangePhase.Recording && !chargesItself)
        {
            return charging ? "Charging" : left <= 0f ? "No energy left" : "Not charged";
        }
        return more;
    }

    public override string Tip()
    {
        if (steals)
        {
            return base.Tip();
        }
        if (chargesItself)
        {
            return "";
        }
        return range.Phase == RangePhase.Ready ? "Trigger: charge the path\nwhile you draw it"
            : range.Phase != RangePhase.Recording ? ""
            : left <= 0f ? "No energy left"
            : charging ? "Charging" : "Trigger: charge";
    }
}
