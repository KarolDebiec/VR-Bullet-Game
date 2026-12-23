using System.Collections.Generic;
using UnityEngine;

public enum RangeSpeed { Slow, Medium, Full }

// One mechanic on the shooting range. Used as it is, it only needs the bullets.
// Mechanics for the left hand override Rehearse and Replay (recorded) or Live (during playback).
public class RangeStation : MonoBehaviour
{
    public string title;
    public string levels;
    [TextArea] public string rule;
    [TextArea] public string controls;
    public RangeSpeed playback = RangeSpeed.Full;
    public bool speedLocked;
    public float resultTime = 3f;
    public bool dualShots;
    public bool canSplit;

    [HideInInspector] public ShootingRange range;

    // Forget the recording and put everything back where it starts.
    public virtual void Clear() { }

    // The left hand's part of the recording.
    public virtual void Rehearse(float time, float delta) { }

    // Put everything where the recording had it at this time.
    public virtual void Replay(float time) { }

    // What the left hand can do while the recording plays. Not recorded.
    public virtual void Live(float delta) { }

    // A few words for the board while the player records or watches.
    public virtual string Status() { return ""; }

    public virtual string Report(List<RangeShot> shots, int hits, int targets)
    {
        if (dualShots)
        {
            return DualReport(shots);
        }
        if (targets == 1)
        {
            return hits == 1 ? "Target hit" : "Missed";
        }
        return hits + " of " + targets + " targets hit";
    }

    private static string DualReport(List<RangeShot> shots)
    {
        RangeShot left = shots.Find(shot => shot.leftHand);
        RangeShot right = shots.Find(shot => !shot.leftHand);
        bool leftHit = left != null && left.target != null;
        bool rightHit = right != null && right.target != null;
        if (!leftHit || !rightHit)
        {
            return leftHit ? "Only the left shot hit" : rightHit ? "Only the right shot hit" : "Both missed";
        }
        if (left.target == right.target)
        {
            return "Both shots hit the same target";
        }
        float gap = Mathf.Abs(left.hitTime - right.hitTime);
        string seconds = gap.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s";
        if (gap <= 0.15f)
        {
            return "Hit together, " + seconds + " apart";
        }
        return (left.hitTime < right.hitTime ? "Left" : "Right") + " hit first by " + seconds;
    }
}
