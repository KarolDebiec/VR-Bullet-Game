using UnityEngine;

// World Handle: a small model of the room sits above the left hand.
// Hold the grip and twist the wrist to turn the real room around its pivot in quarter turns.
public class HandleStation : RangeStation
{
    public Transform room;
    public Transform miniature;
    public Transform miniatureRoom;
    public Transform miniatureBullet;
    public Vector3 miniatureOffset = new Vector3(0f, 0.17f, 0.04f);
    public float twist = 1.5f; // how much further the room turns than the wrist
    public float turnSpeed = 300f;

    private readonly RangeTrack turns = new RangeTrack();
    private float angle;
    private float goal;
    private float heldGoal;
    private float heldRoll;
    private bool holding;

    public override void Clear()
    {
        angle = 0f;
        goal = 0f;
        holding = false;
        Turn(Quaternion.identity);
        miniatureBullet.gameObject.SetActive(false);
    }

    public override void Begin()
    {
        base.Begin();
        turns.Clear();
        turns.Add(0f, Vector3.zero, Quaternion.identity);
    }

    public override void Rehearse(float time, float delta)
    {
        float roll = Roll(range.LeftHand);
        if (range.left.grip && !holding) // the grip may already be held when the shot starts
        {
            heldRoll = roll;
            heldGoal = goal;
        }
        holding = range.left.grip;
        if (range.left.grip)
        {
            float before = goal;
            goal = heldGoal + Mathf.Round(Mathf.DeltaAngle(heldRoll, roll) * twist / 90f) * 90f;
            if (goal != before)
            {
                range.MainShot.track.Mark();
                range.Buzz(true, 0.6f, 0.06f);
            }
        }
        angle = Mathf.MoveTowards(angle, goal, turnSpeed * delta);
        Quaternion turned = Quaternion.Euler(0f, 0f, angle);
        turns.Add(time, Vector3.zero, turned);
        Turn(turned);
    }

    public override void Replay(float time)
    {
        Vector3 position;
        Quaternion turned;
        turns.Read(time, out position, out turned);
        Turn(turned);
    }

    public override string Tip()
    {
        return range.Phase == RangePhase.Recording ? "Hold the grip and twist" : "";
    }

    private void LateUpdate()
    {
        miniature.position = range.LeftHand.position + miniatureOffset;
        RangeShot shot = range.MainShot;
        bool visible = shot != null && !shot.done && range.Phase != RangePhase.Ready;
        miniatureBullet.gameObject.SetActive(visible);
        if (visible)
        {
            miniatureBullet.localPosition = shot.position - room.position + miniatureRoom.localPosition;
        }
    }

    private void Turn(Quaternion turned)
    {
        room.localRotation = turned;
        miniatureRoom.localRotation = turned;
    }

    private static float Roll(Transform hand)
    {
        Vector3 level = Vector3.ProjectOnPlane(Vector3.up, hand.forward);
        return Vector3.SignedAngle(level, hand.up, hand.forward);
    }
}
