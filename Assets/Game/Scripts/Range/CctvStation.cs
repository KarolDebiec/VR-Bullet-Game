using UnityEngine;

// Fixed cameras. The left trigger picks the feed while the shot plays.
public class CctvStation : RangeStation
{
    public RangeMonitor monitor;
    public Transform[] mounts;

    private int chosen;

    public override void Clear()
    {
        monitor.TurnOff();
    }

    public override void Live(float delta)
    {
        if (!monitor.On)
        {
            monitor.TurnOn();
            Choose(chosen);
        }
        if (range.LeftTriggerDown)
        {
            Choose((chosen + 1) % mounts.Length);
        }
    }

    private void Choose(int index)
    {
        chosen = index;
        monitor.feed.transform.SetPositionAndRotation(mounts[index].position, mounts[index].rotation);
        monitor.caption.text = "Camera " + (index + 1) + " of " + mounts.Length;
    }
}
