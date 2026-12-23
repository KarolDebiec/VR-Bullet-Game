using System.Collections.Generic;
using UnityEngine;

// Speed Instructions: every press of the left trigger opens the next shutter for a moment.
public class GateStation : RangeStation
{
    public Transform[] shutters;
    public float lift = 1.9f;
    public float openTime = 0.9f;
    public float moveTime = 0.15f;

    private readonly List<float> presses = new List<float>();
    private float[] closed;

    private void Awake()
    {
        closed = new float[shutters.Length];
        for (int i = 0; i < shutters.Length; i++)
        {
            closed[i] = shutters[i].localPosition.y;
        }
    }

    public override void Clear()
    {
        presses.Clear();
        Replay(0f);
    }

    public override void Rehearse(float time, float delta)
    {
        if (range.LeftTriggerDown && presses.Count < shutters.Length)
        {
            presses.Add(time);
        }
        Replay(time);
    }

    public override void Replay(float time)
    {
        for (int i = 0; i < shutters.Length; i++)
        {
            float open = 0f;
            if (i < presses.Count && time > presses[i])
            {
                float since = time - presses[i];
                open = Mathf.Clamp01(Mathf.Min(since, openTime - since) / moveTime);
            }
            Vector3 position = shutters[i].localPosition;
            position.y = closed[i] + lift * open;
            shutters[i].localPosition = position;
        }
    }

    public override string Status()
    {
        if (range.phase != ShootingRange.Phase.Recording)
        {
            return "";
        }
        return presses.Count < shutters.Length ? "Next shutter: " + (presses.Count + 1) : "All shutters used";
    }
}
