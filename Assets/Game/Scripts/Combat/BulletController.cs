using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BulletController : MonoBehaviour
{
    public float speed;
    public Vector3 dir;
    private Vector3 originalDir;
    public float maxSpeed = 10f;
    public float minSpeed = 1f;

    public float rotationStrenght = 0.4f;

    public float distance=10f;

    public List<Vector3> bulletPositions; // holds a progressive path over time of the bullet
    public List<Quaternion> bulletRotations; // holds a rotaiton over time of the bullet

    private float time = 0f;

    private bool fired = true;
    private bool ended;

    public float trackingRate = 0.12f;

    public GameController gameController;

    public GameObject dotsContainer;
    public BulletTrack track; // draws the path while it is being recorded
    private BulletTrack drawnTrack;
    private float age;

    public GameObject rightController;

    public float maxRayDistance = 100f; // The maximum distance of the raycast
    public GameObject objectToMove; // The object to move

    // Start is called before the first frame update
    void Start()
    {
        gameController = GameObject.FindWithTag("GameController").GetComponent<GameController>();
        rightController = gameController.rightController;
        dotsContainer = gameController.dotsContainer;
        gameController.originPos = transform.position;
        originalDir = new Vector3(rightController.transform.localRotation.eulerAngles.x, rightController.transform.localRotation.eulerAngles.y,0);
        objectToMove = GameObject.FindWithTag("Indicator");
        // setup origin
        bulletPositions.Add(gameObject.transform.position);
        bulletRotations.Add(gameObject.transform.localRotation);
        drawnTrack = Instantiate(track, dotsContainer.transform);
        drawnTrack.Add(transform.position, age);
    }

    // Update is called once per frame
    void Update()
    {
        if(distance > 0 && fired)
        {
            dir = (new Vector3(rightController.transform.localRotation.eulerAngles.x, rightController.transform.localRotation.eulerAngles.y, 0) )* rotationStrenght;
            distance -= speed * Time.deltaTime;
            //transform.Rotate(dir * speed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(rightController.transform.localRotation.eulerAngles.x, rightController.transform.localRotation.eulerAngles.y, 0);
            transform.Translate(Vector3.forward * speed * Time.deltaTime);


            age += Time.deltaTime;
            drawnTrack.Add(transform.position, age);
            time += Time.deltaTime;
            if (time > trackingRate)
            {
                time = 0;
                bulletPositions.Add(gameObject.transform.position);
                bulletRotations.Add(gameObject.transform.localRotation);
            }

            // Create a ray that points downwards from the origin of the object
            Ray ray = new Ray(transform.position, Vector3.down);

            RaycastHit hit;

            // Perform the raycast
            if (Physics.Raycast(ray, out hit, maxRayDistance))
            {
                // If we hit something, move the other object to the hit position
                if(hit.transform.gameObject.tag == "Obstacle")
                {
                    objectToMove.transform.position = hit.point;
                }
            }
        }
        else if (!ended)
        {
            fired = false;
            ended = true;
            bulletPositions.Add(gameObject.transform.position);
            bulletRotations.Add(gameObject.transform.localRotation);
            HideIndicator();
            gameController.VirtualBulletStopped();
        }
    }
    public void HideIndicator()
    {
        if (objectToMove != null)
        {
            objectToMove.transform.position = new Vector3(0, -1000, 0);
        }
    }

    public void EndTracking()
    {
        bulletPositions.Add(gameObject.transform.position);
        bulletRotations.Add(gameObject.transform.localRotation);
        fired = false;
        ended = true;
        HideIndicator();
        gameController.VirtualBulletStopped();
        //Dest();
    }


    public void FireVirtualBullet()
    {
        fired = true;
    }
    public void Dest()
    {
        Destroy(gameObject);
    }
}
