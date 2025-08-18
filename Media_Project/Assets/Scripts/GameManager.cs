using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class Player
{
    public string name = "Player";
    public Color color = Color.white;
    public PawnController[] pawns; // Assign in Inspector
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Players")]
    public Player[] players;

    [Header("Dice")]
    public DiceRoller diceRoller;   // your existing dice script (with face detection etc.)

    [Header("Turn State (read-only)")]
    [SerializeField] private int currentPlayerIndex = 0;
    [SerializeField] private int diceValue = 0;
    public bool IsAwaitingPawnSelection { get; private set; } = false;

    private readonly List<PawnController> eligiblePawns = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        // Example input for testing
        if (Input.GetKeyDown(KeyCode.Space) && !diceRoller.IsRolling && !IsAwaitingPawnSelection)
        {
            diceRoller.RollDice();
        }
    }

    // Called by DiceRoller when it has a final number
    public void OnDiceRolled(int value)
    {
        diceValue = value;
        var currentPawns = GetCurrentPlayerPawns();

        eligiblePawns.Clear();

        // Determine which pawns can move based on the dice value
        foreach (var pawn in currentPawns)
        {
            if (pawn == null || pawn.isMoving) continue;

            if (!pawn.IsInPlay)
            {
                // In base: can only enter on a 6
                if (diceValue == 6) eligiblePawns.Add(pawn);
            }
            else
            {
                // Already on board: allow moving (your PawnController already clamps to end)
                eligiblePawns.Add(pawn);
            }
        }

        if (eligiblePawns.Count == 0)
        {
            Debug.Log($"[{players[currentPlayerIndex].name}] has no movable pawns. Turn ends.");
            EndTurn();
            return;
        }

        if (eligiblePawns.Count == 1)
        {
            MovePawn(eligiblePawns[0]); // Auto if only one choice
        }
        else
        {
            // Let player choose which pawn to move
            IsAwaitingPawnSelection = true;
            Debug.Log($"[{players[currentPlayerIndex].name}] select a pawn to move.");
            SetHighlightForEligible(true);
        }
    }

    // Called by PawnController.OnMouseDown when player clicks a pawn
    public void OnPawnSelected(PawnController pawn)
    {
        if (!IsAwaitingPawnSelection) return;
        if (!BelongsToCurrentPlayer(pawn)) return;
        if (!eligiblePawns.Contains(pawn)) return;

        IsAwaitingPawnSelection = false;
        SetHighlightForEligible(false);
        MovePawn(pawn);
    }

    private void MovePawn(PawnController pawn)
    {
        if (!pawn.IsInPlay && diceValue == 6)
        {
            pawn.EnterBoard(); // places onto waypoint 0 (keeps Y locked in your PawnController)
        }
        else
        {
            pawn.Move(diceValue); // animated step movement
        }
    }

    // Called by PawnController when its movement coroutine completes (or after EnterBoard)
    public void OnPawnMoveComplete()
    {
        // Ludo rule: roll of 6 grants another turn
        if (diceValue != 6)
        {
            EndTurn();
        }
        else
        {
            Debug.Log($"[{players[currentPlayerIndex].name}] rolled 6 — gets another roll.");
        }
    }

    // Optional hook if you use the "disappear at end" feature
    public void OnPawnReachedEnd(PawnController pawn)
    {
        Debug.Log($"[{players[currentPlayerIndex].name}] pawn finished: {pawn.name}");
        // TODO: track finished pawns per player, check win condition, etc.
    }

    private void EndTurn()
    {
        SetHighlightForEligible(false);
        eligiblePawns.Clear();
        IsAwaitingPawnSelection = false;

        currentPlayerIndex = (currentPlayerIndex + 1) % players.Length;
        Debug.Log($"Next turn: {players[currentPlayerIndex].name}");
    }

    private PawnController[] GetCurrentPlayerPawns()
    {
        if (players == null || players.Length == 0) return System.Array.Empty<PawnController>();
        var p = players[currentPlayerIndex];
        return p?.pawns ?? System.Array.Empty<PawnController>();
    }

    private bool BelongsToCurrentPlayer(PawnController pawn)
    {
        return GetCurrentPlayerPawns().Contains(pawn);
    }

    // Simple visual feedback: call PawnController.SetHighlight if present
    private void SetHighlightForEligible(bool on)
    {
        foreach (var p in eligiblePawns)
            if (p != null) p.SetHighlight(on);
    }
}
