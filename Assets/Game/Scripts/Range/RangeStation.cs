using System.Collections.Generic;
using UnityEngine;

public enum RangeSpeed { Slow, Medium, Full }

// One mechanic on the shooting range. Used as it is, it only needs the bullets.
// The bullet is red. Green is the plan for everything else and solid is what really happens: whatever the left hand does
// during a recording moves a green double, and the real thing repeats it when the bullet is sent.
public class RangeStation : MonoBehaviour
{
    public string title;
    public string levels;
    [TextArea] public string rule;
    [TextArea] public string controls;
    public RangeSpeed playback = RangeSpeed.Full;
    public bool speedLocked;
    public float resultTime = 3f;
    public float flightSpeed = 2f; // of the bullet while it is recorded, in metres per second. Slower is more time
    public float flightRange; // how far the bullet gets, in metres. 0 is as far as in the levels
    public bool dualShots;
    public bool splitsOnRelease;
    public bool splitsOnGrip; // with the right grip, and the recording goes on
    public string wonWords = ""; // what the board says when everything is hit, if it is something special
    public bool fliesStraight; // the right hand only aims, something else bends the shot

    public Vector3 tipOffset = new Vector3(0f, 0.17f, 0f); // from the left hand

    [HideInInspector] public RangeRoom range;

    private readonly List<Transform> ghosts = new List<Transform>();

    // Put everything back where it starts.
    public virtual void Clear() { }

    // The player picks another mechanic.
    public virtual void Leave() { }

    // What the left hand can do at any moment. Not recorded.
    public virtual void Live(float delta) { }

    // A recording starts.
    public virtual void Begin()
    {
        ShowGhosts(true);
    }

    // The left hand's part of the recording.
    public virtual void Rehearse(float time, float delta) { }

    // The recording is over, from here on only Replay moves things.
    public virtual void Commit()
    {
        ShowGhosts(false);
    }

    // Put everything where the recording had it at this time.
    public virtual void Replay(float time) { }

    // The branches of a split fire like a laser too.
    public virtual bool BurnsBranches { get { return false; } }

    // Whether the real bullet ends at this target, obstacle or protected thing.
    public virtual bool Stops(Collider other) { return true; }

    // A target or something protected was just hit.
    public virtual void Struck(Collider item, RangeTake take) { }

    // It stands there again, ready for another shot.
    public virtual void Restored(Collider item) { }

    // The real bullet is done. Take still counts what is struck now.
    public virtual void Finish(RangeTake take) { }

    // A few words for the board while the player records or watches.
    public virtual string Status() { return ""; }

    // The whole line on the board. Shot is what the pistol has to say.
    public virtual string Board(string shot)
    {
        if (shot == "")
        {
            return "Hold the right trigger to fire";
        }
        string more = range.Phase == RangePhase.Recording || range.Phase == RangePhase.Playback ? Status() : "";
        return more == "" ? shot : shot + "  |  " + more;
    }

    // What the left hand can do right now, shown next to it.
    public virtual string Tip() { return ""; }

    public virtual string Report(int hit, int targets)
    {
        if (hit >= targets && wonWords != "")
        {
            return wonWords;
        }
        if (dualShots || targets == 1)
        {
            return hit > 0 ? "Target hit" : "Missed";
        }
        return hit + " of " + targets + " targets hit";
    }

    // A green double of something in the room. Without its own rules it only shows during a recording.
    protected Transform MakeGhost(Transform original)
    {
        Transform ghost = MakeDouble(original);
        ghosts.Add(ghost);
        return ghost;
    }

    protected Transform MakeDouble(Transform original)
    {
        Transform ghost = Instantiate(original, original.parent);
        ghost.name = original.name + " Ghost";
        foreach (Transform part in ghost.GetComponentsInChildren<Transform>(true))
        {
            part.tag = "Untagged";
        }
        foreach (Collider item in ghost.GetComponentsInChildren<Collider>(true))
        {
            item.enabled = false;
            Destroy(item);
        }
        foreach (MonoBehaviour item in ghost.GetComponentsInChildren<MonoBehaviour>(true))
        {
            Destroy(item);
        }
        foreach (Renderer item in ghost.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = new Material[item.sharedMaterials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = range.ghostMaterial;
            }
            item.sharedMaterials = materials;
            item.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        ghost.gameObject.SetActive(false);
        return ghost;
    }

    private void ShowGhosts(bool visible)
    {
        foreach (Transform ghost in ghosts)
        {
            ghost.gameObject.SetActive(visible);
        }
    }
}
