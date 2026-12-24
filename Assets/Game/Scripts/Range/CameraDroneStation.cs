using UnityEngine;

// A camera drone the left hand can fly at any moment: before the shot, while steering it and while it plays.
// It is a way to look, so it is never recorded and stays where it was left.
public class CameraDroneStation : RangeStation
{
    public RangeMonitor monitor;
    public Transform drone;
    public HandFlight flight;

    private void OnEnable()
    {
        flight.Park(drone.position, drone.eulerAngles.y);
    }

    public override void Live(float delta)
    {
        flight.Fly(range, delta);
        drone.SetPositionAndRotation(flight.Position, flight.Lean);
        monitor.feed.transform.rotation = flight.View; // the camera hangs level under the leaning drone
        monitor.caption.text = flight.Holding ? "LIVE  Drone flying" : "LIVE  Drone hovering";
    }

    private void LateUpdate()
    {
        flight.ShowStick(range, true);
    }

    public override string Tip()
    {
        return flight.Holding ? "Push to fly, twist to turn\nLet go to stop" : "Grip: grab the drone";
    }
}
