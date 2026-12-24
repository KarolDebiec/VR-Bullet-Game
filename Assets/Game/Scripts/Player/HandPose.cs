using UnityEngine;
using UnityEngine.XR;

// Closes the glove with the grip and the index finger with the trigger.
public class HandPose : MonoBehaviour
{
    public XRNode hand = XRNode.LeftHand;
    public SkinnedMeshRenderer glove;
    public float speed = 14f;

    private const int GripShape = 0;
    private const int TriggerShape = 1;
    private float grip;
    private float trigger;

    private void Update()
    {
        InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
        float gripGoal;
        float triggerGoal;
        device.TryGetFeatureValue(CommonUsages.grip, out gripGoal);
        device.TryGetFeatureValue(CommonUsages.trigger, out triggerGoal);
        grip = Follow(GripShape, grip, gripGoal);
        trigger = Follow(TriggerShape, trigger, triggerGoal);
    }

    private float Follow(int shape, float value, float goal)
    {
        float next = Mathf.MoveTowards(value, goal, speed * Time.deltaTime);
        if (next != value)
        {
            glove.SetBlendShapeWeight(shape, next * 100f);
        }
        return next;
    }
}
