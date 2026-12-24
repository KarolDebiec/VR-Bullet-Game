using System.Collections.Generic;
using UnityEngine;

// The line a recording leaves in the air, drawn as a tube so it keeps its shape from every side.
// It is see-through. Striped is the plan, thick and solid is where the real thing has been, grey is what it never reached.
// Red is a bullet; other things that leave a line use another material.
// A charged piece is thicker and has a green edge, and it can be lit as a laser.
// Every collar is half a second, so far apart means fast. A bead is something the player did there.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BulletTrack : MonoBehaviour
{
    public float beat = 0.5f;
    public float spacing = 0.03f;

    private const int Sides = 6;
    private const float CollarWidth = 0.007f;
    private const float CollarThickness = 2.6f;
    private const float BeadThickness = 5f;
    private static readonly int flownProperty = Shader.PropertyToID("_Flown");
    private static readonly int stoppedProperty = Shader.PropertyToID("_Stopped");
    private static readonly int litProperty = Shader.PropertyToID("_Lit");

    private readonly List<Vector3> centres = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector4> rings = new List<Vector4>(); // thickness, length so far, bead, charged
    private readonly List<int> triangles = new List<int>();
    private Mesh mesh;
    private Material material;
    private Bounds bounds;
    private Vector3 last; // where the last finished ring is
    private Vector3 heading;
    private Vector3 up;
    private Vector3 side;
    private float length;
    private float nextBeat;
    private float lastCollar;
    private float charge;
    private bool started;
    private bool changed;

    private void Awake()
    {
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh = new Mesh();
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        material = GetComponent<MeshRenderer>().material;
    }

    private void OnDestroy()
    {
        Destroy(mesh);
        Destroy(material);
    }

    // For the line of something that is not a bullet.
    public void Paint(Material look)
    {
        MeshRenderer view = GetComponent<MeshRenderer>();
        Destroy(material);
        view.sharedMaterial = look;
        material = view.material;
    }

    public void Clear()
    {
        centres.Clear();
        normals.Clear();
        rings.Clear();
        triangles.Clear();
        length = 0f;
        charge = 0f;
        started = false;
        changed = true;
        Show(0f, false);
    }

    // The next place it went through, and when.
    public void Add(Vector3 point, float time)
    {
        if (!started)
        {
            started = true;
            last = point;
            up = Vector3.up;
            bounds = new Bounds(point, Vector3.one * 0.1f);
            nextBeat = (Mathf.Floor(time / beat) + 1f) * beat;
            lastCollar = 0f;
            return;
        }
        Vector3 step = point - last;
        float distance = step.magnitude;
        if (distance < 0.002f)
        {
            return;
        }
        Vector3 direction = step / distance;
        Turn(direction);
        if (centres.Count == 0)
        {
            AddRing(last, 1f, 0f, 0f);
            AddRing(point, 1f, 0f, 0f);
        }
        SetTip(point, length + distance);
        bounds.Encapsulate(point);
        changed = true;
        if (time >= nextBeat)
        {
            nextBeat = (Mathf.Floor(time / beat) + 1f) * beat;
            if (length + distance - lastCollar > 0.1f)
            {
                Swell(point, direction, distance, CollarWidth, CollarThickness, 0f);
                lastCollar = length;
                return;
            }
        }
        if (distance >= spacing)
        {
            Finish(point, distance);
        }
    }

    // A bead at the end of the line as it is now.
    public void Mark()
    {
        if (centres.Count == 0)
        {
            return;
        }
        Vector3 tip = centres[centres.Count - 1];
        Swell(tip, heading, Vector3.Distance(last, tip), CollarWidth * 1.6f, BeadThickness, 1f);
        changed = true;
    }

    // From here on the line is charged, or no longer.
    public void Charge(bool on)
    {
        float next = on ? 1f : 0f;
        if (charge == next)
        {
            return;
        }
        if (centres.Count > 0)
        {
            Vector3 tip = centres[centres.Count - 1];
            Finish(tip, Vector3.Distance(last, tip));
            charge = next;
            AddRing(tip, 1f, length, 0f); // the same place once more, so the change is a clean cut
            AddRing(tip, 1f, length, 0f);
            changed = true;
        }
        charge = next;
    }

    // How brightly the charged pieces shine: 0 is only charged, 1 is the laser.
    public void Light(float amount)
    {
        material.SetFloat(litProperty, amount);
    }

    // Solid up to this many metres. When it stopped there, the rest turns grey.
    public void Show(float flown, bool stopped)
    {
        material.SetFloat(flownProperty, flown);
        material.SetFloat(stoppedProperty, stopped ? 1f : 0f);
    }

    private void Swell(Vector3 point, Vector3 direction, float distance, float width, float thickness, float bead)
    {
        Finish(point, distance);
        float at = length;
        AddRing(point, thickness, at, bead);
        AddRing(point + direction * width, thickness, at + width, bead);
        AddRing(point + direction * width, 1f, at + width, 0f);
        Finish(point + direction * width, width);
    }

    // The ring at the tip stays where it is and a new tip starts from it.
    private void Finish(Vector3 point, float distance)
    {
        length += distance;
        last = point;
        AddRing(point, 1f, length, 0f);
    }

    private void Turn(Vector3 direction)
    {
        Vector3 turned = Vector3.ProjectOnPlane(up, direction);
        if (turned.sqrMagnitude < 0.001f)
        {
            turned = Vector3.ProjectOnPlane(Mathf.Abs(direction.y) < 0.9f ? Vector3.up : Vector3.right, direction);
        }
        heading = direction;
        up = turned.normalized;
        side = Vector3.Cross(direction, up);
    }

    private void AddRing(Vector3 centre, float thickness, float at, float bead)
    {
        int first = centres.Count;
        for (int i = 0; i < Sides; i++)
        {
            float angle = i * 2f * Mathf.PI / Sides;
            centres.Add(centre);
            normals.Add(up * Mathf.Cos(angle) + side * Mathf.Sin(angle));
            rings.Add(new Vector4(thickness, at, bead, charge));
        }
        if (first == 0)
        {
            return;
        }
        for (int i = 0; i < Sides; i++)
        {
            int next = (i + 1) % Sides;
            int before = first - Sides;
            triangles.Add(before + i);
            triangles.Add(first + i);
            triangles.Add(before + next);
            triangles.Add(before + next);
            triangles.Add(first + i);
            triangles.Add(first + next);
        }
    }

    private void SetTip(Vector3 centre, float at)
    {
        int first = centres.Count - Sides;
        for (int i = 0; i < Sides; i++)
        {
            float angle = i * 2f * Mathf.PI / Sides;
            centres[first + i] = centre;
            normals[first + i] = up * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            rings[first + i] = new Vector4(rings[first + i].x, at, rings[first + i].z, rings[first + i].w);
        }
    }

    private void LateUpdate()
    {
        if (!changed)
        {
            return;
        }
        changed = false;
        mesh.Clear();
        mesh.SetVertices(centres);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, rings);
        mesh.SetTriangles(triangles, 0, false);
        mesh.bounds = bounds;
    }
}
