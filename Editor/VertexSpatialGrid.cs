using System.Collections.Generic;
using UnityEngine;

namespace VertexPaintTool
{
    internal sealed class VertexSpatialGrid
    {
        const int kMaxCellsPerAxis = 48;
        const int kMaxCellsToVisit = 8192;

        readonly Dictionary<Vector3Int, List<int>> m_Cells = new Dictionary<Vector3Int, List<int>>();

        Vector3[] m_Points;
        float m_CellSize = 1f;
        bool m_Built;

        public bool IsBuilt => m_Built;

        public void Clear()
        {
            m_Cells.Clear();
            m_Points = null;
            m_Built = false;
        }

        public void Build(Vector3[] points, Bounds bounds)
        {
            Clear();

            m_Points = points;
            if (points == null || points.Length == 0)
                return;

            float extent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            int cellsPerAxis = Mathf.Clamp(Mathf.CeilToInt(Mathf.Pow(points.Length, 1f / 3f)), 1, kMaxCellsPerAxis);
            m_CellSize = Mathf.Max(extent / cellsPerAxis, 1e-4f);

            for (int i = 0; i < points.Length; i++)
            {
                Vector3Int key = CellOf(points[i]);
                if (!m_Cells.TryGetValue(key, out var list))
                {
                    list = new List<int>(8);
                    m_Cells.Add(key, list);
                }

                list.Add(i);
            }

            m_Built = true;
        }

        public void Query(Vector3 center, float radius, List<int> results)
        {
            results.Clear();
            if (!m_Built || m_Points == null)
                return;

            radius = Mathf.Max(radius, 0f);

            Vector3Int minCell = CellOf(center - Vector3.one * radius);
            Vector3Int maxCell = CellOf(center + Vector3.one * radius);

            long spanX = maxCell.x - minCell.x + 1L;
            long spanY = maxCell.y - minCell.y + 1L;
            long spanZ = maxCell.z - minCell.z + 1L;

            if (spanX * spanY * spanZ > kMaxCellsToVisit)
            {
                for (int i = 0; i < m_Points.Length; i++)
                    results.Add(i);
                return;
            }

            for (int x = minCell.x; x <= maxCell.x; x++)
            for (int y = minCell.y; y <= maxCell.y; y++)
            for (int z = minCell.z; z <= maxCell.z; z++)
            {
                if (m_Cells.TryGetValue(new Vector3Int(x, y, z), out var list))
                    results.AddRange(list);
            }
        }

        Vector3Int CellOf(Vector3 point)
        {
            return new Vector3Int(
                Mathf.FloorToInt(point.x / m_CellSize),
                Mathf.FloorToInt(point.y / m_CellSize),
                Mathf.FloorToInt(point.z / m_CellSize));
        }
    }
}
