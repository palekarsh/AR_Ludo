#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(WaypointSystem))]
public class WaypointSystemGizmos : Editor
{
    void OnSceneGUI()
    {
        var wps = (WaypointSystem)target;
        if (wps.waypoints == null) return;

        Handles.color = Color.cyan;
        for (int i = 0; i < wps.waypoints.Length; i++)
        {
            var t = wps.waypoints[i];
            if (t == null) continue;
            Handles.Label(t.position + Vector3.up * 0.2f, $"#{i}");
        }
    }
}
#endif
