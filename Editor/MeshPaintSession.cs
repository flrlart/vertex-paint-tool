using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VertexPaintTool
{
    internal sealed class MeshPaintSession
    {
        public GameObject Target { get; private set; }
        public MeshFilter Filter { get; private set; }
        public VertexPaintData Data { get; private set; }
        public string Status { get; private set; } = string.Empty;

        public bool HasTarget => Filter != null;

        public Mesh SourceMesh => Data != null ? Data.SourceMesh : (Filter != null ? Filter.sharedMesh : null);

        Mesh m_CachedSource;
        Matrix4x4 m_CachedMatrix;
        Vector3[] m_WorldPositions;
        Vector3[] m_WorldNormals;
        readonly MeshTriangleBvh m_Bvh = new MeshTriangleBvh();
        readonly VertexSpatialGrid m_Grid = new VertexSpatialGrid();
        readonly List<int> m_Candidates = new List<int>();

        bool m_StrokeActive;
        GameObject m_TargetRoot;

        public bool SetTarget(GameObject target)
        {
            if (target != null && target == m_TargetRoot && Filter != null)
                return true;

            EndStroke();

            m_TargetRoot = target;

            Filter = null;
            if (target != null)
            {
                Filter = target.GetComponent<MeshFilter>();
                if (Filter == null)
                    Filter = target.GetComponentInChildren<MeshFilter>(true);
            }

            Target = Filter != null ? Filter.gameObject : target;
            Data = Target != null ? Target.GetComponent<VertexPaintData>() : null;

            InvalidateCaches();
            Status = string.Empty;

            if (target == null)
                return false;

            if (Filter == null)
            {
                Status = "Selected object has no MeshFilter (children checked as well).";
                return false;
            }

            return true;
        }

        public void RefreshComponent()
        {
            if (Target == null)
                return;

            if (Filter == null)
            {
                Filter = Target.GetComponent<MeshFilter>();
                if (Filter == null)
                    Filter = Target.GetComponentInChildren<MeshFilter>(true);
            }

            if (Filter != null)
                Target = Filter.gameObject;

            Data = Target != null ? Target.GetComponent<VertexPaintData>() : null;
            if (Data == null)
                InvalidateCaches();
        }

        public bool TryPrepare(bool createComponent)
        {
            if (Filter == null)
            {
                Status = "Selected object has no MeshFilter.";
                return false;
            }

            bool createdComponent = false;

            if (Target == null || !Target.scene.IsValid())
            {
                Status = "Select an object from the scene (prefab instances and prefab stage are fine).";
                return false;
            }

            if (Data == null)
            {
                Data = Filter.GetComponent<VertexPaintData>();
            }

            if (Data == null)
            {
                if (!createComponent)
                {
                    Status = "First stroke will add the VertexPaintData component.";
                    return false;
                }

                Data = Undo.AddComponent<VertexPaintData>(Filter.gameObject);
                if (Data == null)
                {
                    Status = "Could not add the VertexPaintData component.";
                    return false;
                }

                createdComponent = true;
            }

            if (Data.SourceMesh == null)
            {
                Mesh source = Filter.sharedMesh;
                if (source == null)
                {
                    Status = "MeshFilter has no mesh assigned.";
                    return false;
                }

                if (Data.PaintedMesh != null || Data.HasPaint)
                    Data.AdoptSourceMesh(source);
                else
                    Data.SetSourceMesh(source);

                EditorUtility.SetDirty(Data);
            }

            if (createdComponent)
                Data.ImportColorsFromMesh();

            if (Data.HasVertexCountMismatch)
            {
                Status = $"Source mesh vertex count changed ({Data.VertexCount} -> {Data.SourceVertexCount}). " +
                         "Reset the paint data in the VertexPaintData inspector.";
                return false;
            }

            Mesh currentMesh = Filter.sharedMesh;
            bool meshMatchesData = currentMesh == null ||
                                    currentMesh == Data.SourceMesh ||
                                    Data.Storage == VertexPaintData.StorageMode.SceneOnly ||
                                    (Data.PaintedMesh != null && currentMesh == Data.PaintedMesh);

            if (!meshMatchesData)
            {
                Status = "MeshFilter uses a different mesh than the paint source. Reset or recreate the paint data first.";
                return false;
            }

            if (Data.VertexCount == 0 && Data.SourceVertexCount > 0)
            {
                Data.SetSourceMesh(Data.SourceMesh);
                EditorUtility.SetDirty(Data);
            }

            if (Data.Storage == VertexPaintData.StorageMode.BakedAsset)
            {
                Mesh painted = Data.PaintedMesh;
                if (!PaintedMeshAssetUtility.IsUsableAsset(painted, Data.SourceMesh) ||
                    PaintedMeshAssetUtility.IsPaintedMeshShared(Data, painted))
                {
                    painted = PaintedMeshAssetUtility.CreatePaintedMeshAsset(Data.SourceMesh);
                    if (painted == null)
                    {
                        Status = "Could not create the painted mesh asset.";
                        return false;
                    }

                    Data.SetPaintedMesh(painted);
                    Data.ApplyToMesh(markDirty: false);
                }

                if (Filter.sharedMesh != painted)
                {
                    Undo.RecordObject(Filter, "Assign Painted Mesh");
                    Filter.sharedMesh = painted;
                    EditorUtility.SetDirty(Filter);
                }
            }

            Data.ApplyToMesh(markDirty: false);

            if (!EnsureCaches())
            {
                Status = "Mesh has no vertices to paint.";
                return false;
            }

            Status = string.Empty;
            EditorUtility.SetDirty(Data);
            return true;
        }

        public bool BeginStroke()
        {
            if (m_StrokeActive)
                return true;

            if (!TryPrepare(createComponent: true) || Data == null)
                return false;

            Undo.RegisterCompleteObjectUndo(Data, "Paint Vertices");
            m_StrokeActive = true;
            return true;
        }

        public void EndStroke()
        {
            if (!m_StrokeActive)
                return;

            m_StrokeActive = false;

            if (Data == null)
                return;

            Data.CommitColors();
            Data.ApplyToMesh();
            EditorUtility.SetDirty(Data);

            if (VertexPaintSettings.AutoSaveAsset)
                PaintedMeshAssetUtility.Save(Data.PaintedMesh);

            MarkSceneDirty();
        }

        public bool Paint(Ray worldRay, VertexPaintBrushSettings settings, out MeshRayHit hit)
        {
            hit = default;

            if (!m_StrokeActive || Data == null)
                return false;

            if (!TryGetHit(worldRay, out hit))
                return false;

            var colors = Data.Colors;
            if (m_WorldPositions == null || colors.Length != m_WorldPositions.Length)
            {
                Status = $"Paint data holds {colors.Length} vertices but the mesh under the cursor has " +
                         $"{m_WorldPositions?.Length ?? 0}. Reset the paint data in the VertexPaintData inspector.";
                return false;
            }

            m_Grid.Query(hit.Point, settings.Radius, m_Candidates);

            if (m_Candidates.Count == 0)
            {
                Status = $"No vertices inside the brush (radius {settings.Radius:0.###}). " +
                         "Increase the radius with ] or paint on a denser mesh.";
                return false;
            }

            var parameters = new PaintBrushParameters
            {
                Mode = settings.Mode,
                Radius = settings.Radius,
                Strength = settings.Strength,
                Flow = settings.Flow,
                Hardness = settings.Hardness,
                FrontFacesOnly = settings.FrontFacesOnly,
                Exclusive = settings.Exclusive,
                FaceAngleLimit = settings.FaceAngleLimit,
            };

            Vector3 viewDirection = hit.Point - worldRay.origin;
            int changed = PaintBrush.Apply(parameters, colors, m_Candidates, m_WorldPositions, m_WorldNormals,
                hit.Point, ResolveReferenceNormal(hit), viewDirection);

            if (changed == 0)
            {
                Status = "Nothing changed: every vertex inside the brush was rejected " +
                         "(Front Faces Only / Max Face Angle) or already fully painted.";
                return false;
            }

            Status = string.Empty;
            Data.ApplyToMesh(markDirty: false);
            EditorUtility.SetDirty(Data);
            return true;
        }

        public bool TryGetHit(Ray worldRay, out MeshRayHit hit)
        {
            hit = default;
            return EnsureCaches() && m_Bvh.Raycast(worldRay, out hit);
        }

        Vector3 ResolveReferenceNormal(in MeshRayHit hit)
        {
            if (m_WorldNormals != null &&
                (uint)hit.VertexA < (uint)m_WorldNormals.Length &&
                (uint)hit.VertexB < (uint)m_WorldNormals.Length &&
                (uint)hit.VertexC < (uint)m_WorldNormals.Length)
            {
                Vector3 sum = m_WorldNormals[hit.VertexA] + m_WorldNormals[hit.VertexB] + m_WorldNormals[hit.VertexC];
                if (sum.sqrMagnitude > 1e-8f)
                    return sum.normalized;
            }

            return hit.Normal;
        }

        public void FillAll(VertexPaintMode mode)
        {
            if (!BeginStroke())
                return;

            var colors = Data.Colors;
            Color32 fill = VertexPaintUtility.ToZoneColor(mode);
            for (int i = 0; i < colors.Length; i++)
                colors[i] = fill;

            EndStroke();
        }

        public void ClearAll()
        {
            if (!BeginStroke())
                return;

            var colors = Data.Colors;
            for (int i = 0; i < colors.Length; i++)
                colors[i] = VertexPaintData.Unpainted;

            EndStroke();
        }

        public void HandleUndoRedo()
        {
            if (Target != null && (Data == null || !Data))
                Data = Target.GetComponent<VertexPaintData>();

            if (Data == null)
                return;

            Data.RebuildFromSerialized();
            Data.ApplyToMesh();
            InvalidateCaches();
        }

        public void InvalidateCaches()
        {
            m_CachedSource = null;
            m_CachedMatrix = default;
            m_WorldPositions = null;
            m_WorldNormals = null;
            m_Bvh.Clear();
            m_Grid.Clear();
        }

        public void Dispose()
        {
            EndStroke();
            InvalidateCaches();
        }

        bool EnsureCaches(bool force = false)
        {
            if (Filter == null)
                return false;

            Mesh source = ResolvePickMesh();
            if (source == null)
                return false;

            Matrix4x4 matrix = Filter.transform.localToWorldMatrix;
            int vertexCount = source.vertexCount;

            if (!force &&
                source == m_CachedSource &&
                matrix == m_CachedMatrix &&
                m_WorldPositions != null &&
                m_WorldPositions.Length == vertexCount &&
                m_Bvh.IsValid &&
                m_Grid.IsBuilt)
            {
                return true;
            }

            var sourceVertices = source.vertices;
            if (sourceVertices == null || sourceVertices.Length != vertexCount || vertexCount == 0)
            {
                Status = $"Mesh '{source.name}' has no readable vertex data. Enable Read/Write in the model importer " +
                         "or use a mesh that lives inside the project.";
                return false;
            }

            var sourceNormals = source.normals;
            if (sourceNormals == null || sourceNormals.Length != vertexCount)
                sourceNormals = new Vector3[vertexCount];

            if (m_WorldPositions == null || m_WorldPositions.Length != vertexCount)
            {
                m_WorldPositions = new Vector3[vertexCount];
                m_WorldNormals = new Vector3[vertexCount];
            }

            for (int i = 0; i < vertexCount; i++)
            {
                m_WorldPositions[i] = matrix.MultiplyPoint3x4(sourceVertices[i]);
                m_WorldNormals[i] = matrix.MultiplyVector(sourceNormals[i]);
            }

            var bounds = new Bounds(m_WorldPositions[0], Vector3.zero);
            for (int i = 1; i < vertexCount; i++)
                bounds.Encapsulate(m_WorldPositions[i]);

            m_Grid.Build(m_WorldPositions, bounds);
            m_Bvh.Build(source, matrix);

            m_CachedSource = source;
            m_CachedMatrix = matrix;

            if (m_Bvh.IsValid)
                Status = string.Empty;

            return m_Bvh.IsValid;
        }

        Mesh ResolvePickMesh()
        {
            if (Data != null)
            {
                if (IsPickableMesh(Data.SourceMesh))
                    return Data.SourceMesh;

                if (IsPickableMesh(Data.PaintedMesh))
                    return Data.PaintedMesh;
            }

            Mesh filterMesh = Filter != null ? Filter.sharedMesh : null;
            if (IsPickableMesh(filterMesh))
                return filterMesh;

            if (filterMesh == null)
                Status = "MeshFilter has no mesh assigned.";
            else if (!filterMesh.isReadable)
                Status = $"Mesh '{filterMesh.name}' is not Read/Write enabled. Enable Read/Write in the model importer " +
                         "or use a mesh that lives inside the project.";
            else
                Status = "Mesh has no vertices to paint.";

            return null;
        }

        static bool IsPickableMesh(Mesh mesh)
        {
            return mesh != null && mesh.isReadable && mesh.vertexCount > 0;
        }

        void MarkSceneDirty()
        {
            if (Application.isPlaying || Target == null)
                return;

            var scene = Target.scene;
            if (scene.IsValid())
                EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
