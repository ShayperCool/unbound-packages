// Clean-room Unbound UGUI PanelRaycaster (MIT License)
#if PACKAGE_UITOOLKIT || !UNBOUND_ASMDEF_VERSION_DEFINES_ACTIVE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UIElements
{
    public partial class PanelRaycaster : BaseRaycaster, IRuntimePanelComponent
    {
        private IPanel m_Panel;

        public IPanel panel
        {
            get => m_Panel;
            set => m_Panel = value;
        }

        public override int sortOrderPriority => 0;
        public override int renderOrderPriority => 0;
        public override Camera eventCamera => null;

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            // UI Toolkit runtime panel hit-testing hook when a runtime panel is attached.
        }
    }
}
#endif
