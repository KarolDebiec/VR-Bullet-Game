using System.Collections.Generic;
using UnityEngine;

// Two versions of one room, a light one and a dark one. The left trigger swaps them around the bullet.
// For the bullet the swap is instant. For the eyes the new world breaks out of the bullet and eats the old one block by block,
// always faster than the bullet can fly, so what is around the bullet is always already real.
public class WorldsStation : RangeStation
{
    public GameObject[] worlds;
    public string[] worldNames;
    public Color darkSky = Color.black;
    public Renderer[] shell; // floor and walls, which turn dark in the second world
    public Material[] darkShell;

    [Header("The change")]
    public Shader waveShader;
    public Renderer dome; // the sky while it changes
    public float waveSpeed = 14f; // metres per second
    public float waveReach = 16f; // where everything has changed

    private static readonly int fromProperty = Shader.PropertyToID("_From");
    private static readonly int toProperty = Shader.PropertyToID("_To");

    private readonly List<float> switches = new List<float>();
    private readonly WaveFollowers others = new WaveFollowers();
    private MeshRenderer[] doubles; // of the shell, in the world that arrives
    private Material[] lightShell;
    private Collider[][] colliders;
    private Renderer[][] renderers;
    private MaterialPropertyBlock domeBlock;
    private Color lightSky;
    private Camera view;
    private int shown = -1;
    private int leaving;
    private float radius;

    public bool Changing { get; private set; }
    public int Shown { get { return Mathf.Max(0, shown); } } // 0 is the light one

    private void Awake()
    {
        foreach (StageSet set in GetComponentsInChildren<StageSet>(true))
        {
            set.Merge(); // before anything here is counted
        }
        view = Camera.main;
        lightSky = view.backgroundColor;
        domeBlock = new MaterialPropertyBlock();
        lightShell = new Material[shell.Length];
        doubles = new MeshRenderer[shell.Length];
        for (int i = 0; i < shell.Length; i++)
        {
            lightShell[i] = shell[i].sharedMaterial;
            GameObject item = new GameObject(shell[i].name + " Double");
            item.transform.SetParent(shell[i].transform, false);
            item.AddComponent<MeshFilter>().sharedMesh = shell[i].GetComponent<MeshFilter>().sharedMesh;
            doubles[i] = item.AddComponent<MeshRenderer>();
            doubles[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            doubles[i].enabled = false;
        }
        colliders = new Collider[worlds.Length][];
        renderers = new Renderer[worlds.Length][];
        for (int i = 0; i < worlds.Length; i++)
        {
            colliders[i] = worlds[i].GetComponentsInChildren<Collider>(true);
            renderers[i] = worlds[i].GetComponentsInChildren<Renderer>(true);
        }
    }

    public override void Clear()
    {
        Show(0);
    }

    public override void Leave()
    {
        Settle();
    }

    private void OnDisable()
    {
        if (Changing)
        {
            Settle();
        }
    }

    public override void Begin()
    {
        base.Begin();
        switches.Clear();
    }

    public override void Rehearse(float time, float delta)
    {
        if (range.LeftTriggerDown)
        {
            switches.Add(time);
            range.MainShot.track.Mark();
            range.Buzz(true, 0.8f, 0.08f);
            range.Buzz(false, 0.4f, 0.08f);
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
        return worldNames[shown];
    }

    public override string Tip()
    {
        return range.Phase == RangePhase.Recording ? "Trigger: go to " + worldNames[1 - shown]
            : range.Phase == RangePhase.Ready ? "Trigger: switch worlds during the shot" : "";
    }

    private Color Sky(int world)
    {
        return world == 0 ? lightSky : darkSky;
    }

    private Material Shell(int world, int part)
    {
        return world == 0 ? lightShell[part] : darkShell[part];
    }

    private void Show(int world)
    {
        if (shown == world)
        {
            return;
        }
        if (Changing)
        {
            Settle();
        }
        leaving = shown;
        shown = world;
        if (leaving < 0 || !BlockWave.IsFree) // the first look at the room, or the whole level is already changing
        {
            Settle();
            return;
        }
        StartWave(range.MainShot != null ? range.MainShot.position : range.LeftHand.position);
    }

    private void StartWave(Vector3 from)
    {
        Changing = true;
        radius = 0f;
        worlds[shown].SetActive(true);
        foreach (Collider item in colliders[leaving])
        {
            item.enabled = false; // only the new world can be hit
        }
        SetSides(leaving, from, false);
        SetSides(shown, from, true);
        for (int i = 0; i < shell.Length; i++)
        {
            doubles[i].enabled = true;
            doubles[i].sharedMaterial = Shell(shown, i);
            BlockWave.SetSide(shell[i], -1f);
            BlockWave.SetSide(doubles[i], 1f);
        }
        domeBlock.SetColor(fromProperty, Sky(leaving));
        domeBlock.SetColor(toProperty, Sky(shown));
        dome.SetPropertyBlock(domeBlock);
        dome.gameObject.SetActive(true);
        BlockWave.Begin(this, from, 0f);
        others.Pass(0f);
    }

    private void SetSides(int world, Vector3 from, bool arrives)
    {
        foreach (Renderer item in renderers[world])
        {
            if (item.sharedMaterial != null && item.sharedMaterial.shader == waveShader)
            {
                BlockWave.SetSide(item, arrives ? 1f : -1f);
            }
            else
            {
                others.Add(item, from, arrives);
            }
        }
    }

    private void LateUpdate()
    {
        if (!Changing)
        {
            return;
        }
        float speed = range.Phase == RangePhase.Playback ? Mathf.Max(1f, RangeTake.SpeedOf(range.Station) * 0.4f) : 1f;
        radius += waveSpeed * speed * Time.deltaTime;
        if (radius >= waveReach || !BlockWave.IsRunBy(this))
        {
            Settle();
            return;
        }
        BlockWave.Move(this, radius);
        others.Pass(radius);
    }

    // Only the world that is shown is left, drawn the usual way.
    private void Settle()
    {
        BlockWave.End(this);
        Changing = false;
        others.Release();
        dome.gameObject.SetActive(false);
        for (int i = 0; i < worlds.Length; i++)
        {
            worlds[i].SetActive(i == shown);
            foreach (Collider item in colliders[i])
            {
                item.enabled = true;
            }
            foreach (Renderer item in renderers[i])
            {
                BlockWave.SetSide(item, 0f);
            }
        }
        for (int i = 0; i < shell.Length; i++)
        {
            shell[i].sharedMaterial = Shell(shown, i);
            BlockWave.SetSide(shell[i], 0f);
            doubles[i].enabled = false;
        }
        view.backgroundColor = Sky(shown);
    }
}
