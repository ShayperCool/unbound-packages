// Clean-room Unbound UGUI RaycasterManager (MIT License)
using System.Collections.Generic;

namespace UnityEngine.EventSystems
{
    public static partial class RaycasterManager
    {
        private static readonly List<BaseRaycaster> s_Raycasters = new List<BaseRaycaster>();

        internal static void AddRaycaster(BaseRaycaster baseRaycaster)
        {
            if (baseRaycaster == null || s_Raycasters.Contains(baseRaycaster))
                return;
            s_Raycasters.Add(baseRaycaster);
        }

        public static List<BaseRaycaster> GetRaycasters()
        {
            return s_Raycasters;
        }

        internal static void RemoveRaycasters(BaseRaycaster baseRaycaster)
        {
            s_Raycasters.Remove(baseRaycaster);
        }

        internal static void ResetStaticsForDomainReload()
        {
            s_Raycasters.Clear();
        }
    }
}
