using System.Collections;
using UnityEngine;

public class PawnPiece : MonoBehaviour
{
    [Header("Route")]
    public GreenRoute path;                 // Assign GreenRoute here

    [Header("Movement")]
    public float moveSpeed = 4f;      // units per second between tiles
    public float hopHeight = 0.25f;   // little bounce while moving
    public bool enterConsumesRoll = true; // Ludo-style: a 6 only brings you out

    // -1 means the pawn is off the board (in base). 0..N-1 are indices in Path.nodes.
    public int currentIndex = -1;

    public bool IsMoving { get; private set; }

    /// <summary>Call this when the dice is rolled.</summary>
    public void MoveByRoll(int roll)
    {
        if (!gameObject.activeInHierarchy) return;
        if (IsMoving || roll <= 0 || path == null || path.Count == 0) return;
        StartCoroutine(MoveRoutine(roll));
    }

    private IEnumerator MoveRoutine(int roll)
    {
        IsMoving = true;

        // If in base, only a 6 can enter the board.
        if (currentIndex < 0)
        {
            if (roll != 6) { IsMoving = false; yield break; }

            // Enter onto the first square
            currentIndex = 0;
            yield return MoveTo(path.GetPos(currentIndex));

            // Optionally consume the entire roll when entering (classic Ludo).
            if (enterConsumesRoll) roll = 0;
        }

        // Walk the remaining steps, one tile at a time
        int target = Mathf.Min(currentIndex + roll, path.Count - 1);

        while (currentIndex < target)
        {
            currentIndex++;
            yield return MoveTo(path.GetPos(currentIndex));
            yield return new WaitForSeconds(0.02f); // tiny pause per step (optional)
        }

        IsMoving = false;
    }

    private IEnumerator MoveTo(Vector3 dest)
    {
        Vector3 start = transform.position;
        float distance = Vector3.Distance(start, dest);
        float duration = Mathf.Max(0.01f, distance / moveSpeed);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float y = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * hopHeight;
            transform.position = Vector3.Lerp(start, dest, t) + Vector3.up * y;
            yield return null;
        }
        transform.position = dest;
    }
}
