using System.Collections.Generic;
using UnityEngine;

public class GreenRoute : MonoBehaviour
{
    [Tooltip("Squares in the exact order the pawn travels")]
    public List<Transform> nodes = new List<Transform>();

    public int Count => nodes.Count;
    public Vector3 GetPos(int index) => nodes[index].position;

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (nodes == null || nodes.Count < 2) return;
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            if (!nodes[i] || !nodes[i + 1]) continue;
            Gizmos.DrawLine(nodes[i].position, nodes[i + 1].position);
        }
    }
#endif
}
