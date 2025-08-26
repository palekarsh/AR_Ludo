using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class ColorSlot
{
    public string colorName = "Green";             // display name
    public PlayerPath pathForThisColor;            // assign: MainRing, StartIndex, HomeEntryIndex, HomeTiles
    public Material pawnMaterial;                  // optional: for pawn look
    public Transform[] baseSlots;                  // assign 4 (or N) base positions for this color
}

public class BoardSetup : MonoBehaviour
{
    [Header("Config")]
    [Range(2,4)] public int playersToSpawn = 2;
    public int pawnsPerPlayer = 4;

    [Tooltip("Order doesn’t matter; you will select from these in the menu")]
    public ColorSlot[] availableColors;            // e.g., Green, Red, Yellow, Blue

    [Header("Prefabs & References")]
    public PawnController pawnPrefab;              // your pawn prefab with PawnController
    public GameManager gameManager;                // reference existing GameManager in scene
    public DiceRoller diceRoller;                  // your dice (already in scene)

    // runtime
    private readonly List<int> selectedColorIndices = new List<int>();

    // ===== API for UI =====
    public void SetPlayersCount(int count)
    {
        playersToSpawn = Mathf.Clamp(count, 2, 4);
        Debug.Log($"Players set to {playersToSpawn}");
    }

    public void ToggleColor(int colorIndex, bool on)
    {
        if (on)
        {
            if (!selectedColorIndices.Contains(colorIndex))
                selectedColorIndices.Add(colorIndex);
        }
        else
        {
            selectedColorIndices.Remove(colorIndex);
        }
        Debug.Log($"Selected colors: {string.Join(", ", selectedColorIndices.Select(i=>availableColors[i].colorName))}");
    }

    public void StartGameFromMenu()
    {
        // validation
        if (availableColors == null || availableColors.Length == 0)
        {
            Debug.LogError("No available colors configured on BoardSetup.");
            return;
        }

        if (selectedColorIndices.Count != playersToSpawn)
        {
            Debug.LogError($"Select exactly {playersToSpawn} colors. Currently selected {selectedColorIndices.Count}.");
            return;
        }

        if (pawnPrefab == null || gameManager == null || diceRoller == null)
        {
            Debug.LogError("Assign PawnPrefab, GameManager, and DiceRoller on BoardSetup.");
            return;
        }

        // Build players
        var players = new List<Player>();

        foreach (int idx in selectedColorIndices)
        {
            var slot = availableColors[idx];

            if (slot.pathForThisColor == null || slot.pathForThisColor.mainRing == null)
            {
                Debug.LogError($"Color '{slot.colorName}' missing PlayerPath / MainRing.");
                return;
            }
            if (slot.baseSlots == null || slot.baseSlots.Length < pawnsPerPlayer)
            {
                Debug.LogError($"Color '{slot.colorName}' needs at least {pawnsPerPlayer} base slots.");
                return;
            }

            var pawns = new List<PawnController>();
            for (int i = 0; i < pawnsPerPlayer; i++)
            {
                var spawn = slot.baseSlots[i];
                var pawn = Instantiate(pawnPrefab, spawn.position, spawn.rotation, transform);
                pawn.name = $"{slot.colorName}_Pawn_{i+1}";

                // assign path (same PlayerPath instance is fine; it’s read-only config)
                pawn.path = slot.pathForThisColor;

                // optional: color the pawn
                if (slot.pawnMaterial != null)
                {
                    var rends = pawn.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in rends) r.material = slot.pawnMaterial;
                }

                pawns.Add(pawn);
            }

            players.Add(new Player
            {
                name = slot.colorName,
                pawns = pawns.ToArray()
            });
        }

        // Feed to GameManager
        InitializeGameManager(players.ToArray());
    }

    private void InitializeGameManager(Player[] builtPlayers)
    {
        // assumes your GameManager has these public fields
        gameManager.players = builtPlayers;
        gameManager.GetType().GetField("diceRoller", 
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(gameManager, diceRoller);

        Debug.Log($"Game initialized with players: {string.Join(", ", builtPlayers.Select(p=>p.name))}");
    }
}
