using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class MenuLevelController : MonoBehaviour
{
    public GameController gameController;
    public GameObject chosenLevel;
    private ResourceRequest loading; // the chosen level, when it is not part of the menu
    public int chosenNumber; // of the job, 0 when it is not one of the numbered ones
    public ArchiveDrawer archive; // where the finished jobs are, not every menu has one
    public GameObject lever;
    public GameObject commissionHolder;
    public List<GameObject> commisions;
    public List<Vector3> commisionsOriginalPos;
    private readonly List<Quaternion> commisionsOriginalRot = new List<Quaternion>();
    public void Start()
    {
        foreach (Transform comision in commissionHolder.transform)
        {
            if (!commisions.Contains(comision.gameObject))
            {
                AddCommission(comision.gameObject);
            }
        }
    }

    public void AddCommission(GameObject comision)
    {
        commisions.Add(comision);
        commisionsOriginalPos.Add(comision.transform.position);
        commisionsOriginalRot.Add(comision.transform.rotation);
    }

    public void RemoveCommission(GameObject comision)
    {
        int i = commisions.IndexOf(comision);
        commisions.RemoveAt(i);
        commisionsOriginalPos.RemoveAt(i);
        commisionsOriginalRot.RemoveAt(i);
    }

    // The level the lever starts. With a path it is loaded in the meantime.
    public void Choose(GameObject level, string path, int number)
    {
        chosenLevel = level;
        chosenNumber = number;
        loading = level == null && !string.IsNullOrEmpty(path) ? Resources.LoadAsync<GameObject>(path) : null;
    }

    public void SetupMenuLevel()// call this every time menu level is set active
    {
        //
        lever.GetComponent<LeverController>().ResetPosition();
        //
        int i = 0;
        foreach (GameObject comision in commisions)
        {
            comision.transform.SetPositionAndRotation(commisionsOriginalPos[i], commisionsOriginalRot[i]);
            if (comision.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            i++;
        }
        //
        Choose(null, null, 0);
        Resources.UnloadUnusedAssets(); // the level that was just played
        Debug.Log("menu level has beem setup");
    }

    // Call this before the menu level is hidden. A commission that is held is not in the menu but at the top of the scene,
    // so without this it would stay in the hand for the whole level.
    public void PutCommissionsBack()
    {
        if (archive != null)
        {
            archive.LetGo();
        }
        foreach (GameObject comision in commisions)
        {
            XRGrabInteractable grab = comision.GetComponent<XRGrabInteractable>();
            if (grab != null && grab.isSelected)
            {
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            }
        }
    }

    // A short tick for the hand that holds this.
    public void Buzz(XRGrabInteractable held)
    {
        PlayerController player = gameController.playerController;
        if (held.isSelected)
        {
            bool left = held.interactorsSelecting[0].transform.IsChildOf(player.leftController.transform);
            InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand).SendHapticImpulse(0, 0.35f, 0.03f);
        }
    }

    public void ActivatedCommissionBox()
    {
        if (chosenLevel == null && loading != null)
        {
            chosenLevel = loading.asset as GameObject; // waits for the rest of it, if there is any
        }
        if(chosenLevel != null)
        {
            gameController.LoadLevel(chosenLevel, chosenNumber);
        }
    }
}
