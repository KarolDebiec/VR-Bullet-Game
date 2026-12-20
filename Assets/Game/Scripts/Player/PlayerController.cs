using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Assets.Pixelation.Scripts;
public class PlayerController : MonoBehaviour
{
    public Pixelation pixelationController;
    public RightController rightController;
    public LeftController leftController;
    public int mode = 0; // 0 - right handed, 1 - left handed

    public bool pixelate = false;
    public float pixelationRate = 1;
    private int minBlockCount = 64;
    private int maxBlockCount = 512;
    private void Update()
    {
        if(pixelate)
        {
            if(pixelationController.enabled == false)
            {
                pixelationController.enabled = true;
            }
            if (minBlockCount+1 < pixelationController.BlockCount)
            {
                pixelationController.BlockCount -= pixelationRate * Time.deltaTime * Mathf.Log(pixelationController.BlockCount*100);
            }
            else if(minBlockCount >= pixelationController.BlockCount)
            {
                pixelationController.BlockCount = minBlockCount;
            }
        }
        else
        {
            if (maxBlockCount > pixelationController.BlockCount)
            {
                pixelationController.BlockCount += pixelationRate * Time.deltaTime * Mathf.Log(pixelationController.BlockCount * 100);
            }
            else if (maxBlockCount <= pixelationController.BlockCount)
            {
                pixelationController.BlockCount = maxBlockCount;
                pixelationController.enabled = false;
            }
        }
    }
    public void SwitchHands()
    {
        if(mode == 0)
        {
            rightController.dominantHand = false;
            leftController.dominantHand = true;
            rightController.UpdateController(); 
            leftController.UpdateController();
            mode = 1;
        }
        else
        {
            rightController.dominantHand = true;
            leftController.dominantHand = false;
            rightController.UpdateController();
            leftController.UpdateController();
            mode = 0;
        }
    }
    public void ControllersToHands()
    {
        rightController.ToHand();
        leftController.ToHand();
    }
    public void ControllersToPistol()
    {
        rightController.ToPistol();
        leftController.ToPistol();
    }
}
