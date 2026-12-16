using System;
using System.Collections.Generic;
using UnityEngine;

namespace VertexPaintTool
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    [AddComponentMenu("Rendering/Vertex Paint Data")]
    public sealed class VertexPaintData : MonoBehaviour
    {
        public enum StorageMode
        {
            BakedAsset = 0,

            SceneOnly = 1,
        }

        public static readonly Color32 Unpainted = new Color32(0, 0, 0, 255);

        [SerializeField, HideInInspector] Mesh m_SourceMesh;
        [SerializeField, HideInInspector] StorageMode m_StorageMode = StorageMode.BakedAsset;
        [SerializeField, HideInInspector] Mesh m_PaintedMesh;
        [SerializeField, HideInInspector] int m_VertexCount;
        [SerializeField, HideInInspector] int[] m_PaintedIndices = Array.Empty<int>();
        [SerializeField, HideInInspector] Color32[] m_PaintedColors = Array.Empty<Color32>();
        [SerializeField, HideInInspector] int m_Revision;

        Color32[] m_Buffer;
        Mesh m_RuntimeMesh;
        int m_BufferRevision = -1;
        bool m_Applying;
        bool m_WarnedMissingAsset;

        public Mesh SourceMesh => m_SourceMesh;

        public Mesh PaintedMesh => m_PaintedMesh;

        public StorageMode Storage => m_StorageMode;

        public int VertexCount => m_VertexCount;

        public bool HasPaint => m_PaintedIndices != null && m_PaintedIndices.Length > 0;

        public int PaintedVertexCount => m_PaintedIndices != null ? m_PaintedIndices.Length : 0;

        public Color32[] Colors
        {
            get
            {
                EnsureBuffer();
                return m_Buffer;
            }
        }

        public int SourceVertexCount => m_SourceMesh != null ? m_SourceMesh.vertexCount : 0;

        public bool HasVertexCountMismatch => m_SourceMesh != null && m_VertexCount > 0 && m_SourceMesh.vertexCount != m_VertexCount;

        public bool IsOutOfSync => m_BufferRevision != m_Revision;

        #region Public API (used by the editor tool)

        public void SetSourceMesh(Mesh mesh)
        {
            m_SourceMesh = mesh;
            m_VertexCount = mesh != null ? mesh.vertexCount : 0;
            m_PaintedIndices = Array.Empty<int>();
            m_PaintedColors = Array.Empty<Color32>();
            m_Buffer = null;
            m_BufferRevision = -1;
            m_Revision++;
            EnsureBuffer();
        }

        public void AdoptSourceMesh(Mesh mesh)
        {
            m_SourceMesh = mesh;
            m_VertexCount = mesh != null ? mesh.vertexCount : 0;
            m_Buffer = null;
            m_BufferRevision = -1;
            m_Revision++;
            EnsureBuffer();
        }

        public void SetPaintedMesh(Mesh mesh)
        {
            m_PaintedMesh = mesh;
        }

        public void SetStorageMode(StorageMode mode)
        {
            m_StorageMode = mode;
        }

        public void CommitColors()
        {
            EnsureBuffer();

            var buffer = m_Buffer;
            int unpainted = 0;
            for (int i = 0; i < buffer.Length; i++)
            {
                if (!IsPainted(buffer[i]))
                    unpainted++;
            }

            int count = buffer.Length - unpainted;
            var indices = new int[count];
            var colors = new Color32[count];

            int w = 0;
            for (int i = 0; i < buffer.Length; i++)
            {
                Color32 c = buffer[i];
                if (!IsPainted(c))
                    continue;
                indices[w] = i;
                colors[w] = c;
                w++;
            }

            m_PaintedIndices = indices;
            m_PaintedColors = colors;
            m_VertexCount = buffer.Length;
            m_Revision++;
            m_BufferRevision = m_Revision;
        }

        public void RebuildFromSerialized()
        {
            m_Buffer = null;
            m_BufferRevision = -1;
            EnsureBuffer();
        }

        public void Reinitialize()
        {
            m_VertexCount = SourceVertexCount;
            m_PaintedIndices = Array.Empty<int>();
            m_PaintedColors = Array.Empty<Color32>();
            m_Buffer = null;
            m_BufferRevision = -1;
            m_Revision++;
            EnsureBuffer();
            CommitColors();
            ApplyToMesh();
        }

        public void ClearPaint()
        {
            EnsureBuffer();
            for (int i = 0; i < m_Buffer.Length; i++)
                m_Buffer[i] = Unpainted;
            CommitColors();
            ApplyToMesh();
        }

        public bool ImportColorsFromMesh()
        {
            if (m_SourceMesh == null)
                return false;

            var sourceColors = m_SourceMesh.colors32;
            if (sourceColors == null || sourceColors.Length == 0 || sourceColors.Length != m_SourceMesh.vertexCount)
                return false;

            m_VertexCount = sourceColors.Length;
            m_Buffer = null;
            m_BufferRevision = -1;
            m_Revision++;
            EnsureBuffer();
            Array.Copy(sourceColors, m_Buffer, sourceColors.Length);
            CommitColors();
            return true;
        }

        public void ApplyToMesh(bool markDirty = true)
        {
            if (m_Applying)
                return;

            var filter = GetComponent<MeshFilter>();
            if (filter == null)
                return;

            Mesh target;
            if (m_StorageMode == StorageMode.BakedAsset)
            {
                target = m_PaintedMesh;
                if (target == null)
                {
                    if (!m_WarnedMissingAsset)
                    {
                        m_WarnedMissingAsset = true;
                        Debug.LogWarning(
                            "[Vertex Paint] BakedAsset mode is active but no painted mesh asset is assigned yet. " +
                            "Open Tools > Vertex Paint Tool and paint the object once, or use Reapply in the component inspector.",
                            this);
                    }
                    return;
                }
            }
            else
            {
                target = EnsureRuntimeMesh();
            }

            if (target == null)
                return;

            var colors = Colors;
            if (target.vertexCount != colors.Length)
            {
                Debug.LogWarning(
                    $"[Vertex Paint] Vertex count mismatch: paint data has {colors.Length} vertices, mesh '{target.name}' has {target.vertexCount}.",
                    this);
                return;
            }

            m_Applying = true;
            try
            {
                target.colors32 = colors;
                if (filter.sharedMesh != target)
                    filter.sharedMesh = target;

#if UNITY_EDITOR
                if (!Application.isPlaying && markDirty)
                {
                    UnityEditor.EditorUtility.SetDirty(target);
                    UnityEditor.EditorUtility.SetDirty(this);
                    UnityEditor.EditorUtility.SetDirty(filter);
                }
#endif
            }
            finally
            {
                m_Applying = false;
            }
        }

        #endregion

        #region Unity messages

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!s_Active.Contains(this))
                s_Active.Add(this);
