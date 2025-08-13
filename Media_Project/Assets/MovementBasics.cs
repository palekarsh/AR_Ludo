using System.Collections;
using UnityEngine;

public class SimplePawnMover : MonoBehaviour
{
    [Header("Pawns & Board")]
    public Transform[] pawns = new Transform[4];   // assign in Inspector
    public Transform startPoint;                   // origin of the track (optional)
    public float cellSize = 0.05f;                 // distance per “place” along +Z
    public float moveSpeed = 6f;                   // cells per second (tweak feel)

    // Internal state
    private int activePawnIndex = -1;              // which pawn is “in play”
    private int[] pawnCell = new int[4];           // -1 means at home, else cell index
    private bool isMoving;

    void Awake()
    {
        for (int i = 0; i < pawnCell.Length; i++)
            pawnCell[i] = -1; // all pawns start “at home”
    }

    // Call this from your dice script: controller.OnDiceRolled(value);
    public void OnDiceRolled(int value)
    {
        if (isMoving || value <= 0) return;

        // CASE 1: Roll is 6 and we can bring out a pawn from home → move exactly 2 cells
        if (value == 6)
        {
            int homePawn = FindHomePawn();
            if (homePawn != -1)
            {
                activePawnIndex = homePawn; // pick that pawn as the active one
                StartCoroutine(MovePawnCells(homePawn, steps: 2));
                return;
            }
            // else: no pawn at home; fall through to normal move by 6 for the active pawn
        }

        // CASE 2: Normal move (must have an active pawn already)
        if (activePawnIndex == -1)
        {
            // If no active pawn yet but no pawn at home either, pick the first that’s out.
            int anyOut = FindAnyOutPawn();
            if (anyOut == -1)
            {
                Debug.Log("No pawn available to move.");
                return;
            }
            activePawnIndex = anyOut;
        }

        StartCoroutine(MovePawnCells(activePawnIndex, value));
    }

    int FindHomePawn()
    {
        for (int i = 0; i < pawnCell.Length; i++)
            if (pawnCell[i] == -1) return i;
        return -1;
    }

    int FindAnyOutPawn()
    {
        for (int i = 0; i < pawnCell.Length; i++)
            if (pawnCell[i] >= 0) return i;
        return -1;
    }

    IEnumerator MovePawnCells(int pawnIndex, int steps)
    {
        isMoving = true;

        // If pawn is at home and we’re moving it for the first time,
        // drop it at the start cell (cell 0) before stepping forward.
        if (pawnCell[pawnIndex] == -1)
        {
            pawnCell[pawnIndex] = 0;
            SetPawnWorldPosition(pawnIndex, pawnCell[pawnIndex]);
            yield return null;
        }

        // Move step-by-step
        for (int s = 0; s < steps; s++)
        {
            int targetCell = pawnCell[pawnIndex] + 1;
            yield return MoveToCell(pawnIndex, targetCell);
            pawnCell[pawnIndex] = targetCell;
        }

        isMoving = false;
    }

    IEnumerator MoveToCell(int pawnIndex, int targetCell)
    {
        Vector3 start = pawns[pawnIndex].position;
        Vector3 end = CellToWorld(targetCell);
        float dist = Vector3.Distance(start, end);
        float t = 0f;
        float duration = Mathf.Max(0.05f, dist / (cellSize * moveSpeed)); // time scales with cells/sec

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            pawns[pawnIndex].position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        pawns[pawnIndex].position = end;
    }

    void SetPawnWorldPosition(int pawnIndex, int cellIndex)
    {
        pawns[pawnIndex].position = CellToWorld(cellIndex);
    }

    Vector3 CellToWorld(int cellIndex)
    {
        Vector3 origin = startPoint ? startPoint.position : Vector3.zero;
        return origin + Vector3.forward * (cellIndex * cellSize);
    }

    // --- Optional: quick test with keyboard ---
    void Update()
    {
        // Press keys 1..6 to simulate dice results quickly
        if (Input.GetKeyDown(KeyCode.Alpha1)) OnDiceRolled(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) OnDiceRolled(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) OnDiceRolled(3);
        if (Input.GetKeyDown(KeyCode.Alpha4)) OnDiceRolled(4);
        if (Input.GetKeyDown(KeyCode.Alpha5)) OnDiceRolled(5);
        if (Input.GetKeyDown(KeyCode.Alpha6)) OnDiceRolled(6);
    }
}
