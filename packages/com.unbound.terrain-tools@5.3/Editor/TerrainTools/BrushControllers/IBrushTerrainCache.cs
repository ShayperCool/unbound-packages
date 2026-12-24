using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public interface IBrushTerrainCache
    {
        bool canUpdateTerrainUnderCursor { get; }
        bool isRaycastHitUnderCursorValid { get; }
        RaycastHit raycastHitUnderCursor { get; }
        Terrain terrainUnderCursor { get; }
        void LockTerrainUnderCursor(bool cursorVisible);
        void UnlockTerrainUnderCursor();
    }
}
