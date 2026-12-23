using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuLevelController : MonoBehaviour
{
    public GameController gameController;
    public GameObject chosenLevel;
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
        Debug.Log("menu level has beem setup");
    }

    public void ActivatedCommissionBox()
    {
        if(chosenLevel != null)
        {
            gameController.LoadLevel(chosenLevel);
        }
    }
}
