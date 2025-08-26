using UnityEngine;
using System.Linq;

public class GameSetupFromExistingPawns : MonoBehaviour
{
    [Header("Hook existing systems")]
    public GameManager gameManager;   // drag from scene
    public DiceRoller diceRoller;     // drag from scene

    [Header("Defaults (used if starting by count)")]
    public string[] defaultTeamOrder = new[] { "Green", "Red", "Yellow", "Blue" };

    [Header("Auto start when scene loads using MatchConfig")]
    public bool autoStartFromConfig = true;

    private void Start()
    {
        if (!autoStartFromConfig) return;

        var cfg = MatchConfig.Instance;
        if (cfg == null)
        {
            Debug.LogWarning("MatchConfig not found. Falling back to StartGame(2).");
            StartGame(2);
            return;
        }

        if (cfg.selectedTeams != null && cfg.selectedTeams.Length > 0)
        {
            StartGame(cfg.selectedTeams);
        }
        else
        {
            StartGame(cfg.playersCount);
        }
    }

    // ------- keep your existing methods below -------

    public void StartGame(string[] selectedTeams)
    {
        // (Use the fixed version I gave earlier that finds pawns by team and sets gameManager.players)
        // paste that whole StartGame(string[]) here
    }

    public void StartGame(int numberOfPlayers)
    {
        numberOfPlayers = Mathf.Clamp(numberOfPlayers, 2, defaultTeamOrder.Length);
        StartGame(defaultTeamOrder.Take(numberOfPlayers).ToArray());
    }
}
