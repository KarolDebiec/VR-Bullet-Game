using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR;

[System.Serializable]
public class PrimaryButtonEvent : UnityEvent<bool> { }

public class GameController : MonoBehaviour
{
    //Levels
    public GameObject menuLevel;
    public GameObject activeLevel;
    //
    private GameObject levelToLoad;
    private int jobNumber; // of the level that is being played, 0 when it does not count

    public PlayerController playerController;


    public GameObject virtualBulletPrefab;
    public GameObject realBulletPrefab;
    public BulletController virtualBulletController;
    public RealBulletController realBulletController;
    public Vector3 originPos;
    public GameObject pistolBulletOrigin;
    public GameObject bulletTrail;
    public float bulletDistance;//refers to virtual bullet //from 0 to 1 where 1 is fulldistance ahead and 0 is the end of the bullets available distance
    private float realBulletDistance;
    public float maxBulletDistance = 10.0f;


    public bool canShootMode = false;
    public bool canFireVirtBullet = true;
    public bool canFireRealBullet = false;

    public PrimaryButtonEvent primaryButtonPress;

    private bool lastButtonState = false;
    private List<InputDevice> devicesWithPrimaryButton;

    public GameObject rightController;
    public GameObject dotsContainer;

    public AudioSource audioSource;
    public AudioClip winClip;
    public AudioClip missClip;
    public AudioClip nobulletsClip;

    public GameObject environmentHolder;
    public LevelChange levelChange; // without one, levels are swapped after a short wait


    public PistolController pistolController;
    public int bulletsAmount;
    public int maxBulletsAmount;


    public float waitTime;
    private float wTime;
    private bool wait = false;
    private bool waitForMenuLevel = false;
    private bool waitForLevel = false;

    public bool isTriggerPressed = false;

    private bool hasPlayerWonLevel = false;

    private void Awake()
    {
        if (primaryButtonPress == null)
        {
            primaryButtonPress = new PrimaryButtonEvent();
        }

        devicesWithPrimaryButton = new List<InputDevice>();

       // pistolController = GameObject.FindGameObjectWithTag("Pistol").GetComponent<PistolController>();
    }

    void OnEnable()
    {
        List<InputDevice> allDevices = new List<InputDevice>();
        InputDevices.GetDevices(allDevices);
        foreach (InputDevice device in allDevices)
            InputDevices_deviceConnected(device);

        InputDevices.deviceConnected += InputDevices_deviceConnected;
        InputDevices.deviceDisconnected += InputDevices_deviceDisconnected;
    }

    private void OnDisable()
    {
        InputDevices.deviceConnected -= InputDevices_deviceConnected;
        InputDevices.deviceDisconnected -= InputDevices_deviceDisconnected;
        devicesWithPrimaryButton.Clear();
    }

    private void InputDevices_deviceConnected(InputDevice device)
    {
        bool discardedValue;
        if (device.TryGetFeatureValue(CommonUsages.triggerButton, out discardedValue))
        {
            devicesWithPrimaryButton.Add(device); // Add any devices that have a primary button.
        }
    }

    private void InputDevices_deviceDisconnected(InputDevice device)
    {
        if (devicesWithPrimaryButton.Contains(device))
            devicesWithPrimaryButton.Remove(device);
    }

    // Update is called once per frame
    void Update()
    {
        if(wait)
        {
            wTime -= Time.deltaTime;
            if(wTime < 0)
            {
                wait = false;
                if (waitForMenuLevel)
                {
                    LoadLevel2();
                    waitForMenuLevel = false;
                }
                else if (waitForLevel)
                {
                    LeaveLevel();
                    waitForLevel = false;
                }
            }
        }
        bool tempState = false;
        foreach (var device in devicesWithPrimaryButton)
        {
            if ((device.characteristics & InputDeviceCharacteristics.Right) != 0)
            {
                bool primaryButtonState = false;
                tempState = device.TryGetFeatureValue(CommonUsages.triggerButton, out primaryButtonState) // did get a value
                            && primaryButtonState // the value we got
                            || tempState; // cumulative result from other controllers
            }
        }
        if (tempState != lastButtonState) // Button state changed since last frame
        {
            // followed in the menu too, so a trigger that is already held when a level starts is not a shot
            lastButtonState = tempState;
            if (canShootMode)
            {
                TriggerChanged(tempState);
            }
        }
        if(virtualBulletController != null)
        {
            realBulletDistance = virtualBulletController.distance;
            bulletDistance = realBulletDistance / maxBulletDistance;
        }
    }

    private void TriggerChanged(bool pressed)
    {
        isTriggerPressed = pressed;
        primaryButtonPress.Invoke(pressed);
        if (canFireRealBullet && !isTriggerPressed && bulletsAmount > 0)
        {
            virtualBulletController.EndTracking();
            FireRealBullet();
            canFireRealBullet = false;
        }
        if (canFireVirtBullet && isTriggerPressed && bulletsAmount > 0)
        {
            PulledTrigger();
            canFireVirtBullet = false;
            canFireRealBullet = true;
        }
    }

