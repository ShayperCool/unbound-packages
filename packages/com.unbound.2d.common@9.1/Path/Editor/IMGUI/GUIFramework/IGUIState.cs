using UnityEngine;

namespace UnityEditor.U2D.Common.Path.GUIFramework
{
    internal interface IGUIState
    {
        Vector2 mousePosition { get; }
        int mouseButton { get; }
        int clickCount { get; }
        bool isShiftDown { get; }
        bool isAltDown { get; }
        bool isActionKeyDown { get; }
        KeyCode keyCode { get; }
        EventType eventType { get; }
        string commandName { get; }
        int nearestControl { get; set; }
        int hotControl { get; set; }
        bool changed { get; set; }
        int GetControlID(int hint, FocusType focusType);
        void AddControl(int controlID, float distance);
        bool Slider(int id, Vector3 position, Vector3 forward, Vector3 up, Vector3 right, out Vector3 newPosition);
        void UseEvent();
        void Repaint();
        bool HasCurrentCamera();
        float GetHandleSize(Vector3 position);
        float DistanceToSegment(Vector3 p1, Vector3 p2);
        float DistanceToCircle(Vector3 center, float radius);
        Vector3 GUIToWorld(Vector2 guiPosition, Vector3 planeNormal, Vector3 planePos);
    }
}
