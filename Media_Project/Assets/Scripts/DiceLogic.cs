using UnityEngine;
using UnityEngine.Events; 

[RequireComponent(typeof(Rigidbody))]
public class PhysicsDiceRoller : MonoBehaviour
{
    [Header("Throw Settings")]
    public float throwForce = 3f;    // upward/sideways push
    public float torqueForce = 10f;  // spin force
    public float spinFactor = 1f;

    [Header("Spawn Settings")]
    public Transform boardCenter;    // optional reference
    public float spawnHeight = 0.5f; // height above board

    [Header("Face Mapping (opposites sum to 7)")]
    public int posY = 2, negY = 5;
    public int posX = 4, negX = 3;
    public int posZ = 1, negZ = 6;

    public class TurnController : MonoBehaviour
{
    public PawnPiece selectedPawn; // set this when the player clicks a pawn

    public void OnDiceRolled(int value)
    {
        if (selectedPawn != null)
            selectedPawn.MoveByRoll(value);
    }
}
    private Rigidbody rb;
    private bool isRolling = false;

    private Vector3 spawnPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.maxAngularVelocity = 50f; // allow fast spins; will be updated per roll by spinFactor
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

        // Spin speed factor (affects both allowed angular speed and applied torque)
        rb.maxAngularVelocity = Mathf.Max(7f, 50f * Mathf.Max(0.2f, spinFactor));
        rb.AddTorque(Random.onUnitSphere * (torqueForce * spinFactor), ForceMode.Impulse);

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