using System.Collections.Generic;
using UnityEngine;

// Two versions of the room. The left trigger swaps them around the bullet.
public class WorldsStation : RangeStation
{
    public GameObject[] worlds;
    public string[] worldNames;

    private readonly List<float> switches = new List<float>();
    private int shown = -1;

    public override void Clear()
    {
        switches.Clear();
        Show(0);
    }

    public override void Rehearse(float time, float delta)
    {
        if (range.LeftTriggerDown)
        {
            switches.Add(time);
        }
        Replay(time);
    }

    public override void Replay(float time)
    {
        int done = 0;
        while (done < switches.Count && switches[done] <= time)
        {
            done++;
        }
        Show(done % worlds.Length);
    }

    public override string Status()
    {
        return worldNames[Mathf.Max(shown, 0)];
    }

    private void Show(int world)
    {
        if (shown == world)
        {
            return;
        }
        shown = world;
        for (int i = 0; i < worlds.Length; i++)
        {
            worlds[i].SetActive(i == world);
        }
    }
}
