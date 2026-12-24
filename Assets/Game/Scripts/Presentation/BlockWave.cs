using System.Collections.Generic;
using UnityEngine;

// Runs a change through the world as a sphere, block by block. Everything drawn with the Illustrated shader follows it:
// a surface either arrives, leaves or stays. The shader only does the extra work while a wave is running.
public static class BlockWave
{
    // How far behind the front a block is completely changed.
    public const float Trail = Ragged + BlockTime;

    private const string Keyword = "_BLOCK_WAVE";
    private const float Block = 0.16f;
    private const float Ragged = 0.9f;
    private const float BlockTime = 0.6f;
    private static readonly int centreProperty = Shader.PropertyToID("_WaveCentre");
    private static readonly int lookProperty = Shader.PropertyToID("_WaveLook");
    private static readonly int colorProperty = Shader.PropertyToID("_WaveColor");
    private static readonly int sideProperty = Shader.PropertyToID("_WaveSide");
    private static readonly Color glow = new Color32(0xf3, 0xd8, 0xd8, 0xff);
    private static MaterialPropertyBlock sideBlock;
    private static Object owner;
    private static Vector3 centre;

    // Side is what everything does that has no side of its own: 1 arrives, -1 leaves, 0 stays.
    public static void Begin(Object starter, Vector3 from, float side)
    {
        owner = starter;
        centre = from;
        Shader.SetGlobalVector(lookProperty, new Vector4(Block, Ragged, BlockTime, side));
        Shader.SetGlobalColor(colorProperty, glow);
        Move(starter, 0f);
        Shader.EnableKeyword(Keyword);
    }

    public static bool IsRunBy(Object starter)
    {
        return owner == starter;
    }

    public static bool IsFree { get { return owner == null; } }

    public static void Move(Object starter, float radius)
    {
        if (owner == starter)
        {
            Shader.SetGlobalVector(centreProperty, new Vector4(centre.x, centre.y, centre.z, radius));
        }
    }

    public static void End(Object starter)
    {
        if (owner == starter)
        {
            owner = null;
            Shader.DisableKeyword(Keyword);
        }
    }

    // Gives one thing its own side: 1 arrives, -1 leaves, 0 does what everything does.
    public static void SetSide(Renderer item, float side)
    {
        if (side == 0f)
        {
            item.SetPropertyBlock(null);
            return;
        }
        if (sideBlock == null)
        {
            sideBlock = new MaterialPropertyBlock();
        }
        sideBlock.SetFloat(sideProperty, side);
        item.SetPropertyBlock(sideBlock);
    }
}

// Lettering, glass and beams cannot crumble. They are switched on or off as the wave passes them.
public class WaveFollowers
{
    private struct Item
    {
        public Renderer renderer;
        public float distance;
        public bool arrives;
    }

    private readonly List<Item> items = new List<Item>();

    public void Add(Renderer item, Vector3 from, bool arrives)
    {
        items.Add(new Item { renderer = item, distance = Vector3.Distance(item.bounds.center, from) + 0.5f, arrives = arrives });
    }

    public void Pass(float radius)
    {
        foreach (Item item in items)
        {
            if (item.renderer != null)
            {
                item.renderer.forceRenderingOff = radius > item.distance != item.arrives;
            }
        }
    }

    public void Release()
    {
        foreach (Item item in items)
        {
            if (item.renderer != null)
            {
                item.renderer.forceRenderingOff = false;
            }
        }
        items.Clear();
    }
}
