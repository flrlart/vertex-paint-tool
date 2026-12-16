using System.Collections.Generic;
using UnityEngine;

namespace VertexPaintTool
{
    internal struct MeshRayHit
    {
        public float Distance;
        public Vector3 Point;
        public Vector3 Normal;
        public int TriangleIndex;
        public int VertexA;
        public int VertexB;
        public int VertexC;
    }

    internal sealed class MeshTriangleBvh
    {
        struct Node
        {
            public Bounds Bounds;
            public int Start;
            public int Count;
            public int Left;
            public int Right;

            public bool IsLeaf => Left < 0;
        }

        sealed class AxisComparer : IComparer<int>
        {
            readonly Vector3[] m_Centroids;
            readonly int m_Axis;

            public AxisComparer(Vector3[] centroids, int axis)
            {
                m_Centroids = centroids;
                m_Axis = axis;
            }

            public int Compare(int a, int b) => m_Centroids[a][m_Axis].CompareTo(m_Centroids[b][m_Axis]);
        }

        List<Node> m_Nodes;
        Vector3[] m_Vertices;
        int[] m_Triangles;
        int[] m_Order;
        Vector3[] m_Centroids;
        int[] m_Stack = new int[128];

        public bool IsValid => m_Nodes != null && m_Nodes.Count > 0;

        public void Clear()
        {
            m_Nodes = null;
            m_Vertices = null;
            m_Triangles = null;
            m_Order = null;
            m_Centroids = null;
        }

        public void Build(Mesh mesh, Matrix4x4 localToWorld)
        {
            Clear();

            var meshVertices = mesh.vertices;
            m_Triangles = mesh.triangles;

            int triangleCount = m_Triangles.Length / 3;
            if (triangleCount == 0 || meshVertices.Length == 0)
                return;

            m_Vertices = new Vector3[meshVertices.Length];
            for (int i = 0; i < meshVertices.Length; i++)
                m_Vertices[i] = localToWorld.MultiplyPoint3x4(meshVertices[i]);

            m_Order = new int[triangleCount];
            m_Centroids = new Vector3[triangleCount];
            for (int i = 0; i < triangleCount; i++)
            {
                m_Order[i] = i;
                int i0 = m_Triangles[i * 3];
                int i1 = m_Triangles[i * 3 + 1];
                int i2 = m_Triangles[i * 3 + 2];
                m_Centroids[i] = (m_Vertices[i0] + m_Vertices[i1] + m_Vertices[i2]) / 3f;
            }

            m_Nodes = new List<Node>(Mathf.Max(1, triangleCount / 2 + 4));
            BuildNode(0, triangleCount);

            m_Centroids = null;
        }

        int BuildNode(int start, int count)
        {
            int nodeIndex = m_Nodes.Count;
            m_Nodes.Add(default);

            var bounds = new Bounds();
            for (int i = start; i < start + count; i++)
            {
                int triangle = m_Order[i];
                for (int v = 0; v < 3; v++)
                {
                    Vector3 position = m_Vertices[m_Triangles[triangle * 3 + v]];
                    if (i == start && v == 0)
                        bounds = new Bounds(position, Vector3.zero);
                    else
                        bounds.Encapsulate(position);
                }
            }

            var node = new Node
            {
                Bounds = bounds,
                Start = start,
                Count = count,
                Left = -1,
                Right = -1,
            };

            if (count > 4)
            {
                Vector3 size = bounds.size;
                int axis = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
                System.Array.Sort(m_Order, start, count, new AxisComparer(m_Centroids, axis));

                int mid = count / 2;
                node.Count = 0;
                node.Left = BuildNode(start, mid);
                node.Right = BuildNode(start + mid, count - mid);
            }

            m_Nodes[nodeIndex] = node;
            return nodeIndex;
        }

        public bool Raycast(Ray ray, out MeshRayHit hit)
        {
            hit = default;

            if (!IsValid)
                return false;

            float bestDistance = float.PositiveInfinity;
            var stack = m_Stack;
            int stackSize = 0;
            stack[stackSize++] = 0;

            while (stackSize > 0)
            {
                int nodeIndex = stack[--stackSize];
                var node = m_Nodes[nodeIndex];

                if (!RayIntersectsBounds(ray, node.Bounds, bestDistance))
                    continue;

                if (!node.IsLeaf)
                {
                    if (stackSize + 2 > stack.Length)
                    {
                        System.Array.Resize(ref m_Stack, m_Stack.Length * 2);
                        stack = m_Stack;
                    }

                    stack[stackSize++] = node.Right;
                    stack[stackSize++] = node.Left;
                    continue;
                }

                for (int i = node.Start; i < node.Start + node.Count; i++)
                {
                    int triangle = m_Order[i];
                    int i0 = m_Triangles[triangle * 3];
                    int i1 = m_Triangles[triangle * 3 + 1];
                    int i2 = m_Triangles[triangle * 3 + 2];

                    Vector3 v0 = m_Vertices[i0];
                    Vector3 v1 = m_Vertices[i1];
                    Vector3 v2 = m_Vertices[i2];

                    if (!RayIntersectsTriangle(ray, v0, v1, v2, out float distance))
                        continue;

                    if (distance <= 0f || distance >= bestDistance)
                        continue;

                    bestDistance = distance;
                    hit.Distance = distance;
                    hit.Point = ray.origin + ray.direction * distance;
                    hit.Normal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    hit.TriangleIndex = triangle;
                    hit.VertexA = i0;
                    hit.VertexB = i1;
                    hit.VertexC = i2;
                }
            }

            return bestDistance < float.PositiveInfinity;
        }

        static bool RayIntersectsBounds(Ray ray, Bounds bounds, float maxDistance)
        {
            float tMin = 0f;
            float tMax = maxDistance;

            Vector3 origin = ray.origin;
            Vector3 direction = ray.direction;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            for (int axis = 0; axis < 3; axis++)
            {
                float o = origin[axis];
                float d = direction[axis];

                if (Mathf.Abs(d) < 1e-8f)
                {
                    if (o < min[axis] || o > max[axis])
                        return false;
                    continue;
                }

                float inverse = 1f / d;
                float t1 = (min[axis] - o) * inverse;
                float t2 = (max[axis] - o) * inverse;
                if (t1 > t2)
                {
                    float temp = t1;
                    t1 = t2;
                    t2 = temp;
                }

                tMin = Mathf.Max(tMin, t1);
                tMax = Mathf.Min(tMax, t2);

                if (tMin > tMax)
                    return false;
            }

            return true;
        }

        static bool RayIntersectsTriangle(Ray ray, Vector3 v0, Vector3 v1, Vector3 v2, out float distance)
        {
            distance = 0f;

            const float epsilon = 1e-8f;
            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;
            Vector3 pvec = Vector3.Cross(ray.direction, edge2);
            float det = Vector3.Dot(edge1, pvec);

            if (Mathf.Abs(det) < epsilon)
                return false;

            float invDet = 1f / det;
            Vector3 tvec = ray.origin - v0;
            float u = Vector3.Dot(tvec, pvec) * invDet;
            if (u < 0f || u > 1f)
                return false;

            Vector3 qvec = Vector3.Cross(tvec, edge1);
            float v = Vector3.Dot(ray.direction, qvec) * invDet;
            if (v < 0f || u + v > 1f)
                return false;

            distance = Vector3.Dot(edge2, qvec) * invDet;
            return distance > 0f;
        }
    }
}
