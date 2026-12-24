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
    private readonly BulletTrack[] branches = new BulletTrack[4];
    private readonly ShootingRange range;
    private readonly GameController game;
    private readonly bool leftHand;
    private readonly Transform hand;
    private readonly Transform muzzle;
    private readonly PistolController pistol;
    private float resultLeft;

    public RangeTake(ShootingRange range, GameController game, bool leftHand, Transform hand, Transform muzzle, PistolController pistol)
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
                if (pulled)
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
                if (pulled)
                {
                    Fire();
                }
                break;
        }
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
        foreach (RangeShot shot in shots)
        {
            Animator animator = shot.target != null ? shot.target.GetComponentInChildren<Animator>() : null;
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Rebind(); // stand up again
            }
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
        if (Station.splitsOnRelease)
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
            if (Station.splitsOnRelease)
            {
                PreviewSplit(shot);
            }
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
        Drop(Shot.bullet);
        Shot.bullet = null;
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
            result = Station.Report(shots, range.TargetCount);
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
            if (sweepHits[i].distance < closestDistance && (other.CompareTag("Target") || other.CompareTag("Obstacle")))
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
        Object.Instantiate(range.hitParticleEffect, shot.position, shot.rotation, range.transform);
        Object.Instantiate(range.hitSoundEffect, shot.position, shot.rotation, range.transform);
        if (other.CompareTag("Target"))
        {
            shot.target = other;
            hitMoment = Time.time;
            game.audioSource.PlayOneShot(game.winClip);
            Animator animator = other.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.SetTrigger("Hit");
            }
            return;
        }
        ObstacleController obstacle = other.GetComponent<ObstacleController>();
        if (obstacle != null && !obstacle.isJiggle)
        {
            obstacle.ObstacleHit();
        }
        game.audioSource.PlayOneShot(game.missClip);
    }
}
