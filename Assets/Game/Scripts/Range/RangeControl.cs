using UnityEngine;

public enum RangeControlKind { Lever, Slider, Wheel }

// Something the left hand can hold. It moves one thing in the room and springs back when let go.
public class RangeControl : MonoBehaviour
{
    public RangeControlKind kind;
    public string title;
    public string hint;
    public Transform handle; // the part that moves
    public Transform knob; // where the hand takes hold of it
    public Renderer[] lit; // lights up when the hand can hold it
    public Material litMaterial;
    public float travel = 70f; // degrees, or metres for a slider
    public float reach = 0.14f;
    public float springTime = 1.5f; // how long it takes to go all the way back

    [Header("What it moves")]
    public Transform prop; // none when it only lets something go, see RangeMover
    public Vector3 propMove;
    public Vector3 propTurn;

    private readonly RangeTrack track = new RangeTrack();
    private Material[] unlit;
    private Transform ghost;
    private Vector3 handleHome;
    private Quaternion handleTurn;
    private Vector3 propHome;
    private Quaternion propHomeTurn;
    private float value; // 0 at rest, 1 all the way
    private float pulled; // where the hand has it, also past the ends
    private float lastHand;

    public float Value { get { return value; } }

    public void Prepare(Transform propGhost)
    {
        ghost = propGhost;
        handleHome = handle.localPosition;
        handleTurn = handle.localRotation;
        if (prop != null)
        {
            propHome = prop.localPosition;
            propHomeTurn = prop.localRotation;
        }
        unlit = new Material[lit.Length];
        for (int i = 0; i < lit.Length; i++)
        {
            unlit[i] = lit[i].sharedMaterial;
        }
    }

    public float Distance(Vector3 hand)
    {
        return Vector3.Distance(hand, knob.position);
    }

    public void Light(bool on)
    {
        for (int i = 0; i < lit.Length; i++)
        {
            lit[i].sharedMaterial = on ? litMaterial : unlit[i];
        }
    }

    public void Rest()
    {
        value = 0f;
        MoveHandle();
        MoveProp();
        Light(false);
    }

    public void Grab(Vector3 hand)
    {
        pulled = value;
        lastHand = Along(hand);
    }

    public void Move(bool held, Vector3 hand, float delta)
    {
        if (held)
        {
            float now = Along(hand);
            pulled += (kind == RangeControlKind.Slider ? now - lastHand : Mathf.DeltaAngle(lastHand, now)) / travel;
            lastHand = now;
            value = Mathf.Clamp01(pulled);
        }
        else
        {
            value = Mathf.MoveTowards(value, 0f, delta / springTime);
        }
        MoveHandle();
    }

    // Where the hand is along the way this handle can move.
    private float Along(Vector3 hand)
    {
        Vector3 point = transform.InverseTransformPoint(hand);
        switch (kind)
        {
            case RangeControlKind.Lever:
                return Mathf.Atan2(-point.z, point.y) * Mathf.Rad2Deg; // towards the player
            case RangeControlKind.Slider:
                return point.x;
            default:
                return Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg; // clockwise
        }
    }

    private void MoveHandle()
    {
        switch (kind)
        {
            case RangeControlKind.Lever:
                handle.localRotation = Quaternion.Euler(-travel * value, 0f, 0f) * handleTurn;
                break;
            case RangeControlKind.Slider:
                handle.localPosition = handleHome + Vector3.right * travel * value;
                break;
            default:
                handle.localRotation = Quaternion.Euler(0f, 0f, -travel * value) * handleTurn;
                break;
        }
    }

    public void MoveProp()
    {
        Place(prop);
    }

    private void Place(Transform item)
    {
        if (item != null)
        {
            item.localPosition = propHome + propMove * value;
            item.localRotation = propHomeTurn * Quaternion.Euler(propTurn * value);
        }
    }

    public void StartRecording()
    {
        track.Clear();
        Record(0f);
    }

    public void Record(float time)
    {
        track.Add(time, new Vector3(value, 0f, 0f), Quaternion.identity);
        Place(ghost);
    }

    public void Replay(float time)
    {
        Vector3 position;
        Quaternion rotation;
        track.Read(time, out position, out rotation);
        value = position.x;
        MoveHandle();
        MoveProp();
    }
}
