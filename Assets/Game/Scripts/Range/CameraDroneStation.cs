using UnityEngine;

// A camera drone the left hand flies and parks while the shot plays.
public class CameraDroneStation : RangeStation
{
    public RangeMonitor monitor;
    public Transform drone;
    public HandFlight flight = new HandFlight();

    public override void Clear()
    {
        monitor.TurnOff(); // the drone stays parked where the player left it
        flight.Park(drone);
    }

    public override void Live(float delta)
    {
        if (!monitor.On)
        {
            monitor.TurnOn();
        }
        flight.Fly(range, drone, delta);
        monitor.feed.transform.localRotation = Quaternion.Euler(flight.Pitch, 0f, 0f);
        monitor.caption.text = range.left.grip ? "Drone flying" : "Drone parked";
    }
}
