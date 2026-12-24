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

// A practice level where every campaign mechanic can be tried and swapped on the spot.
// It runs its own shots, so hitting, missing or firing again never ends the level.
public class ShootingRange : MonoBehaviour
{
    public RangeStation[] stations;
    public int current;

    [Header("Shot")]
    public float splitAngle = 15f;
    public Vector3 bulletSize = new Vector3(0.03f, 0.03f, 0.11f);
    public GameObject rehearsalBullet;
    public GameObject realBullet;
    public BulletTrack track;
    public Material ghostMaterial;
    public GameObject hitParticleEffect;
    public GameObject hitSoundEffect;

    [Header("Board")]
    public TextMeshPro titleText;
    public TextMeshPro ruleText;
    public TextMeshPro controlsText;
    public TextMeshPro statusText;
    public TextMeshPro handTip;

    [Header("Console")]
    public Renderer[] stationButtons;
    public TextMeshPro[] stationLabels;
    public Renderer speedButton;
    public TextMeshPro speedLabel;
    public Renderer menuButton;
    public Material buttonMaterial;
    public Material chosenMaterial;
    public Color labelColor = Color.white;
    public Color chosenLabelColor = Color.black;
    public float touchDepth = 0.05f;

    [Header("Input")]
    public bool readControllers = true; // off: something else fills in left and right
    public RangeHand left;
    public RangeHand right;

    private RangeHand lastLeft;
    private RangeHand lastRight;
    private GameController gameController;
    private RangeTake rightTake;
    private RangeTake leftTake;
    private Transform rightHand;
    private Transform floorMarker;
    private Transform head;
    private bool stickCentred = true;
    private bool leftTouching = true; // a hand that is already at a button when the range opens has to leave it first
    private bool rightTouching = true;
    private bool leaving;

    public Transform LeftHand { get; private set; }
    public bool LeftTriggerDown { get { return left.trigger && !lastLeft.trigger; } }
    public bool LeftGripDown { get { return left.grip && !lastLeft.grip; } }
    public bool LeftPrimaryDown { get { return left.primary && !lastLeft.primary; } }
    public bool LeftSecondaryDown { get { return left.secondary && !lastLeft.secondary; } }
    public RangeStation Station { get { return stations[current]; } }
    public RangeTake RightTake { get { return rightTake; } }
    public RangeTake LeftTake { get { return leftTake; } }
    public RangeShot MainShot { get { return rightTake.Shot; } }
    public RangePhase Phase { get { return rightTake.phase; } }
    public int TargetCount { get; private set; }

