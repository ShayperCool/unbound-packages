using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal class GUIState : IGUIState
    {
        public Vector2 mousePosition => Event.current != null ? Event.current.mousePosition : Vector2.zero;
        public int mouseButton => Event.current != null ? Event.current.button : 0;
        public int clickCount => Event.current != null ? Event.current.clickCount : 0;
        public bool isShiftDown => Event.current != null && Event.current.shift;
        public bool isAltDown => Event.current != null && Event.current.alt;
        public bool isActionKeyDown => Event.current != null && EditorGUI.actionKey;
        public KeyCode keyCode => Event.current != null ? Event.current.keyCode : KeyCode.None;
        public EventType eventType => Event.current != null ? Event.current.type : EventType.Ignore;
        public string commandName => Event.current != null ? Event.current.commandName : string.Empty;
        public int nearestControl { get => HandleUtility.nearestControl; set => HandleUtility.nearestControl = value; }
        public int hotControl { get => GUIUtility.hotControl; set => GUIUtility.hotControl = value; }
        public bool changed { get => GUI.changed; set => GUI.changed = value; }

        public int GetControlID(int hint, FocusType focusType) => GUIUtility.GetControlID(hint, focusType);
        public void AddControl(int controlID, float distance) => HandleUtility.AddControl(controlID, distance);

        public bool Slider(int id, Vector3 position, Vector3 forward, Vector3 up, Vector3 right, out Vector3 newPosition)
        {
            EditorGUI.BeginChangeCheck();
            newPosition = Handles.Slider2D(id, position, forward, right, up, HandleUtility.GetHandleSize(position) * 0.1f, Handles.DotHandleCap, Vector2.zero);
            return EditorGUI.EndChangeCheck();
        }

        public void UseEvent() => Event.current?.Use();
        public void Repaint() => HandleUtility.Repaint();
        public bool HasCurrentCamera() => Camera.current != null;
        public float GetHandleSize(Vector3 position) => HandleUtility.GetHandleSize(position);
        public float DistanceToSegment(Vector3 p1, Vector3 p2) => HandleUtility.DistanceToLine(p1, p2);
        public float DistanceToCircle(Vector3 center, float radius) => HandleUtility.DistanceToCircle(center, radius);

        public Vector3 GUIToWorld(Vector2 guiPosition, Vector3 planeNormal, Vector3 planePos)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
            Plane plane = new Plane(planeNormal, planePos);
            return plane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : planePos;
        }
    }
}
