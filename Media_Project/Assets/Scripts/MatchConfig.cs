using UnityEngine;

public class MatchConfig : MonoBehaviour
{
    public static MatchConfig Instance { get; private set; }

    [Header("Selections filled in Menu scene")]
    public int playersCount = 2;           // fallback
    public string[] selectedTeams = null;  // e.g., ["Green","Red"]

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
