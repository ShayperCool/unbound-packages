// Clean-room Unbound UGUI RaycastResult (MIT License)
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.EventSystems
{
    public partial struct RaycastResult
    {
        private GameObject m_GameObject;

        public GameObject gameObject
        {
            get => m_GameObject;
            set => m_GameObject = value;
        }

        public BaseRaycaster module;
        public float distance;
        public float index;
        public int depth;
        public int sortingGroupID;
        public int sortingGroupOrder;
        public int sortingLayer;
        public int sortingOrder;
        public Vector3 worldPosition;
        public Vector3 worldNormal;
        public Vector2 screenPosition;
        public int displayIndex;

        public bool isValid => module != null && gameObject != null;

        public void Clear()
        {
            gameObject = null;
            module = null;
            distance = 0;
            index = 0;
            depth = 0;
            sortingLayer = 0;
            sortingOrder = 0;
            sortingGroupID = SortingGroup.invalidSortingGroupID;
            sortingGroupOrder = 0;
            worldNormal = Vector3.up;
            worldPosition = Vector3.zero;
            screenPosition = Vector2.zero;
            displayIndex = 0;
        }

        public override string ToString()
        {
            if (gameObject == null)
                return "";
            return "Name: " + gameObject + "\n" +
                   "module: " + module + "\n" +
                   "distance: " + distance + "\n" +
                   "index: " + index + "\n" +
                   "depth: " + depth + "\n" +
                   "worldNormal: " + worldNormal + "\n" +
                   "worldPosition: " + worldPosition + "\n" +
                   "screenPosition: " + screenPosition + "\n" +
                   "module.sortOrderPriority: " + (module != null ? module.sortOrderPriority : 0) + "\n" +
                   "module.renderOrderPriority: " + (module != null ? module.renderOrderPriority : 0) + "\n" +
                   "sortingLayer: " + sortingLayer + "\n" +
                   "sortingOrder: " + sortingOrder;
        }
    }
}
