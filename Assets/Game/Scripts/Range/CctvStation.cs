using UnityEngine;

// Fixed cameras, live all the time. The left trigger picks the feed, also while the bullet is being steered.
public class CctvStation : RangeStation
{
    public RangeMonitor monitor;
    public Transform[] mounts;
    public Renderer[] lamps; // lit on the camera that is on the screen
    public Material lampOff;
    public Material lampOn;

    private int chosen;

    private void OnEnable()
    {
        Choose(chosen);
    }

    public override void Live(float delta)
    {
        monitor.feed.transform.SetPositionAndRotation(mounts[chosen].position, mounts[chosen].rotation); // it may hang on something that moves
        if (mounts.Length > 1 && range.LeftTriggerDown)
        {
            Choose((chosen + 1) % mounts.Length);
            range.Buzz(true, 0.3f, 0.04f);
        }
    }

    public override string Tip()
    {
        return mounts.Length > 1 ? "Trigger: next camera" : "";
    }

    private void Choose(int index)
    {
        chosen = index;
        monitor.feed.transform.SetPositionAndRotation(mounts[index].position, mounts[index].rotation);
        monitor.caption.text = mounts.Length > 1 ? "LIVE  Camera " + (index + 1) + " of " + mounts.Length : "LIVE";
        for (int i = 0; i < lamps.Length; i++)
        {
            lamps[i].sharedMaterial = i == index ? lampOn : lampOff;
        }
    }
}
