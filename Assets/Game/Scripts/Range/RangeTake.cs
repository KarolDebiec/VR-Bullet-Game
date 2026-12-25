using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum RangePhase { Ready, Recording, Playback, Result }

// One pistol and what it fired last: hold the trigger to record a path, let go to send the real bullet along it.
// Dual Shots runs one of these for each hand, side by side. Every other mechanic uses only the right one,
// and that one also records and replays what the left hand did.
public class RangeTake
{
    public RangePhase phase;
    public float clock;
    public string result = "";
    public float hitMoment = float.NegativeInfinity; // when it last hit a target, in real time

    private static readonly float[] speeds = { 1f, 4f, 10f };
    private const float playbackStep = 1f / 60f;
    private static readonly RaycastHit[] sweepHits = new RaycastHit[32];

    private readonly List<RangeShot> shots = new List<RangeShot>();
    private readonly List<Collider> struck = new List<Collider>(); // targets and protected things
    private readonly BulletTrack[] branches = new BulletTrack[4];
    private readonly RangeRoom range;
    private readonly GameController game;
    private readonly bool leftHand;
    private readonly Transform hand;
    private readonly Transform muzzle;
    private readonly PistolController pistol;
    private float resultLeft;

    public RangeTake(RangeRoom range, GameController game, bool leftHand, Transform hand, Transform muzzle, PistolController pistol)
    {
        this.range = range;
        this.game = game;
        this.leftHand = leftHand;
        this.hand = hand;
        this.muzzle = muzzle;
        this.pistol = pistol;
    }

    public RangeShot Shot { get { return shots.Count > 0 ? shots[0] : null; } }
    public List<RangeShot> Shots { get { return shots; } }
    public Collider Harmed { get; private set; } // something that should not have been hit
    public int TargetsHit { get { return struck.Count - (Harmed != null ? 1 : 0); } }
    public Vector3 Muzzle { get { return muzzle.position; } }
    public Quaternion Aim { get { return Heading(); } }
    private RangeStation Station { get { return range.Station; } }
    private float FlightRange { get { return Station.flightRange > 0f ? Station.flightRange : game.maxBulletDistance; } }

    // How much faster than the recording the playback runs. Full is the speed of a normal shot.
    public static float SpeedOf(RangeStation station)
    {
        return speeds[(int)station.playback];
    }

    public void Update(float delta, bool held, bool pulled)
    {
        switch (phase)
        {
            case RangePhase.Ready:
                if (pulled && range.CanFire(leftHand))
                {
                    Fire();
                }
                break;
            case RangePhase.Recording:
                Record(delta, held);
                break;
            case RangePhase.Playback:
                PlayBack(delta);
                break;
            case RangePhase.Result:
                resultLeft -= delta;
                if (pulled || resultLeft <= 0f)
                {
                    GetReady();
                }
                if (pulled && range.CanFire(leftHand))
                {
                    Fire();
                }
                break;
        }
    }

    public bool HasStruck(Collider item)
    {
        return struck.Contains(item);
    }

    public string Status()
    {
        switch (phase)
        {
            case RangePhase.Recording:
                return "Recording " + clock.ToString("0.0", CultureInfo.InvariantCulture) + " s";
            case RangePhase.Playback:
                return "Playback";
            default:
                return result;
        }
    }