    private void Awake()
    {
        gameController = GameObject.FindGameObjectWithTag("GameController").GetComponent<GameController>();
        gameController.canShootMode = false; // the range fires the shots itself
        LeftController leftController = gameController.playerController.leftController;
        rightHand = gameController.rightController.transform;
        LeftHand = leftController.transform;
        rightTake = new RangeTake(this, gameController, false, rightHand,
            gameController.pistolBulletOrigin.transform, gameController.pistolController);
        leftTake = new RangeTake(this, gameController, true, LeftHand,
            LeftHand.Find("PistolBulletOriginLeft"), leftController.pistol.GetComponent<PistolController>());
        floorMarker = GameObject.FindWithTag("Indicator").transform;
        head = Camera.main.transform;
        foreach (RangeStation station in stations)
        {
            station.range = this;
            station.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        for (int i = 0; i < stations.Length; i++)
        {
            stationLabels[i].text = (i + 1) + "  " + stations[i].title;
        }
        // a trigger still held from the menu is not a shot
        lastLeft = Read(XRNode.LeftHand);
        lastRight = Read(XRNode.RightHand);
        Choose(current);
    }

    private void OnDestroy()
    {
        HideMarker();
    }

    private void Update()
    {
        if (leaving)
        {
            return; // the blocks are closing in
        }
        if (readControllers)
        {
            left = Read(XRNode.LeftHand);
            right = Read(XRNode.RightHand);
        }
        if (UseConsole())
        {
            return; // back to the menu
        }
        float delta = Time.deltaTime;
        Station.Live(delta);
        rightTake.Update(delta, right.trigger, right.trigger && !lastRight.trigger);
        if (Station.dualShots)
        {
            leftTake.Update(delta, left.trigger, LeftTriggerDown);
        }
        statusText.text = Station.dualShots ? DualStatus() : Station.Board(rightTake.Status());
        MarkFloor();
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

    // ---------------------------------------------------------------- the board

    // Each pistol has its own line of work, so the board follows both.
    private string DualStatus()
    {
        float gap = Mathf.Abs(leftTake.hitMoment - rightTake.hitMoment);
        if (leftTake.result != "" && rightTake.result != "" && gap < 2f)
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

    private void HideMarker()
    {
        if (floorMarker != null)
        {
            floorMarker.position = new Vector3(0f, -1000f, 0f);
        }
    }

    // ---------------------------------------------------------------- choosing a mechanic

    public void Choose(int index)
    {
        if (Station.gameObject.activeSelf)
        {
            rightTake.GetReady();
            leftTake.GetReady();
            Station.Leave();
        }
        rightTake.Forget();
        leftTake.Forget();
        Station.gameObject.SetActive(false);
        current = (index + stations.Length) % stations.Length;
        Station.gameObject.SetActive(true);
        Station.Clear();
        TargetCount = 0;
        foreach (Collider item in Station.GetComponentsInChildren<Collider>(true))
        {
            TargetCount += item.CompareTag("Target") ? 1 : 0;
        }
        LeftController leftController = gameController.playerController.leftController;
        leftController.pistol.SetActive(Station.dualShots);
        leftController.hand.SetActive(!Station.dualShots);
        for (int i = 0; i < stationButtons.Length; i++)
        {
            stationButtons[i].sharedMaterial = i == current ? chosenMaterial : buttonMaterial;
            stationLabels[i].color = i == current ? chosenLabelColor : labelColor;
        }
        titleText.text = (current + 1) + "  " + Station.title + "  <size=60%>Levels " + Station.levels + "</size>";
        ruleText.text = Station.rule;
        controlsText.text = Station.controls;
        ShowSpeed();
    }

    private void ShowSpeed()
    {
        speedLabel.text = "Playback: " + Station.playback + (Station.speedLocked ? " (fixed)" : "");
    }

    // Returns true when the player leaves for the menu. Nothing can be pressed while a shot is recorded,
    // and a stick or hand that was already there when it ends has to let go first.
    private bool UseConsole()
    {
        bool recording = rightTake.phase == RangePhase.Recording || leftTake.phase == RangePhase.Recording;
        if (Mathf.Abs(right.stick.x) < 0.3f)
        {
            stickCentred = true;
        }
        else if (stickCentred && Mathf.Abs(right.stick.x) > 0.7f)
        {
            stickCentred = false;
            if (!recording)
            {
                Choose(current + (right.stick.x > 0f ? 1 : -1));
            }
        }
        // a hand that holds the grip is flying or pulling something, not pressing buttons
        return Touch(LeftHand, true, !recording && !left.grip, ref leftTouching)
            || Touch(rightHand, false, !recording && !right.grip, ref rightTouching);
    }

    private bool Touch(Transform hand, bool leftHand, bool canPress, ref bool touching)
    {
        Renderer touched = null;
        foreach (Renderer button in stationButtons)
        {
            touched = IsTouching(hand, button) ? button : touched;
        }
        touched = IsTouching(hand, speedButton) ? speedButton : touched;
        touched = IsTouching(hand, menuButton) ? menuButton : touched;
        bool pressed = touched != null && !touching && canPress;
        touching = touched != null;
        if (!pressed)
        {
            return false;
        }
        Buzz(leftHand, 0.4f, 0.05f);
        if (touched == menuButton)
        {
            leaving = true;
            HideMarker();
            gameController.LeaveLevel();
            return true;
        }
        if (touched == speedButton)
        {
            if (!Station.speedLocked)
            {
                Station.playback = (RangeSpeed)(((int)Station.playback + 1) % 3);
                ShowSpeed();
            }
            return false;
        }
        Choose(System.Array.IndexOf(stationButtons, touched));
        return false;
    }

    private bool IsTouching(Transform hand, Renderer button)
    {
        Vector3 point = button.transform.InverseTransformPoint(hand.position + hand.forward * 0.04f);
        return Mathf.Abs(point.x) < 0.5f && Mathf.Abs(point.y) < 0.5f
            && Mathf.Abs(point.z) * button.transform.lossyScale.z < touchDepth;
    }
}
