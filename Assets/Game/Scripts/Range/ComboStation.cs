using UnityEngine;

// Several mechanics in one room. Each part does its own work and this only passes everything on, in the order of the list:
// what moves things comes before what looks at them.
public class ComboStation : RangeStation
{
    public RangeStation[] parts;

    public override bool BurnsBranches
    {
        get
        {
            bool burns = false;
            foreach (RangeStation part in parts)
            {
                burns |= part.BurnsBranches;
            }
            return burns;
        }
    }

    public override void Clear()
    {
        foreach (RangeStation part in parts)
        {
            part.Clear();
        }
    }

    public override void Leave()
    {
        foreach (RangeStation part in parts)
        {
            part.Leave();
        }
    }

    public override void Live(float delta)
    {
        foreach (RangeStation part in parts)
        {
            part.Live(delta);
        }
    }

    public override void Begin()
    {
        foreach (RangeStation part in parts)
        {
            part.Begin();
        }
    }

    public override void Rehearse(float time, float delta)
    {
        foreach (RangeStation part in parts)
        {
            part.Rehearse(time, delta);
        }
    }

    public override void Commit()
    {
        foreach (RangeStation part in parts)
        {
            part.Commit();
        }
    }

    public override void Replay(float time)
    {
        foreach (RangeStation part in parts)
        {
            part.Replay(time);
        }
    }

    public override bool Stops(Collider other)
    {
        foreach (RangeStation part in parts)
        {
            if (!part.Stops(other))
            {
                return false;
            }
        }
        return true;
    }

    public override void Struck(Collider item, RangeTake take)
    {
        foreach (RangeStation part in parts)
        {
            part.Struck(item, take);
        }
    }

    public override void Restored(Collider item)
    {
        foreach (RangeStation part in parts)
        {
            part.Restored(item);
        }
    }

    public override void Finish(RangeTake take)
    {
        foreach (RangeStation part in parts)
        {
            part.Finish(take);
        }
    }

    public override string Status()
    {
        return Join("  |  ", part => part.Status());
    }

    public override string Tip()
    {
        return Join("\n", part => part.Tip());
    }

    private string Join(string between, System.Func<RangeStation, string> words)
    {
        string all = "";
        foreach (RangeStation part in parts)
        {
            string more = words(part);
            all += all != "" && more != "" ? between + more : more;
        }
        return all;
    }
}