    private void ResetShooting()// nothing fired in one level may reach the next one
    {
        if (virtualBulletController != null)
        {
            virtualBulletController.HideIndicator();
            virtualBulletController.Dest();
        }
        if (realBulletController != null)
        {
            Destroy(realBulletController.gameObject);
        }
        isTriggerPressed = false;
        canFireVirtBullet = true;
        canFireRealBullet = false;
        clearDots();
        ClearBulletTrail();
    }

    public void GetTrackToRealBullet()
    {
        realBulletController.bulletPositions = virtualBulletController.bulletPositions;
        realBulletController.bulletRotations = virtualBulletController.bulletRotations;
    }

    public void PulledTrigger()
    {
        GameObject virtualBullet = Instantiate(virtualBulletPrefab, pistolBulletOrigin.transform.position, pistolBulletOrigin.transform.rotation);
        virtualBulletController = virtualBullet.GetComponent<BulletController>();
        virtualBulletController.distance = maxBulletDistance;
       // Debug.Log("Trigger pulled!!!");
    }

    private void FireRealBullet()
    {
        GameObject realBullet = Instantiate(realBulletPrefab, pistolBulletOrigin.transform.position, pistolBulletOrigin.transform.rotation);
        realBulletController = realBullet.GetComponent<RealBulletController>();
        GetTrackToRealBullet();
        bulletsAmount--;
        pistolController.PistolShot();
        realBulletController.startReplay = true;
    }

    public void VirtualBulletStopped()
    {
        canFireRealBullet = true;
    }
    public void clearDots()
    {
        foreach (Transform child in dotsContainer.transform)
        {
            Destroy(child.gameObject);
        }
    }

    public void targetHit()
    {
        audioSource.clip = winClip;
        audioSource.Play();
        //tutaj odpalic transition sceny
        activeLevel.GetComponent<LevelController>().StartDisappearing();
        canShootMode = false; // no more shots while the level disappears
        wait = true;
        wTime = waitTime;
        waitForLevel = true;
        hasPlayerWonLevel = true;
        JobRecord.Finish(jobNumber);
    }
    public void outOfBullets()
    {
        audioSource.clip = nobulletsClip;
        audioSource.Play();
        //tutaj odpalic transition sceny
        activeLevel.GetComponent<LevelController>().StartDisappearing();
        canShootMode = false; // no more shots while the level disappears
        wait = true;
        wTime = waitTime;
        waitForLevel = true;
    }

    public void obstacleHit()
    {
        audioSource.clip = missClip;
        audioSource.Play();
    }

    public void LoadLevel(GameObject level, int number = 0)// this and loadmenulevel is to be changed
    {
        if (levelChange != null)
        {
            if (levelChange.Play(LoadLevel2))
            {
                levelToLoad = level;
                jobNumber = number;
                hasPlayerWonLevel = false;
                menuLevel.GetComponent<LevelController>().StartDisappearing();
            }
            return;
        }
        levelToLoad = level;
        jobNumber = number;
        wait = true;
        waitForMenuLevel = true;
        wTime = waitTime;
        hasPlayerWonLevel = false;
        menuLevel.GetComponent<LevelController>().StartDisappearing();
    }
    public void LoadLevel2()
    {
        ResetShooting();
        bulletsAmount = maxBulletsAmount;
        pistolController.ResetPistol();
        canShootMode = true;
        menuLevel.GetComponent<MenuLevelController>().PutCommissionsBack();
        menuLevel.SetActive(false);
        hasPlayerWonLevel = false;
        playerController.ControllersToPistol();
        activeLevel = Instantiate(levelToLoad);
        activeLevel.transform.parent = environmentHolder.transform;
    }

    // Back to the menu, with the change of level around it.
    public void LeaveLevel()
    {
        if (levelChange == null)
        {
            LoadMenuLevel();
        }
        else
        {
            levelChange.Play(LoadMenuLevel);
        }
    }

    public void LoadMenuLevel()
    {
        ResetShooting();
        levelToLoad = null; // so it can be unloaded
        playerController.ControllersToHands();
        canShootMode = false;
        hasPlayerWonLevel = false;
        if (activeLevel != null)
        {
            activeLevel.SetActive(false); // gives the sky back before the menu sets its own
            Destroy(activeLevel);
        }
        menuLevel.SetActive(true);
        menuLevel.GetComponent<MenuLevelController>().SetupMenuLevel();
        menuLevel.GetComponent<LevelController>().StartShowing();
    }
    public void ClearBulletTrail()
    {
        //Debug.Log("czyszczenie toru");
        foreach (Transform child in bulletTrail.transform) {
            Destroy(child.gameObject);
        }
    }

    public void BulletEnd()// is invoked when real bullet ended either by hitting something or by running to the end of the trail
    {
        if(bulletsAmount <= 0 && !hasPlayerWonLevel)
        {
            Debug.Log("No bullets no fun");
            outOfBullets();
        }
    }
}