#endif
            if (m_StorageMode == StorageMode.SceneOnly)
            {
                EnsureBuffer();
                ApplyToMesh(markDirty: false);
                return;
            }

#if UNITY_EDITOR
            var filter = GetComponent<MeshFilter>();
            if (!Application.isPlaying && filter != null && m_PaintedMesh != null && filter.sharedMesh == null)
                filter.sharedMesh = m_PaintedMesh;
#endif
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            s_Active.Remove(this);
#endif
            var filter = GetComponent<MeshFilter>();
            if (filter != null && m_RuntimeMesh != null && filter.sharedMesh == m_RuntimeMesh)
                filter.sharedMesh = m_SourceMesh;

            DestroyRuntimeMesh();
        }

        void OnValidate()
        {
            if (m_BufferRevision == m_Revision)
                return;

            m_Buffer = null;
            m_BufferRevision = -1;
            EnsureBuffer();
        }

        #endregion

        #region Internals

#if UNITY_EDITOR
        static readonly List<VertexPaintData> s_Active = new List<VertexPaintData>();

        [UnityEditor.InitializeOnLoadMethod]
        static void RegisterEditorHooks()
        {
            UnityEditor.Undo.undoRedoPerformed -= OnEditorUndoRedo;
            UnityEditor.Undo.undoRedoPerformed += OnEditorUndoRedo;
        }

        static void OnEditorUndoRedo()
        {
            for (int i = s_Active.Count - 1; i >= 0; i--)
            {
                var data = s_Active[i];
                if (data == null)
                {
                    s_Active.RemoveAt(i);
                    continue;
                }

                if (!data.IsOutOfSync)
                    continue;

                data.RebuildFromSerialized();
                data.ApplyToMesh(markDirty: true);

                if (data.PaintedMesh != null)
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(data.PaintedMesh);
            }
        }
#endif

        static bool IsPainted(Color32 c) => c.r != 0 || c.g != 0 || c.b != 0;

        void EnsureBuffer()
        {
            int count = m_VertexCount;
            if (m_Buffer != null && m_Buffer.Length == count && m_BufferRevision == m_Revision)
                return;

            var buffer = new Color32[count];
            for (int i = 0; i < count; i++)
                buffer[i] = Unpainted;

            if (m_PaintedIndices != null && m_PaintedColors != null)
            {
                int n = Mathf.Min(m_PaintedIndices.Length, m_PaintedColors.Length);
                for (int i = 0; i < n; i++)
                {
                    int index = m_PaintedIndices[i];
                    if ((uint)index < (uint)count)
                        buffer[index] = m_PaintedColors[i];
                }
            }

            m_Buffer = buffer;
            m_BufferRevision = m_Revision;
        }

        Mesh EnsureRuntimeMesh()
        {
            if (m_SourceMesh == null)
                return null;

            if (m_RuntimeMesh != null && m_RuntimeMesh.vertexCount == m_SourceMesh.vertexCount)
                return m_RuntimeMesh;

            DestroyRuntimeMesh();

            var mesh = Instantiate(m_SourceMesh);
            mesh.name = m_SourceMesh.name + " (painted)";
            mesh.hideFlags = HideFlags.DontSave;
            m_RuntimeMesh = mesh;
            return mesh;
        }

        void DestroyRuntimeMesh()
        {
            if (m_RuntimeMesh == null)
                return;

            if (Application.isPlaying)
                Destroy(m_RuntimeMesh);
            else
                DestroyImmediate(m_RuntimeMesh);

            m_RuntimeMesh = null;
        }

        #endregion
    }
}
