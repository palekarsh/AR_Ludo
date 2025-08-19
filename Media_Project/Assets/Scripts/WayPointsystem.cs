using UnityEngine;

public class WaypointSystem : MonoBehaviour
{
    [Tooltip("Ordered tiles the pawns follow (clockwise).")]
    public Transform[] waypoints;

    public Transform GetWaypoint(int index)
    {
        if (waypoints == null || index < 0 || index >= waypoints.Length) return null;
        return waypoints[index];
    }

    public int TotalWaypoints => waypoints?.Length ?? 0;

    // ---------------- Editor helpers (no runtime cost) ----------------
#if UNITY_EDITOR
    [Header("Editor Helpers")]
    [Tooltip("Tick to auto-fill waypoints from this object's direct children (Hierarchy order).")]
    [SerializeField] private bool autoFillNow;
    [Tooltip("Tick to log all waypoint indices and names to the Console.")]
    [SerializeField] private bool logNow;

    private void OnValidate()
    {
        // Auto-fill from children when toggled
        if (autoFillNow)
        {
            autoFillNow = false;
            AutoFillFromChildren();
        }

        // Log indices when toggled
        if (logNow)
        {
            logNow = false;
            LogIndices();
        }
    }

    [ContextMenu("Waypoints/Auto-Fill From Children (Hierarchy Order)")]
    private void AutoFillFromChildren()
    {
        int count = transform.childCount;
        waypoints = new Transform[count];
        for (int i = 0; i < count; i++)
            waypoints[i] = transform.GetChild(i);

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[WaypointSystem] Filled {count} waypoints from children of '{name}'.");
    }

    [ContextMenu("Waypoints/Log Indices To Console")]
    private void LogIndices()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogWarning("[WaypointSystem] No waypoints set.");
            return;
        }

        for (int i = 0; i < waypoints.Length; i++)
        {
            var t = waypoints[i];
            Debug.Log($"#{i}: {(t ? t.name : "null")}");
        }
    }

    // --- Scene labels & lines ---
    // Shows #index over each waypoint and lines between them.
    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < waypoints.Length; i++)
        {
            var t = waypoints[i];
            if (!t) continue;

            // dot
            Gizmos.DrawWireSphere(t.position, 0.12f);

            // line to next (wrap)
            int next = (i + 1) % waypoints.Length;
            var tn = waypoints[next];
            if (tn) Gizmos.DrawLine(t.position, tn.position);
        }
    }

    // Draw index labels using Handles (needs UnityEditor)
    private void OnDrawGizmosSelected()
    {
        // Draw labels only when selected to reduce clutter
        if (waypoints == null || waypoints.Length == 0) return;

        UnityEditor.Handles.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            var t = waypoints[i];
            if (!t) continue;
            UnityEditor.Handles.Label(t.position + Vector3.up * 0.2f, $"#{i}");
        }
    }
#endif
}
