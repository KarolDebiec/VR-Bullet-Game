using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RealBulletController : MonoBehaviour
{
    public float bulletSpeed;
    public float bulletRotationSpeed;
    public GameObject hitParticleEffectPrefab;

    public List<Vector3> bulletPositions; // holds a progressive path over time of the bullet
    public List<Quaternion> bulletRotations; // holds a rotaiton over time of the bullet
    public bool startReplay;
    public int posIndex = 0;

    public GameController gameController;

    public GameObject track;

    public GameObject redLine;
    private GameObject redLineInstance;
    private LineController redLineController;
    public GameObject greenLine;
    private GameObject greenLineInstance;
    private LineController greenLineController;
    private GameObject bulletTrail;


    public GameObject bullethitSoundEffect;

    private BoxCollider box;
    private bool ended; // a bullet can only end once
    private static readonly RaycastHit[] sweepHits = new RaycastHit[32];
    void Start()
    {
        box = GetComponent<BoxCollider>();
        gameController = GameObject.FindWithTag("GameController").GetComponent<GameController>();
        bulletTrail = gameController.bulletTrail;
        gameController.ClearBulletTrail();
        greenLineInstance = Instantiate(greenLine, new Vector3(0, 0, 0), Quaternion.identity);
        greenLineInstance.transform.parent = bulletTrail.transform;
        greenLineController = greenLineInstance.GetComponent<LineController>();
    }

    // Update is called once per frame
    void Update()
    {
        if(startReplay && !ended)
        {
            // one frame can pass several points of the path, so the speed does not depend on the frame rate
            float distanceLeft = bulletSpeed * Time.deltaTime;
            while (distanceLeft > 0f)
            {
                Vector3 nextPosition = Vector3.MoveTowards(transform.position, bulletPositions[posIndex], distanceLeft);
                distanceLeft -= Vector3.Distance(transform.position, nextPosition);
                if (HitOnTheWay(nextPosition))
                {
                    return;
                }
                transform.position = nextPosition;
                if (nextPosition != bulletPositions[posIndex])
                {
                    break;
                }
                greenLineController.AddPoint(bulletPositions[posIndex]);
                posIndex++;
                if (posIndex >= bulletPositions.Count)
                {
                    startReplay = false;
                    BulletEnded();
                    return;
                }
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, bulletRotations[posIndex], bulletRotationSpeed * Time.deltaTime);
        }
    }

    // Between physics steps the bullet moves further than thin colliders are deep, so check the whole path.
    private bool HitOnTheWay(Vector3 nextPosition)
    {
        Vector3 move = nextPosition - transform.position;
        float distance = move.magnitude;
        if (distance <= 0f)
        {
            return false;
        }
        Vector3 direction = move / distance;
        Vector3 halfExtents = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;
        int count = Physics.BoxCastNonAlloc(transform.TransformPoint(box.center), halfExtents, direction, sweepHits,
            transform.rotation, distance, Physics.AllLayers, QueryTriggerInteraction.Collide);

        Collider closest = null;
        float closestDistance = Mathf.Infinity;
        for (int i = 0; i < count; i++)
        {
            Collider other = sweepHits[i].collider;
            // same rules as OnTriggerEnter: only triggers count and controllers are ignored
            if (other.isTrigger && other.tag != "Controller" && sweepHits[i].distance < closestDistance)
            {
                closest = other;
                closestDistance = sweepHits[i].distance;
            }
        }
        if (closest == null)
        {
            return false;
        }
        transform.position += direction * closestDistance;
        OnTriggerEnter(closest);
        return true;
    }
    private void OnTriggerEnter(Collider other)
    {
        if (ended)
        {
            return;
        }
        Debug.Log(other.name + " hit");
        if(other.tag =="Target")
        {
            Debug.Log("you win!!");
            GameObject hitParticleEffect = Instantiate(hitParticleEffectPrefab, this.transform.position, this.transform.rotation);
            Instantiate(bullethitSoundEffect, this.transform.position, this.transform.rotation);
            gameController.targetHit();
            if (other.TryGetComponent<RagdollActivator>(out var ragdoll))
            {
                ragdoll.ActivateRagdoll();
            }
            else
            {
                Animator animator = other.GetComponentInChildren<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.SetTrigger("Hit");
                }
            }
            BulletEnded();
        }
        else if (other.tag == "Controller")// if it hits controller nothing happens
        {

        }
        else if (other.tag == "Obstacle")
        {
            GameObject hitParticleEffect = Instantiate(hitParticleEffectPrefab, this.transform.position, this.transform.rotation);
            Instantiate(bullethitSoundEffect, this.transform.position, this.transform.rotation);

            redLineInstance = Instantiate(redLine, new Vector3(0, 0, 0), Quaternion.identity);
            redLineInstance.transform.parent = bulletTrail.transform;
            redLineController = redLineInstance.GetComponent<LineController>();
            int bulletsAmount = bulletPositions.Count;
            redLineController.AddPoint(transform.position);
            for (int i = posIndex; i < bulletsAmount; i++)
            {
                redLineController.AddPoint(bulletPositions[i]);
            }
            other.GetComponent<ObstacleController>().ObstacleHit();
            gameController.obstacleHit();
            BulletEnded();
        }
        else
        {
            Debug.Log("you lose!");
            Instantiate(bullethitSoundEffect, this.transform.position, this.transform.rotation);
            gameController.obstacleHit();
            BulletEnded();
        }
    }
    void BulletEnded()
    {
        ended = true;
        gameController.clearDots();
        if (gameController.virtualBulletController != null)
        {
            gameController.virtualBulletController.Dest();
        }
        gameController.canFireVirtBullet = true;
        gameController.BulletEnd();
        Destroy(gameObject);
    }
}
