using UnityEngine;

// The left hand grabs the bullet in flight and drags it off its line.
public class TractorStation : RangeStation
{
    public LineRenderer beam;
    public float reach = 6f; // metres the bullet moves for each metre the hand moves
    public float maxPull = 6f;

    private readonly RangeTrack hand = new RangeTrack();
    private Vector3 lastHand;
    private bool holding;

    public override void Clear()
    {
        hand.Clear();
        holding = false;
        beam.enabled = false;
    }

    public override void Rehearse(float time, float delta)
    {
        RangeShot shot = range.MainShot;
        Vector3 position = range.LeftHand.position;
        bool wasHolding = holding;
        holding = range.left.grip && shot.flying;
        if (holding && wasHolding)
        {
            Vector3 pull = (position - lastHand) * reach;
            pull.z = 0f; // the beam bends the shot, it never speeds it up or slows it down
            shot.position += Vector3.ClampMagnitude(pull, maxPull * delta);
        }
        lastHand = position;
        hand.Add(time, position, Quaternion.identity, holding);
        Draw(holding, position);
    }

    public override void Replay(float time)
    {
        if (hand.Empty)
        {
            return;
        }
        Vector3 position;
        Quaternion rotation;
        bool held = hand.Read(time, out position, out rotation);
        Draw(held && !range.MainShot.done, position);
    }

    public override string Status()
    {
        return holding ? "Beam holding" : "";
    }

    private void Draw(bool on, Vector3 from)
    {
        beam.enabled = on;
        if (on)
        {
            beam.SetPosition(0, from);
            beam.SetPosition(1, range.MainShot.position);
        }
    }
}
