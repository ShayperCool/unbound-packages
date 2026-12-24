using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public interface IBrushEventHandler
    {
        void ConsumeEvents(Terrain terrain, IOnSceneGUI editContext);
        void RegisterEvent(Event newEvent);
        void RequestRepaint();
    }
}
