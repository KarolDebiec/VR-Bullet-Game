using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class MenuLevelController : MonoBehaviour
{
    public GameController gameController;
    public GameObject chosenLevel;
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
            commisions.Add(comision.gameObject);
            commisionsOriginalPos.Add(comision.transform.position);
            commisionsOriginalRot.Add(comision.transform.rotation);
        }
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
        chosenLevel = null;
        chosenNumber = 0;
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

    public void ActivatedCommissionBox()
    {
        if(chosenLevel != null)
        {
            gameController.LoadLevel(chosenLevel, chosenNumber);
        }
    }
}
