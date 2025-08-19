using UnityEngine;
using System.Collections;
using System.Linq;

[System.Serializable]
public class Player
{
    public string name = "Player";
    public PawnController[] pawns; // assign in Inspector
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Players (turn order)")]
    public Player[] players;

    [Header("Dice")]
    public DiceRoller diceRoller;

    private int currentPlayerIndex = 0;
    private bool waitingForMove = false;

    // Selection state
    private bool awaitingSelection = false;
    private enum SelectionMode { None, EnterFromBase, MoveSelectedPawn }
    private SelectionMode selectionMode = SelectionMode.None;
    private int pendingSteps = 0;            // steps to move when selecting in MoveSelectedPawn
    private PawnController pendingPawn = null; // pawn that just entered on a 6, to be moved on the next roll

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        // Press Space to roll (only when not rolling / not moving / not selecting)
        if (Input.GetKeyDown(KeyCode.Space) && !diceRoller.IsRolling && !waitingForMove && !awaitingSelection)
        {
            diceRoller.RollDice();
        }
    }

    // ========== Dice callback ==========
    public void OnDiceRolled(int value)
    {
        var player = players[currentPlayerIndex];
        Debug.Log($"{player.name} rolled {value}");

        // If we have a pending pawn (entered on previous 6), move it now by this value.
        if (pendingPawn != null)
        {
            var pawnToMove = pendingPawn;
            pendingPawn = null;

            // Move by rolled value; if it was 6, keep the turn again.
            StartCoroutine(MoveThen(pawnToMove, value, extraTurn: (value == 6)));
            return;
        }

        if (value == 6)
        {
            // Classic: choose a pawn.
            // If you click a base pawn -> ENTER ONLY, then you roll again (and pendingPawn is set).
            // If you click an in-play pawn -> MOVE 6, keep the turn.
            awaitingSelection = true;
            selectionMode = SelectionMode.EnterFromBase; // we allow both, but wording is fine; the handler checks state.
            pendingSteps = 6;

            // Highlight ALL your pawns (both base and in-play) — you choose one.
            SetSelectableHighlights(on: true,
                p => BelongsToCurrentPlayer(p) && !p.isMoving);

            Debug.Log($"{player.name}: rolled 6 → click a pawn. (Base: enter only; In-play: move 6)");
            return;
        }

        // Not 6: you must move an in-play pawn (if any), then end turn.
        var inPlay = CurrentPawns().Where(p => p.IsInPlay && !p.isMoving).ToArray();
        if (inPlay.Length == 0)
        {
            EndTurn();
            return;
        }
        if (inPlay.Length == 1)
        {
            StartCoroutine(MoveThen(inPlay[0], value, extraTurn: false));
            return;
        }

        // Multiple in-play → let player choose
        awaitingSelection = true;
        selectionMode = SelectionMode.MoveSelectedPawn;
        pendingSteps = value;

        SetSelectableHighlights(on: true,
            p => BelongsToCurrentPlayer(p) && p.IsInPlay && !p.isMoving);

        Debug.Log($"{player.name}: click a pawn to move {value} steps.");
    }

    // ========== Pawn click from PawnController.OnMouseDown ==========
    public void OnPawnSelected(PawnController pawn)
    {
        if (!awaitingSelection || pawn == null) return;
        if (!BelongsToCurrentPlayer(pawn)) { Debug.Log("Not your pawn."); return; }
        if (pawn.isMoving) { Debug.Log("Pawn is moving."); return; }

        // Turn off highlights as we proceed
        SetSelectableHighlights(false, _ => true);
        awaitingSelection = false;

        if (selectionMode == SelectionMode.EnterFromBase)
        {
            // Rolled 6 and waiting to use a pawn.
            if (pawn.IsInBase)
            {
                // ENTER ONLY; no movement this roll. Then you roll again and we'll move this same pawn.
                pawn.EnterBoard();
                pendingPawn = pawn; // move this on the next roll
                selectionMode = SelectionMode.None;
                pendingSteps = 0;
                Debug.Log($"{CurrentPlayer().name} brought out {pawn.name}. Roll again to move it.");
                return;
            }
            else if (pawn.IsInPlay)
            {
                // Already out: move 6 now and keep the turn.
                selectionMode = SelectionMode.None;
                StartCoroutine(MoveThen(pawn, 6, extraTurn: true));
                return;
            }

            // If neither, do nothing (shouldn't happen).
            selectionMode = SelectionMode.None;
            return;
        }

        if (selectionMode == SelectionMode.MoveSelectedPawn)
        {
            // Move chosen in-play pawn by pendingSteps; end turn unless it was a 6 branch.
            if (!pawn.IsInPlay)
            {
                Debug.Log("Select a pawn already on the board.");
                selectionMode = SelectionMode.None;
                return;
            }

            bool extraTurn = (pendingSteps == 6);
            var steps = pendingSteps;

            selectionMode = SelectionMode.None;
            pendingSteps = 0;

            StartCoroutine(MoveThen(pawn, steps, extraTurn));
            return;
        }
    }

    // ========== Movement wrapper ==========
    private IEnumerator MoveThen(PawnController pawn, int steps, bool extraTurn)
    {
        // Pawn might have finished and disabled
        if (pawn == null || !pawn.gameObject.activeInHierarchy)
        {
            if (!extraTurn) EndTurn();
            else Debug.Log($"{CurrentPlayer().name} keeps the turn (6).");
            yield break;
        }

        waitingForMove = true;
        pawn.Move(steps);
        while (pawn != null && pawn.isMoving) yield return null;
        waitingForMove = false;

        if (extraTurn)
        {
            Debug.Log($"{CurrentPlayer().name} keeps the turn (rolled 6).");
        }
        else
        {
            EndTurn();
        }
    }

    // ========== Helpers ==========
    private Player CurrentPlayer() => players[currentPlayerIndex];
    private PawnController[] CurrentPawns() => CurrentPlayer().pawns;

    private bool BelongsToCurrentPlayer(PawnController pawn)
        => CurrentPawns() != null && CurrentPawns().Contains(pawn);

    private void EndTurn()
    {
        // clear state
        awaitingSelection = false;
        selectionMode = SelectionMode.None;
        pendingSteps = 0;
        pendingPawn = null;

        currentPlayerIndex = (currentPlayerIndex + 1) % players.Length;
        Debug.Log($"Next turn: {players[currentPlayerIndex].name}");
    }

    // Highlight only the pawns that match 'predicate'
    private void SetSelectableHighlights(bool on, System.Func<PawnController, bool> predicate)
    {
        foreach (var p in players.SelectMany(pl => pl.pawns).Where(pp => pp != null))
        {
            bool shouldHighlight = on && predicate(p);
            // If your PawnController doesn't have SetHighlight, comment the next line.
            p.SetHighlight(shouldHighlight);
        }
    }
}
