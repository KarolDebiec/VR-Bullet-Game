using UnityEngine;

// Flying a drone with the left hand: hold the grip and it copies the hand, let go and it parks.
[System.Serializable]
public class HandFlight
{
    public float reach = 8f; // metres of flight for each metre the hand moves
    public float turn = 1.5f;
    public float smoothTime = 0.12f;
    public float maxSpeed = 5f;
    public Vector3 lowest = new Vector3(-3.5f, 0.4f, 1.2f);
    public Vector3 highest = new Vector3(3.5f, 3.1f, 9f);

    private Vector3 goal;
    private Vector3 velocity;
    private Vector3 lastHand;
    private Vector3 lastAngles;
    private float yaw;
    private float pitch;
    private bool holding;

    public float Pitch { get { return pitch; } }

    public void Park(Transform drone)
    {
        goal = drone.position;
        velocity = Vector3.zero;
        yaw = drone.eulerAngles.y;
        holding = false;
    }

    public void Fly(ShootingRange range, Transform drone, float delta)
    {
        Vector3 hand = range.LeftHand.position;
        Vector3 angles = range.LeftHand.eulerAngles;
        if (range.left.grip && holding)
        {
            goal += (hand - lastHand) * reach;
            goal = Vector3.Max(lowest, Vector3.Min(highest, goal));
            yaw += Mathf.DeltaAngle(lastAngles.y, angles.y) * turn;
            pitch = Mathf.Clamp(pitch + Mathf.DeltaAngle(lastAngles.x, angles.x) * turn, -70f, 70f);
        }
        holding = range.left.grip; // the grip may already be held when the flight starts
        lastHand = hand;
        lastAngles = angles;
        drone.position = Vector3.SmoothDamp(drone.position, goal, ref velocity, smoothTime, maxSpeed, delta);
        drone.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}
