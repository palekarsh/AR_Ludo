using UnityEngine;
using System.Collections;

public class PawnController : MonoBehaviour
{
    public WaypointSystem path;
    public int currentWaypointIndex = -1; // -1 = in base
    public float moveSpeed = 2f;
    [Tooltip("Optional: assign the renderers to highlight when selectable")]
    public Renderer[] highlightRenderers;

    [HideInInspector] public bool isMoving = false;
    public bool IsInPlay => currentWaypointIndex >= 0;

    private Color? originalEmission;

    private void OnMouseDown()
    {
        // Requires a Collider on this GameObject (SphereCollider recommended)
        GameManager.Instance.OnPawnSelected(this);
    }

    public void Move(int steps)
    {
        if (!isMoving) StartCoroutine(MoveSteps(steps));
    }

    private IEnumerator MoveSteps(int steps)
    {
        isMoving = true;
        float fixedY = transform.position.y;

        for (int i = 0; i < steps; i++)
        {
            int nextIndex = currentWaypointIndex + 1;

            if (nextIndex >= path.TotalWaypoints)
            {
                Debug.Log("Pawn has reached the end of the path.");
                break;
            }

            Transform nextWaypoint = path.GetWaypoint(nextIndex);
            Vector3 targetPosition = new Vector3(nextWaypoint.position.x, fixedY, nextWaypoint.position.z);

            // Face direction
            Vector3 direction = (targetPosition - transform.position);
            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude > 0.0001f)
            {
                Quaternion look = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 0.35f);
            }

            while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                yield return null;
            }

            transform.position = targetPosition;
            currentWaypointIndex = nextIndex;
            yield return new WaitForSeconds(0.05f);
        }

        isMoving = false;

        // If you implemented "disappear at end"
        if (currentWaypointIndex >= path.TotalWaypoints - 1)
        {
            GameManager.Instance.OnPawnReachedEnd(this);
            gameObject.SetActive(false);
            yield break;
        }

        GameManager.Instance.OnPawnMoveComplete();
    }

    public void EnterBoard()
    {
        if (currentWaypointIndex == -1)
        {
            currentWaypointIndex = 0;
            Vector3 entry = path.GetWaypoint(0).position;
            transform.position = new Vector3(entry.x, transform.position.y, entry.z);
            GameManager.Instance.OnPawnMoveComplete();
        }
    }

    // --- Optional highlight (works if material supports emission) ---
    public void SetHighlight(bool on)
    {
        if (highlightRenderers == null || highlightRenderers.Length == 0) return;

        foreach (var r in highlightRenderers)
        {
            if (r == null) continue;

            var mat = r.material;
            if (!originalEmission.HasValue)
                originalEmission = mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor("_EmissionColor") : Color.black;

            if (on)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.yellow * 1.5f);
            }
            else
            {
                if (originalEmission.HasValue)
                    mat.SetColor("_EmissionColor", originalEmission.Value);
            }
        }
    }
}
