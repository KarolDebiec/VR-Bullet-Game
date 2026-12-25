using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

// What one controller is doing this frame.
[System.Serializable]
public struct RangeHand
{
    public bool trigger;
    public bool grip;
    public bool primary; // X on the left hand, A on the right one
    public bool secondary; // Y on the left hand, B on the right one
    public Vector2 stick;
}

// A room that records and plays back its own shots, together with whatever the left hand does in them.
// ShootingRange is one with every mechanic to try, ContractRoom one with a single mechanic and a job to finish.
public abstract class RangeRoom : MonoBehaviour
{
    [Header("Shot")]
    public float splitAngle = 15f;
    public Vector3 bulletSize = new Vector3(0.03f, 0.03f, 0.11f);
    public GameObject rehearsalBullet;
    public GameObject realBullet;
    public BulletTrack track;
    public Material ghostMaterial;
    public GameObject hitParticleEffect;
    public GameObject hitSoundEffect;

    [Header("Words")]
    public TextMeshPro statusText;
    public TextMeshPro handTip;

    [Header("Input")]
    public bool readControllers = true; // off: something else fills in left and right
    public RangeHand left;
    public RangeHand right;

    protected GameController gameController;
    protected RangeTake rightTake;
    protected RangeTake leftTake;
    protected Transform rightHand;
    protected RangeHand lastLeft;
    protected RangeHand lastRight;
    protected readonly List<Collider> targets = new List<Collider>();
    private Transform floorMarker;
    private Transform head;

    public abstract RangeStation Station { get; }
    public virtual bool HasVerdict { get { return false; } } // it plays its own sounds for a hit and a miss
    public Transform LeftHand { get; private set; }
    public Transform RightMuzzle { get { return gameController.pistolBulletOrigin.transform; } }
    public bool LeftTriggerDown { get { return left.trigger && !lastLeft.trigger; } }
    public bool LeftGripDown { get { return left.grip && !lastLeft.grip; } }
    public bool RightGripDown { get { return right.grip && !lastRight.grip; } }
    public bool LeftPrimaryDown { get { return left.primary && !lastLeft.primary; } }
    public bool LeftSecondaryDown { get { return left.secondary && !lastLeft.secondary; } }
    public RangeTake RightTake { get { return rightTake; } }
    public RangeTake LeftTake { get { return leftTake; } }
    public RangeShot MainShot { get { return rightTake.Shot; } }
    public RangePhase Phase { get { return rightTake.phase; } }
    public int TargetCount { get { return targets.Count; } }
    public List<Collider> Targets { get { return targets; } }

    protected virtual void Awake()
    {
        gameController = GameObject.FindGameObjectWithTag("GameController").GetComponent<GameController>();
        gameController.canShootMode = false; // the room fires the shots itself
        LeftController leftController = gameController.playerController.leftController;
        rightHand = gameController.rightController.transform;
        LeftHand = leftController.transform;
        rightTake = new RangeTake(this, gameController, false, rightHand,
            gameController.pistolBulletOrigin.transform, gameController.pistolController);
        leftTake = new RangeTake(this, gameController, true, LeftHand,
            LeftHand.Find("PistolBulletOriginLeft"), leftController.pistol.GetComponent<PistolController>());
        floorMarker = GameObject.FindWithTag("Indicator").transform;
        head = Camera.main.transform;
    }

    protected virtual void Start()
    {
        // a trigger still held from the menu is not a shot
        lastLeft = Read(XRNode.LeftHand);
        lastRight = Read(XRNode.RightHand);
    }

    private void OnDestroy()
    {
        HideMarker();
    }

    // ---------------------------------------------------------------- every frame

    protected void ReadHands()
    {
        if (readControllers)
        {
            left = Read(XRNode.LeftHand);
            right = Read(XRNode.RightHand);
        }
    }

    protected void RunShots(float delta)
    {
        Station.Live(delta);
        rightTake.Update(delta, right.trigger, right.trigger && !lastRight.trigger);
        if (Station.dualShots)
        {
            leftTake.Update(delta, left.trigger, LeftTriggerDown);
        }
        MarkFloor();
    }

    protected void KeepHands()
    {
        lastLeft = left;
        lastRight = right;
    }

    private void LateUpdate()
    {
        string tip = Station.dualShots ? "" : Station.Tip();
        handTip.gameObject.SetActive(tip != "");
        handTip.text = tip;
        Vector3 position = LeftHand.position + Station.tipOffset;
        handTip.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.position));
    }

    private static RangeHand Read(XRNode node)
    {
        RangeHand hand = new RangeHand();
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        device.TryGetFeatureValue(CommonUsages.triggerButton, out hand.trigger);
        device.TryGetFeatureValue(CommonUsages.gripButton, out hand.grip);
        device.TryGetFeatureValue(CommonUsages.primaryButton, out hand.primary);
        device.TryGetFeatureValue(CommonUsages.secondaryButton, out hand.secondary);
        device.TryGetFeatureValue(CommonUsages.primary2DAxis, out hand.stick);
        return hand;
    }

    public void Buzz(bool leftHand, float strength, float seconds)
    {
        InputDevices.GetDeviceAtXRNode(leftHand ? XRNode.LeftHand : XRNode.RightHand).SendHapticImpulse(0, strength, seconds);
    }

    // ---------------------------------------------------------------- the station

    protected void OpenStation()
    {
        Station.gameObject.SetActive(true);
        Station.Clear();
        targets.Clear();
        foreach (Collider item in Station.GetComponentsInChildren<Collider>(true))
        {
            if (item.CompareTag("Target"))
            {
                targets.Add(item);
            }
        }
        LeftController leftController = gameController.playerController.leftController;
        leftController.pistol.SetActive(Station.dualShots);
        leftController.hand.SetActive(!Station.dualShots);
    }

    // Whether this pistol still has something to fire.
    public virtual bool CanFire(bool leftHand)
    {
        return true;
    }

    // What a camera in the room does not have to show.
    public virtual IEnumerable<Transform> AroundPlayer()
    {
        yield return LeftHand.root;
        yield return handTip.transform;
        yield return statusText.transform.parent;
    }

    // Each pistol has its own line of work, so the board follows both.
    protected string DualStatus()
    {
        float gap = Mathf.Abs(leftTake.hitMoment - rightTake.hitMoment);
        if (leftTake.TargetsHit > 0 && rightTake.TargetsHit > 0)
        {
            return "Both hit, " + gap.ToString("0.00", CultureInfo.InvariantCulture) + " s apart";
        }
        string leftStatus = leftTake.Status();
        string rightStatus = rightTake.Status();
        return "Left: " + (leftStatus == "" ? "ready" : leftStatus) + "  |  Right: " + (rightStatus == "" ? "ready" : rightStatus);
    }

    // The disc under the bullet shows how far away it is, as in the other levels.
    private void MarkFloor()
    {
        RangeTake take = Phase == RangePhase.Recording || !Station.dualShots ? rightTake : leftTake;
        RaycastHit hit;
        if (take.phase == RangePhase.Recording && take.Shot.flying
            && Physics.Raycast(take.Shot.position, Vector3.down, out hit, 10f, Physics.AllLayers, QueryTriggerInteraction.Collide)
            && hit.collider.CompareTag("Obstacle"))
        {
            floorMarker.position = hit.point;
        }
        else
        {
            HideMarker();
        }
    }

    protected void HideMarker()
    {
        if (floorMarker != null)
        {
            floorMarker.position = new Vector3(0f, -1000f, 0f);
        }
    }
}