    // The room goes back to how it was. The trail stays up, to compare the next shot with.
    public void GetReady()
    {
        phase = RangePhase.Ready;
        foreach (Collider item in struck)
        {
            Animator animator = item != null ? item.GetComponentInChildren<Animator>() : null;
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Rebind(); // stand up again
            }
            RangeReaction reaction = item != null ? item.GetComponent<RangeReaction>() : null;
            if (reaction != null)
            {
                reaction.Restore();
            }
            if (item != null)
            {
                Station.Restored(item);
            }
        }
        struck.Clear();
        Harmed = null;
        foreach (RangeShot shot in shots)
        {
            shot.target = null;
        }
        if (!leftHand)
        {
            Station.Clear();
        }
        pistol.SetDistanceDisplay(1f);
    }

    // Drops the shot and everything it left in the room.
    public void Forget()
    {
        foreach (RangeShot shot in shots)
        {
            Drop(shot.bullet);
            Drop(shot.track);
        }
        shots.Clear();
        for (int i = 0; i < branches.Length; i++)
        {
            Drop(branches[i]);
            branches[i] = null;
        }
        struck.Clear();
        Harmed = null;
        result = "";
    }

    private static void Drop(Object item)
    {
        if (item == null)
        {
            return;
        }
        BulletTrack track = item as BulletTrack;
        Object.Destroy(track != null ? track.gameObject : item);
    }

    // ---------------------------------------------------------------- recording

    private void Fire()
    {
        Forget();
        phase = RangePhase.Recording;
        clock = 0f;
        RangeShot shot = new RangeShot();
        shot.position = muzzle.position;
        shot.rotation = Heading();
        shot.distanceLeft = FlightRange;
        shot.flying = true;
        shot.path.Add(clock, shot.position, shot.rotation);
        shot.bullet = Object.Instantiate(range.rehearsalBullet, shot.position, shot.rotation, range.transform);
        shot.track = NewTrack();
        shot.track.Add(shot.position, clock);
        shots.Add(shot);
        if (Station.splitsOnRelease || Station.splitsOnGrip)
        {
            for (int i = 0; i < branches.Length; i++)
            {
                branches[i] = NewTrack();
            }
        }
        if (!leftHand)
        {
            Station.Begin();
        }
    }

    private BulletTrack NewTrack()
    {
        return Object.Instantiate(range.track, range.transform);
    }

    private Quaternion Heading()
    {
        Vector3 angles = hand.localEulerAngles;
        return Quaternion.Euler(angles.x, angles.y, 0f);
    }

    private void Record(float delta, bool held)
    {
        clock += delta;
        RangeShot shot = Shot;
        if (shot.flying)
        {
            shot.rotation = Station.fliesStraight ? shot.rotation : Heading();
            float step = Mathf.Min(Station.flightSpeed * delta, shot.distanceLeft);
            shot.position += shot.rotation * Vector3.forward * step;
            shot.distanceLeft -= step;
        }
        if (!leftHand)
        {
            Station.Rehearse(clock, delta);
        }
        if (shot.flying)
        {
            shot.path.Add(clock, shot.position, shot.rotation);
            shot.track.Add(shot.position, clock);
            shot.bullet.transform.SetPositionAndRotation(shot.position, shot.rotation);
            shot.flying = shot.distanceLeft > 0f;
            pistol.SetDistanceDisplay(shot.distanceLeft / FlightRange);
            if (Station.splitsOnRelease || Station.splitsOnGrip)
            {
                PreviewSplit(shot);
            }
            if (Station.splitsOnGrip && range.RightGripDown && shot.flying)
            {
                shot.flying = false;
                Split(shot);
                Drop(shot.bullet);
            }
        }
        for (int i = 1; i < shots.Count; i++)
        {
            RangeShot part = shots[i]; // the split is made and the recording goes on, so show how far they are
            part.path.Read(clock, out part.position, out part.rotation);
            if (part.bullet == null)
            {
                part.bullet = Object.Instantiate(range.rehearsalBullet, part.position, part.rotation, range.transform);
            }
            part.bullet.transform.SetPositionAndRotation(part.position, part.rotation);
        }
        if (!held)
        {
            Commit();
        }
    }

    // Where the four branches would go if the trigger were let go right now.
    private void PreviewSplit(RangeShot shot)
    {
        for (int i = 0; i < branches.Length; i++)
        {
            branches[i].Clear();
            branches[i].Charge(Station.BurnsBranches);
            Vector3 direction = BranchRotation(shot, i) * Vector3.forward;
            float flight = shot.distanceLeft / Station.flightSpeed;
            for (float time = 0f; time < flight; time += 0.25f)
            {
                branches[i].Add(shot.position + direction * time * Station.flightSpeed, clock + time);
            }
            branches[i].Add(shot.position + direction * shot.distanceLeft, clock + flight);
        }
    }

    private Quaternion BranchRotation(RangeShot shot, int branch)
    {
        float angle = branch % 2 == 0 ? -range.splitAngle : range.splitAngle;
        return shot.rotation * (branch < 2 ? Quaternion.Euler(angle, 0f, 0f) : Quaternion.Euler(0f, angle, 0f));
    }

    private void Split(RangeShot shot)
    {
        shot.track.Mark();
        for (int i = 0; i < branches.Length; i++)
        {
            RangeShot part = new RangeShot();
            part.parent = shot;
            part.rotation = BranchRotation(shot, i);
            part.path.Add(clock, shot.position, part.rotation);
            part.path.Add(clock + shot.distanceLeft / Station.flightSpeed,
                shot.position + part.rotation * Vector3.forward * shot.distanceLeft, part.rotation);
            part.track = branches[i];
            branches[i] = null;
            shots.Add(part);
        }
        range.Buzz(leftHand, 0.8f, 0.08f);
    }

    private void Commit()
    {
        if (Station.splitsOnRelease && Shot.distanceLeft > 0f)
        {
            Split(Shot);
        }
        phase = RangePhase.Playback;
        clock = 0f;
        foreach (RangeShot shot in shots)
        {
            Drop(shot.bullet);
            shot.bullet = null;
        }
        if (!leftHand)
        {
            Station.Commit();
            Station.Replay(0f);
        }
    }

    // ---------------------------------------------------------------- playback

    private void PlayBack(float delta)
    {
        // small steps, so moving props and fast bullets meet in the same places at any frame rate
        float remaining = delta * SpeedOf(Station);
        bool flying = true;
        while (remaining > 0f && flying)
        {
            float step = Mathf.Min(remaining, playbackStep);
            remaining -= step;
            clock += step;
            if (!leftHand)
            {
                Station.Replay(clock);
                Physics.SyncTransforms();
            }
            flying = false;
            foreach (RangeShot shot in shots)
            {
                if (!shot.done)
                {
                    Advance(shot);
                    flying |= !shot.done;
                }
            }
        }
        if (!flying)
        {
            phase = RangePhase.Result;
            resultLeft = Station.resultTime;
            if (!leftHand)
            {
                Station.Finish(this);
            }
            foreach (Collider item in struck)
            {
                SetAnimatorSpeed(item, 1f); // whatever happened to its time, it falls over in ours
            }
            result = Harmed != null ? "The " + Harmed.name.ToLowerInvariant() + " was hit" : Station.Report(TargetsHit, range.TargetCount);
        }
    }

    private void Advance(RangeShot shot)
    {
        if (shot.parent != null && shot.parent.stopped)
        {
            shot.done = true; // the bullet never got as far as the split
            shot.track.Show(0f, true);
            return;
        }
        if (clock < shot.path.Start)
        {
            return;
        }
        if (shot.bullet == null)
        {
            shot.path.Read(shot.path.Start, out shot.position, out shot.rotation);
            shot.bullet = Object.Instantiate(range.realBullet, shot.position, shot.rotation, range.transform);
            if (shot.parent != null)
            {
                shot.bullet.GetComponent<AudioSource>().Stop(); // four at once would be loud
            }
        }
        Vector3 next;
        shot.path.Read(clock, out next, out shot.rotation);
        Collider hit = Sweep(shot, ref next);
        shot.flown += Vector3.Distance(shot.position, next);
        shot.position = next;
        shot.bullet.transform.SetPositionAndRotation(shot.position, shot.rotation);
        if (hit != null)
        {
            shot.stopped = true;
            Hit(shot, hit);
        }
        if (hit != null || clock >= shot.path.End)
        {
            shot.done = true;
            shot.ended = Mathf.Min(clock, shot.path.End);
            Object.Destroy(shot.bullet);
        }
        bool complete = shot.done && !shot.stopped;
        shot.track.Show(complete ? float.PositiveInfinity : shot.flown, shot.stopped && shot.target == null);
    }

    private Collider Sweep(RangeShot shot, ref Vector3 next)
    {
        Vector3 move = next - shot.position;
        float distance = move.magnitude;
        if (distance <= 0f)
        {
            return null;
        }
        Vector3 direction = move / distance;
        int count = Physics.BoxCastNonAlloc(shot.position, range.bulletSize * 0.5f, direction, sweepHits, shot.rotation,
            distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
        Collider closest = null;
        float closestDistance = Mathf.Infinity;
        for (int i = 0; i < count; i++)
        {
            Collider other = sweepHits[i].collider;
            if (sweepHits[i].distance < closestDistance && Station.Stops(other)
                && (other.CompareTag("Target") || other.CompareTag("Obstacle") || other.CompareTag("Protected")))
            {
                closest = other;
                closestDistance = sweepHits[i].distance;
            }
        }
        if (closest != null)
        {
            next = shot.position + direction * closestDistance;
        }
        return closest;
    }

    private void Hit(RangeShot shot, Collider other)
    {
        if (!other.CompareTag("Obstacle"))
        {
            shot.target = other;
            Strike(other, shot.position, shot.rotation);
            return;
        }
        ShowHit(shot.position, shot.rotation);
        ObstacleController obstacle = other.GetComponent<ObstacleController>();
        if (obstacle != null && !obstacle.isJiggle)
        {
            obstacle.ObstacleHit();
        }
        if (!range.HasVerdict)
        {
            game.audioSource.PlayOneShot(game.missClip);
        }
    }

    // A target or something protected is hit. Each of them counts once.
    public void Strike(Collider other, Vector3 position, Quaternion rotation)
    {
        if (struck.Contains(other) || (Harmed != null && other.CompareTag("Protected")))
        {
            return;
        }
        struck.Add(other);
        ShowHit(position, rotation);
        bool first = hitMoment != Time.time; // several at once are heard as one
        hitMoment = Time.time;
        SetAnimatorSpeed(other, 1f);
        Station.Struck(other, this);
        if (other.CompareTag("Protected"))
        {
            Harmed = other;
            if (!range.HasVerdict)
            {
                game.audioSource.PlayOneShot(game.missClip);
            }
            return;
        }
        if (first && !range.HasVerdict)
        {
            game.audioSource.PlayOneShot(game.winClip);
        }
        Animator animator = other.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.SetTrigger("Hit");
        }
        RangeReaction reaction = other.GetComponent<RangeReaction>();
        if (reaction != null)
        {
            reaction.React();
        }
    }

    private void ShowHit(Vector3 position, Quaternion rotation)
    {
        Object.Instantiate(range.hitParticleEffect, position, rotation, range.transform);
        Object.Instantiate(range.hitSoundEffect, position, rotation, range.transform);
    }

    private static void SetAnimatorSpeed(Collider item, float speed)
    {
        Animator animator = item.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.speed = speed;
        }
    }
}
