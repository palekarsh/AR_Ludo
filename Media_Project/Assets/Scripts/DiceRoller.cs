using UnityEngine;
using System.Collections;

public class DiceRoller : MonoBehaviour
{
    [Header("Face Mapping (which local axis corresponds to which value)")]
    public int posY = 2, negY = 5;
    public int posX = 4, negX = 3;
    public int posZ = 1, negZ = 6;

    [Header("Physics Roll Settings")]
    public float force = 15f;
    public float torque = 20f;
    public float speed = 1f;
    public float stopThreshold = 0.1f;
    public float checkDelay = 1f;

    [Header("Testing")]
    public bool alwaysRollSix = true;               // <— toggle to force 6
    public bool alignVisualToResult = true;         // <— rotate dice to show the result face on top when forcing

    public int CurrentValue { get; private set; }
    public bool IsRolling { get; private set; }

    private Rigidbody rb;
    private bool checkingFace = false;

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public void RollDice()
    {
        if (IsRolling) return;

        ResetDice();
        IsRolling = true;

        // randomize start rotation for nicer look
        transform.rotation = Random.rotation;

        // clear velocities
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // throw direction
        Vector3 throwDirection = new Vector3(
            Random.Range(-0.5f, 0.5f),
            1f,
            Random.Range(-0.5f, 0.5f)
        ).normalized;

        float scaledForce = force * speed;
        float scaledTorque = torque * speed;

        rb.AddForce(throwDirection * scaledForce, ForceMode.Impulse);

        // strong random torque
        Vector3 randomTorque = Random.insideUnitSphere.normalized * scaledTorque;
        rb.AddTorque(randomTorque, ForceMode.Impulse);

        StartCoroutine(WaitForDiceToSettle());
    }

    private IEnumerator WaitForDiceToSettle()
    {
        // let physics kick in
        yield return new WaitForSeconds(0.5f);

        // wait until dice settles
        while (rb.velocity.magnitude > stopThreshold || rb.angularVelocity.magnitude > stopThreshold)
        {
            yield return null;
        }

        // small settle delay
        yield return new WaitForSeconds(checkDelay);

        if (alwaysRollSix)
        {
            CurrentValue = 6;

            if (alignVisualToResult)
            {
                // rotate so that the face for value=6 is up (world +Y)
                AlignFaceOnTop(6);
            }

            Debug.Log("Dice rolled (forced): " + CurrentValue);
        }
        else
        {
            DetectFace(); // normal detection
            Debug.Log("Dice rolled: " + CurrentValue);
        }

        IsRolling = false;
        GameManager.Instance.OnDiceRolled(CurrentValue);

        // show result a moment
        yield return new WaitForSeconds(1f);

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

        int[] faceValues = { posY, negY, posX, negX, posZ, negZ };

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
    }

    // Rotate the dice so the given face value is pointing upward (+Y in world space)
    private void AlignFaceOnTop(int value)
    {
        // find which local axis corresponds to this face value
        Vector3 localDir = Vector3.up; // default

        if (value == posY) localDir = Vector3.up;
        else if (value == negY) localDir = Vector3.down;
        else if (value == posX) localDir = Vector3.right;
        else if (value == negX) localDir = Vector3.left;
        else if (value == posZ) localDir = Vector3.forward;
        else if (value == negZ) localDir = Vector3.back;

        // current world dir of that local axis:
        Vector3 worldDir = transform.TransformDirection(localDir);

        // rotate from current face direction to world up
        Quaternion rot = Quaternion.FromToRotation(worldDir, Vector3.up);
        transform.rotation = rot * transform.rotation;
    }

    public void ResetDice()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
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
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        float duration = 1f;
        float elapsed = 0f;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            transform.position = Vector3.Lerp(startPos, spawnPosition, t);
            transform.rotation = Quaternion.Slerp(startRot, spawnRotation, t);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = spawnPosition;
        transform.rotation = spawnRotation;

        rb.isKinematic = false;
    }
}
