using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Swaps levels out of sight. Blocks fly in and lock into a shell around the player while the old level crumbles,
// the new level is loaded behind it, and then the blocks fly apart in all directions and disintegrate.
// The player never moves and always sees both hands, and a slow load cannot be seen.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LevelChange : MonoBehaviour
{
    public Transform levels; // the menu and the level that is being played are in here
    public Shader waveShader; // what is drawn with this can crumble, the rest is switched off as the wave passes
    public float closeTime = 0.6f;
    public float openTime = 1.5f;
    public Vector3 room = new Vector3(7f, 4f, 7f);
    public float block = 0.5f;

    private enum Step { Idle, Closing, Closed, Opening }

    private const float LeavingReach = 7f; // further away the shell hides everything
    private const float ArrivingReach = 34f;
    private const float LongestFrame = 1f / 30f; // a slow load must not eat the opening
    private const int FramesClosed = 3;
    private static readonly int openProperty = Shader.PropertyToID("_Open");

    private readonly WaveFollowers others = new WaveFollowers();
    private Transform head;
    private MeshRenderer shell;
    private Material material;
    private Mesh mesh;
    private Action swap;
    private Step step;
    private float open;
    private int frames;

    public bool Busy { get { return step != Step.Idle; } }

    private void Awake()
    {
        head = Camera.main.transform;
        shell = GetComponent<MeshRenderer>();
        material = shell.material;
        mesh = BuildShell();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        // the game opens the same way a level does
        Place();
        step = Step.Closed;
        frames = FramesClosed;
        SetOpen(0f);
    }

    private void OnDestroy()
    {
        BlockWave.End(this);
        Destroy(material);
        Destroy(mesh);
    }

    // Returns false when a change is already on its way.
    public bool Play(Action swapLevels)
    {
        if (step == Step.Closing || step == Step.Closed)
        {
            return false;
        }
        swap = swapLevels;
        if (step == Step.Idle)
        {
            Place();
            SetOpen(1f);
        }
        step = Step.Closing;
        Collect(false);
        BlockWave.Begin(this, head.position, -1f);
        return true;
    }

    private void Update()
    {
        float delta = Mathf.Min(Time.deltaTime, LongestFrame);
        switch (step)
        {
            case Step.Closing:
                SetOpen(Mathf.MoveTowards(open, 0f, delta / closeTime));
                Pass((1f - open) * LeavingReach);
                if (open <= 0f)
                {
                    step = Step.Closed;
                    frames = FramesClosed;
                }
                break;
            case Step.Closed:
                HoldClosed();
                break;
            case Step.Opening:
                SetOpen(Mathf.MoveTowards(open, 1f, delta / openTime));
                Pass(open * ArrivingReach);
                if (open >= 1f)
                {
                    others.Release();
                    step = Step.Idle;
                    shell.enabled = false;
                    BlockWave.End(this);
                }
                break;
        }
    }

    // The swap itself, and a few frames for the new level to settle.
    private void HoldClosed()
    {
        if (frames == FramesClosed)
        {
            others.Release();
            if (swap != null)
            {
                swap();
                swap = null;
            }
            Collect(true);
            BlockWave.Begin(this, head.position, 1f);
            Pass(0f);
            Buzz();
        }
        frames--;
        if (frames <= 0)
        {
            step = Step.Opening;
        }
    }

    private void SetOpen(float value)
    {
        open = value;
        shell.enabled = true;
        material.SetFloat(openProperty, value);
    }

    private void Place()
    {
        transform.SetPositionAndRotation(new Vector3(head.position.x, 0f, head.position.z),
            Quaternion.Euler(0f, head.eulerAngles.y, 0f));
    }

    private void Collect(bool arriving)
    {
        others.Release();
        foreach (Renderer item in levels.GetComponentsInChildren<Renderer>())
        {
            Material look = item.sharedMaterial;
            if (look == null || look.shader != waveShader)
            {
                others.Add(item, head.position, arriving);
            }
        }
    }

    private void Pass(float radius)
    {
        BlockWave.Move(this, radius);
        others.Pass(radius);
    }

    private static void Buzz()
    {
        InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).SendHapticImpulse(0, 0.5f, 0.1f);
        InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, 0.5f, 0.1f);
    }

    // ---------------------------------------------------------------- the shell

    private Mesh BuildShell()
    {
        List<Vector3> points = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector4> corners = new List<Vector4>();
        List<Vector4> paths = new List<Vector4>();
        List<int> triangles = new List<int>();
        System.Random random = new System.Random(6);
        int across = Mathf.RoundToInt(room.x / block);
        int up = Mathf.RoundToInt(room.y / block);
        int deep = Mathf.RoundToInt(room.z / block);
        for (int x = -1; x <= across; x++)
        {
            for (int y = -1; y <= up; y++)
            {
                for (int z = -1; z <= deep; z++)
                {
                    int sides = (x < 0 || x == across ? 1 : 0) + (y < 0 || y == up ? 1 : 0) + (z < 0 || z == deep ? 1 : 0);
                    if (sides != 1)
                    {
                        continue; // only the blocks the player can see from inside
                    }
                    Vector3 centre = new Vector3((x + 0.5f) * block - room.x / 2f, (y + 0.5f) * block, (z + 0.5f) * block - room.z / 2f);
                    Vector3 outward = new Vector3(x < 0 ? -1f : x == across ? 1f : 0f, y == up ? 1f : 0f, z < 0 ? -1f : z == deep ? 1f : 0f);
                    Vector3 scatter = new Vector3(Next(random), Next(random), Next(random));
                    if (y < 0)
                    {
                        centre.y += 0.01f; // just above the floor of the level
                        scatter = new Vector3(scatter.x * 0.12f, 0.03f, scatter.z * 0.12f); // no floor rushing away under the feet
                    }
                    // what the player looks at opens first, the back last
                    float behind = 0.5f - 0.5f * new Vector3(centre.x, centre.y - 1.5f, centre.z).normalized.z;
                    float delay = Mathf.Clamp01(behind * 0.7f + (float)random.NextDouble() * 0.3f);
                    Vector3 path = outward * 0.8f + scatter * (y < 0 ? 1f : 0.75f);
                    AddBlock(points, normals, corners, paths, triangles, centre, (float)random.NextDouble(),
                        new Vector4(path.x, path.y, path.z, delay));
                }
            }
        }
        Mesh result = new Mesh();
        result.name = "Level Blocks";
        result.SetVertices(points);
        result.SetNormals(normals);
        result.SetUVs(0, corners);
        result.SetUVs(1, paths);
        result.SetTriangles(triangles, 0, false);
        result.bounds = new Bounds(Vector3.zero, Vector3.one * 60f); // the blocks leave the room
        result.UploadMeshData(true);
        return result;
    }

    private static float Next(System.Random random)
    {
        return (float)random.NextDouble() * 2f - 1f;
    }

    private void AddBlock(List<Vector3> points, List<Vector3> normals, List<Vector4> corners, List<Vector4> paths,
        List<int> triangles, Vector3 centre, float number, Vector4 path)
    {
        for (int side = 0; side < 6; side++)
        {
            Vector3 normal = Vector3.zero;
            normal[side / 2] = side % 2 == 0 ? 1f : -1f;
            Vector3 right = Vector3.zero;
            right[(side / 2 + 1) % 3] = 1f;
            Vector3 top = Vector3.Cross(normal, right);
            int first = points.Count;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = (normal + right * (i == 1 || i == 2 ? 1f : -1f) + top * (i >= 2 ? 1f : -1f)) * block * 0.5f;
                points.Add(centre + corner);
                normals.Add(normal);
                corners.Add(new Vector4(corner.x, corner.y, corner.z, number));
                paths.Add(path);
            }
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }
    }
}
