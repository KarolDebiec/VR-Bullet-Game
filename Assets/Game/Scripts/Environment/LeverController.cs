using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class LeverController : MonoBehaviour
{
    /*
    obiekt ktory jest pivotem 
    dzwignia ma collider i jak go zlapie reka to liczy odlegosc reki od
    albo look at albo odlgelosc punktu od pivota
    */
    public GameObject target;
    public GameObject targetRightHand;
    public float LeverBound;
    public float maxAngle = 60f;
    public bool oneWay = false; // only towards the left side of its base
    public float returnSpeed = 240f; // degrees per second, once it is let go
    //public float MaxRotationBound;
    //public float MinRotationBound;
    public bool tracking = false;
    public ChooseBoxController chooseBoxController;

    private void Update()
    {
        if (tracking)
        {
            // measured in the base of the lever, so it works whichever way the base is turned
            Vector3 hand = transform.parent.InverseTransformPoint(target.transform.position) - transform.localPosition;
            float angle = Mathf.Clamp(Mathf.Atan2(-hand.x, hand.y) * Mathf.Rad2Deg, oneWay ? 0f : -maxAngle, maxAngle);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (Mathf.Abs(gameObject.transform.localRotation.z) > LeverBound)
            {
                //Debug.Log("lever przekrecilo");
                ResetPosition();
                //gameObject.transform.localRotation = Quaternion.identity;
                chooseBoxController.PulledLever();
                tracking = false;
            }
        }
        else
        {
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.identity, returnSpeed * Time.deltaTime);
        }
    }

    public void ResetPosition()
    {
        gameObject.transform.localRotation = Quaternion.identity;
    }
    public void StartTrackHand()
    {
        //Debug.Log("zalapo cos lever");
        // either hand can grab the lever, so follow the one that is holding it
        XRBaseInteractable interactable = GetComponent<XRBaseInteractable>();
        target = interactable.isSelected ? interactable.interactorsSelecting[0].transform.gameObject : targetRightHand;
        tracking = true;
    }
    public void StopTrackHand()
    {
        //Debug.Log("puszczono lever");
        tracking = false;
    }
    
    public void DebugTest()
    {
        Debug.Log("zalapo cos lever");
    }
}
