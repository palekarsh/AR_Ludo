using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PhysicsDiceRoller : MonoBehaviour
{
    [Header("Throw Settings")]
    public float throwForce = 3f;    // upward/sideways push
    public float torqueForce = 10f;  // spin force

    [Header("Spawn Settings")]
    public Transform boardCenter;    // optional reference
    public float spawnHeight = 0.5f; // height above board

    [Header("Face Mapping (opposites sum to 7)")]
    public int posY = 1;
    public int negY = 6;
    public int posX = 3;
    public int negX = 4;
    public int posZ = 2;
    public int negZ = 5;

    private Rigidbody rb;
    private bool isRolling = false;

    private Vector3 spawnPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void Start()
    {
        // Save the starting position (once)
        spawnPosition = boardCenter != null
            ? boardCenter.position + Vector3.up * spawnHeight
            : transform.position;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && !isRolling)
        {
            RollDice();
        }

        if (isRolling && rb.IsSleeping())
        {
            int faceValue = GetTopFace();
            Debug.Log("Dice landed on face: " + faceValue);
            isRolling = false;
        }
    }

    void RollDice()
    {
        // Reset to the exact spawn position, but give random rotation
        transform.position = spawnPosition;
        transform.rotation = Random.rotation;

        // Reset velocity
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Add force (random sideways + upward)
        Vector3 forceDir = (Vector3.up + Random.onUnitSphere * 0.5f).normalized;
        rb.AddForce(forceDir * throwForce, ForceMode.Impulse);

        // Add spin
        rb.AddTorque(Random.onUnitSphere * torqueForce, ForceMode.Impulse);

        isRolling = true;
    }

    int GetTopFace()
    {
        float bestDot = -Mathf.Infinity;
        int faceValue = 0;

        TryFace(transform.up, posY);
        TryFace(-transform.up, negY);
        TryFace(transform.right, posX);
        TryFace(-transform.right, negX);
        TryFace(transform.forward, posZ);
        TryFace(-transform.forward, negZ);

        return faceValue;

        void TryFace(Vector3 dir, int value)
        {
            float dot = Vector3.Dot(dir, Vector3.up);
            if (dot > bestDot)
            {
                bestDot = dot;
                faceValue = value;
            }
        }
    }
}