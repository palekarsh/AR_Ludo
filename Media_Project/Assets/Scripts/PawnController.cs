using UnityEngine;
using System.Collections;

[System.Serializable]
public class PlayerPath
{
    [Header("Shared ring path")]
    public WaypointSystem mainRing;    // shared outer loop
    public int startIndex;             // where this pawn enters the ring
    public int homeEntryIndex;         // ring index where pawn leaves to home

    [Header("Team")]
    public string team; 

    [Header("Home stretch path")]
    public Transform[] homeTiles;      // ordered transforms for this pawn’s color lane
}

public class PawnController : MonoBehaviour
{
    [Header("Path for this pawn/color")]
    public PlayerPath path;

    [Header("Movement")]
    public float moveSpeed = 2f;

    [HideInInspector] public bool isMoving = false;
    public bool IsInPlay => onRing || inHome;

    // Internal state
    private bool onRing = false;
    private bool inHome = false;
    private int ringIndex = -1;
    private int homeIndex = -1;

    /// <summary>
    /// Puts the pawn on the board at startIndex (used when dice == 6).
    /// </summary>
    public void EnterBoard()
    {
        if (IsInPlay) return;
        if (path == null || path.mainRing == null)
        {
            Debug.LogError($"{name}: Path/MainRing not assigned.");
            return;
        }

        onRing = true;
        inHome = false;
        ringIndex = path.startIndex;

        var wp = path.mainRing.GetWaypoint(ringIndex);
        if (wp == null)
        {
            Debug.LogError($"{name}: StartIndex {path.startIndex} invalid.");
            return;
        }

        SnapToXZ(wp.position);
    }
    public void Move(int steps)
    {
        if (!IsInPlay || isMoving || steps <= 0) return;
        StartCoroutine(MoveSteps(steps));
    }

    private IEnumerator MoveSteps(int steps)
    {
        isMoving = true;
        float fixedY = transform.position.y;

        for (int s = 0; s < steps; s++)
        {
            if (onRing)
            {
                // If we're exactly at home-entry, the next step goes into home lane
                if (ringIndex == path.homeEntryIndex)
                {
                    onRing = false;
                    inHome = true;
                    homeIndex = -1;
                }
                else
                {
                    // advance on ring (wrap)
                    ringIndex = (ringIndex + 1) % path.mainRing.TotalWaypoints;
                    var nextWp = path.mainRing.GetWaypoint(ringIndex);
                    if (nextWp == null) { Debug.LogError($"{name}: Ring wp {ringIndex} null."); break; }

                    yield return MoveToXZ(nextWp.position, fixedY);
                    continue; // step consumed
                }
            }

            if (inHome)
            {
                int nextHome = homeIndex + 1;
                if (path.homeTiles == null || nextHome >= path.homeTiles.Length)
                {
                    // exact roll rule: cannot move further this turn
                    break;
                }

                var next = path.homeTiles[nextHome];
                if (next == null) { Debug.LogError($"{name}: Home tile {nextHome} null."); break; }

                yield return MoveToXZ(next.position, fixedY);
                homeIndex = nextHome;

                // reached final home tile → vanish
                if (homeIndex == path.homeTiles.Length - 1)
                {
                    gameObject.SetActive(false);
                    isMoving = false;
                    yield break;
                }
            }
        }

        isMoving = false;
    }
    // Add inside PawnController class:

   public bool IsInBase => !IsInPlay; // or: !onRing && !inHome

    private void OnMouseDown()
    {
    if (GameManager.Instance != null)
        GameManager.Instance.OnPawnSelected(this);
    }

[Header("Highlight (optional)")]
public Renderer[] highlightRenderers;   // assign MeshRenderer(s) here
[SerializeField] private Color highlightColor = Color.yellow;
[SerializeField] private float highlightIntensity = 1.5f;

private Color? _originalEmission;

public void SetHighlight(bool on)
{
    if (highlightRenderers == null || highlightRenderers.Length == 0) return;

    foreach (var r in highlightRenderers)
    {
        if (r == null) continue;
        var mat = r.material;

        if (!_originalEmission.HasValue)
        {
            if (mat.IsKeywordEnabled("_EMISSION"))
                _originalEmission = mat.GetColor("_EmissionColor");
            else
                _originalEmission = Color.black;
        }

        if (on)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", highlightColor * highlightIntensity);
        }
        else
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", _originalEmission.Value);
        }
    }
}


    // -------- Helpers --------
    private IEnumerator MoveToXZ(Vector3 target, float y)
    {
        Vector3 targetPos = new Vector3(target.x, y, target.z);

        // rotate to face direction (flat)
        Vector3 flat = new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z);
        if (flat.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 0.35f);
        }

        while (Vector3.Distance(transform.position, targetPos) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
        yield return new WaitForSeconds(0.05f);
    }

    private void SnapToXZ(Vector3 worldPos)
    {
        transform.position = new Vector3(worldPos.x, transform.position.y, worldPos.z);
    }
}
