using UnityEngine;
using System.Collections;

public class DiceRoller : MonoBehaviour
{
    [Header("Face Mapping")]
    public int posY = 2, negY = 5;
    public int posX = 4, negX = 3;
    public int posZ = 1, negZ = 6;

    [Header("Physics Roll Settings")]
    public float force = 15f;
    public float torque = 20f;
    public float speed = 1f;
    public float stopThreshold = 0.1f;
    public float checkDelay = 1f;

    public int CurrentValue { get; private set; }
    public bool IsRolling { get; private set; }

    private Rigidbody rb;
    private bool checkingFace = false;

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Store original spawn point and rotation
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

    }

    public void RollDice()
    {
        if (IsRolling) return;

        ResetDice();

        IsRolling = true;

        // Slightly randomized rotation before applying torque
        transform.rotation = Random.rotation;

        // Clear previous velocity
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Apply upward and sideways force
        Vector3 throwDirection = new Vector3(
            Random.Range(-0.5f, 0.5f),
            1f,
            Random.Range(-0.5f, 0.5f)
        ).normalized;

        float scaledForce = force * speed;
        float scaledTorque = torque * speed;

        rb.AddForce(throwDirection * scaledForce, ForceMode.Impulse);

        // Apply strong random torque for spinning/revolving
        Vector3 randomTorque = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)
        ).normalized * torque;

        rb.AddTorque(randomTorque * scaledTorque, ForceMode.Impulse);

        StartCoroutine(WaitForDiceToSettle());
    }

    private IEnumerator WaitForDiceToSettle()
    {
        // Give physics time to react (IMPORTANT!)
        yield return new WaitForSeconds(0.5f); // wait for dice to launch

        // Now wait for dice to stop moving
        while (rb.velocity.magnitude > stopThreshold || rb.angularVelocity.magnitude > stopThreshold)
        {
            yield return null;
        }

        // Optional: small delay before evaluating result
        yield return new WaitForSeconds(checkDelay);

        DetectFace();
        IsRolling = false;

        GameManager.Instance.OnDiceRolled(CurrentValue);

        yield return new WaitForSeconds(1f); // Let the player see the result

        ResetToSpawn();
    }

    private void DetectFace()
    {
        Vector3[] directions = {
            transform.up,     // +Y
            -transform.up,    // -Y
            transform.right,  // +X
            -transform.right, // -X
            transform.forward,// +Z
            -transform.forward// -Z
        };

        int[] faceValues = {
            posY,
            negY,
            posX,
            negX,
            posZ,
            negZ
        };

        float maxDot = -1f;
        int face = -1;

        for (int i = 0; i < directions.Length; i++)
        {
            float dot = Vector3.Dot(directions[i], Vector3.up);
            if (dot > maxDot)
            {
                maxDot = dot;
                face = faceValues[i];
            }
        }

        CurrentValue = face;
        Debug.Log("Dice rolled: " + CurrentValue);
    }

    public void ResetDice()
    {
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        checkingFace = false;
        CurrentValue = 0;
    }

    private void ResetToSpawn()
    {
        StartCoroutine(AnimateResetToSpawn());
    }

    private IEnumerator AnimateResetToSpawn()
    {
        // Disable physics
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        float duration = 1f;
        float elapsed = 0f;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        while (elapsed < duration)
        {
            transform.position = Vector3.Lerp(startPos, spawnPosition, elapsed / duration);
            transform.rotation = Quaternion.Slerp(startRot, spawnRotation, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = spawnPosition;
        transform.rotation = spawnRotation;

        // Re-enable physics
        rb.isKinematic = false;
    }
}
