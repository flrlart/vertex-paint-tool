using UnityEditor;
using UnityEngine;

namespace VertexPaintTool
{
    internal static class VertexPaintSceneTool
    {
        static bool s_StrokeActive;
        static bool s_HasHover;
        static Vector3 s_HoverPoint;
        static Vector3 s_HoverNormal;
        static int s_ControlId;
        static string s_LastStatus = string.Empty;
        static string s_HintMessage = string.Empty;
        static double s_HintUntil;

        public static void OnSceneGUI(SceneView sceneView)
        {
            var window = VertexPaintWindow.Instance;
            var session = window != null ? window.Session : null;

            if (session == null || !session.HasTarget || !VertexPaintSettings.PaintEnabled)
            {
                if (s_StrokeActive)
                {
                    session?.EndStroke();
                    s_StrokeActive = false;
                    if (GUIUtility.hotControl == s_ControlId)
                        GUIUtility.hotControl = 0;
                }

                s_HasHover = false;

                if (session != null && VertexPaintSettings.PaintEnabled &&
                    Event.current != null && Event.current.type == EventType.Repaint)
                    DrawHint(session);

                return;
            }

            Event current = Event.current;
            if (current == null || sceneView.camera == null)
                return;

            var settings = VertexPaintSettings.Brush;
            Ray ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);

            bool updateHover =
                current.type == EventType.MouseMove ||
                current.type == EventType.MouseDrag ||
                current.type == EventType.MouseDown ||
                current.type == EventType.MouseUp ||
                current.type == EventType.ScrollWheel ||
                current.type == EventType.KeyDown;

            bool hasHit = s_HasHover;

            if (updateHover)
            {
                bool hit = session.TryGetHit(ray, out MeshRayHit hover);
                if (hit)
                {
                    s_HoverPoint = hover.Point;
                    s_HoverNormal = hover.Normal;
                }

                if (!string.Equals(session.Status, s_LastStatus, System.StringComparison.Ordinal))
                {
                    s_LastStatus = session.Status;

                    if (!string.IsNullOrEmpty(session.Status))
                    {
                        s_HintMessage = session.Status;
                        s_HintUntil = EditorApplication.timeSinceStartup + 3.0;
                    }

                    if (window != null)
                        window.Repaint();
                }

                hasHit = hit;
                s_HasHover = hit;

                if (hit || current.type == EventType.MouseMove)
                    sceneView.Repaint();
            }

            switch (current.type)
            {
                case EventType.MouseDown:
                    if (current.button == 0 && !current.alt && !current.control && GUIUtility.hotControl == 0 && hasHit)
                    {
                        if (session.BeginStroke())
                        {
                            session.Paint(ray, settings, out _);
                            s_ControlId = GUIUtility.GetControlID(FocusType.Passive);
                            GUIUtility.hotControl = s_ControlId;
                            s_StrokeActive = true;
                            current.Use();
                            sceneView.Repaint();
                        }
                    }
                    break;

                case EventType.MouseDrag:
                    if (s_StrokeActive && current.button == 0)
                    {
                        session.Paint(ray, settings, out _);
                        current.Use();
                        sceneView.Repaint();
                    }
                    break;

                case EventType.MouseUp:
                    if (s_StrokeActive && current.button == 0)
                    {
                        session.EndStroke();
                        s_StrokeActive = false;
                        if (GUIUtility.hotControl == s_ControlId)
                            GUIUtility.hotControl = 0;
                        current.Use();
                        SceneView.RepaintAll();
                        if (window != null)
                            window.Repaint();
                    }
                    break;

                case EventType.KeyDown:
                    if (HandleHotkey(current, sceneView))
                        current.Use();
                    break;

                case EventType.MouseLeaveWindow:
                    if (s_StrokeActive)
                    {
                        session.EndStroke();
                        s_StrokeActive = false;
                        if (GUIUtility.hotControl == s_ControlId)
                            GUIUtility.hotControl = 0;
                    }

                    s_HasHover = false;
                    break;
            }

            if (s_HasHover && current.type == EventType.Repaint)
                DrawCursor(settings);

            if (current.type == EventType.Repaint)
                DrawHint(session);
        }

        static void DrawHint(MeshPaintSession session)
        {
            string message;

            if (!session.HasTarget)
                message = string.IsNullOrEmpty(session.Status)
                    ? "Vertex Paint: select an object with a MeshFilter."
                    : "Vertex Paint: " + session.Status;
            else if (!s_HasHover && !string.IsNullOrEmpty(session.Status))
                message = "Vertex Paint: " + session.Status;
            else if (EditorApplication.timeSinceStartup < s_HintUntil)
                message = "Vertex Paint: " + s_HintMessage;
            else
                return;

            Handles.BeginGUI();

            var rect = new Rect(8f, 8f, 360f, 46f);
            GUI.Label(rect, message, EditorStyles.helpBox);

            Handles.EndGUI();
        }

        static bool HandleHotkey(Event current, SceneView sceneView)
        {
            var settings = VertexPaintSettings.Brush;
            bool handled = true;

            switch (current.keyCode)
            {
                case KeyCode.LeftBracket:
                    settings.Radius = Mathf.Max(0.01f, settings.Radius * 0.9f);
                    break;

                case KeyCode.RightBracket:
                    settings.Radius = Mathf.Min(50f, settings.Radius * 1.1f);
                    break;

                case KeyCode.Alpha1:
                case KeyCode.Keypad1:
                    settings.Mode = VertexPaintMode.Red;
                    break;

                case KeyCode.Alpha2:
                case KeyCode.Keypad2:
                    settings.Mode = VertexPaintMode.Green;
                    break;

                case KeyCode.Alpha3:
                case KeyCode.Keypad3:
                    settings.Mode = VertexPaintMode.Blue;
                    break;

                case KeyCode.Alpha4:
                case KeyCode.Keypad4:
                    settings.Mode = VertexPaintMode.Erase;
                    break;

                default:
                    handled = false;
                    break;
            }

            if (handled)
            {
                sceneView.Repaint();
                if (VertexPaintWindow.Instance != null)
                    VertexPaintWindow.Instance.Repaint();
            }

            return handled;
        }

        static void DrawCursor(VertexPaintBrushSettings settings)
        {
            Color color = VertexPaintUtility.ModeColor(settings.Mode);

            float radius = settings.Radius;
            color.a = 0.9f;
            Handles.color = color;
            Handles.DrawWireDisc(s_HoverPoint, s_HoverNormal, radius);

            color.a = 0.06f;
            Handles.color = color;
            Handles.DrawSolidDisc(s_HoverPoint, s_HoverNormal, radius);

            float coreRadius = radius * Mathf.Clamp01(settings.Hardness);
            if (coreRadius > radius * 0.02f)
            {
                color.a = 0.35f;
                Handles.color = color;
                Handles.DrawWireDisc(s_HoverPoint, s_HoverNormal, coreRadius);
            }

            color.a = 0.75f;
            Handles.color = color;
            Handles.DrawLine(s_HoverPoint, s_HoverPoint + s_HoverNormal * radius * 0.15f);
        }
    }
}
