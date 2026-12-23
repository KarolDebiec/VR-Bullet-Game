using UnityEngine;
using UnityEngine.Experimental.XR.Interaction;
using UnityEngine.SpatialTracking;
using UnityEngine.XR;

// OpenXR's own controller rotation points up along the grip. The guns need the direction the player points in,
// which OpenXR reports as a separate "pointer" pose. The position stays in the palm.
public class ControllerAimPose : BasePoseProvider
{
    public XRNode hand = XRNode.RightHand;

    private static readonly InputFeatureUsage<Quaternion> pointerRotation = new InputFeatureUsage<Quaternion>("PointerRotation");
    private static readonly Quaternion gripToPointer = Quaternion.Euler(60f, 0f, 0f); // only for runtimes without a pointer pose

    public override PoseDataFlags GetPoseFromProvider(out Pose output)
    {
        output = Pose.identity;
        InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
        PoseDataFlags found = PoseDataFlags.NoData;
        if (!device.isValid)
        {
            return found;
        }
        if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
        {
            output.position = position;
            found |= PoseDataFlags.Position;
        }
        if (device.TryGetFeatureValue(pointerRotation, out Quaternion rotation))
        {
            output.rotation = rotation;
            found |= PoseDataFlags.Rotation;
        }
        else if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation))
        {
            output.rotation = rotation * gripToPointer;
            found |= PoseDataFlags.Rotation;
        }
        return found;
    }
}
