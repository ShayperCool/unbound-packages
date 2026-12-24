// Clean-room Unbound UGUI PanelEventHandler regression tests (MIT License)
#if PACKAGE_UITOOLKIT || !UNBOUND_ASMDEF_VERSION_DEFINES_ACTIVE
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace UnityEngine.UI.Tests
{
    public class PanelEventHandlerRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private EventSystem m_EventSystem;
        private PanelEventHandler m_Handler;
        private PanelSettings m_PanelSettings;
        private UIDocument m_Document;
        private VisualElement m_TargetElement;
        private IRuntimePanel m_RuntimePanel;

        [SetUp]
        public void SetUp()
        {
            var esGo = new GameObject("PanelEventHandlerTest_EventSystem");
            m_Created.Add(esGo);
            m_EventSystem = esGo.AddComponent<EventSystem>();

            m_PanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            m_Created.Add(m_PanelSettings);

            var panelGo = new GameObject("PanelEventHandlerTest_Panel");
            m_Created.Add(panelGo);
            m_Document = panelGo.AddComponent<UIDocument>();
            m_Document.panelSettings = m_PanelSettings;

            m_RuntimePanel = m_Document.runtimePanel;
            Assert.IsNotNull(m_RuntimePanel, "UIDocument must provide an active IRuntimePanel.");

            var root = m_RuntimePanel.visualTree;
            root.style.width = 400f;
            root.style.height = 300f;

            m_TargetElement = new VisualElement
            {
                name = "TestTarget",
                focusable = true,
                pickingMode = PickingMode.Position,
            };
            m_TargetElement.style.position = Position.Absolute;
            m_TargetElement.style.left = 0f;
            m_TargetElement.style.top = 0f;
            m_TargetElement.style.width = 400f;
            m_TargetElement.style.height = 300f;
            root.Add(m_TargetElement);

            // Ensure styles and layout are computed so Pick(point) hits m_TargetElement.
            m_RuntimePanel.visualTree.MarkDirtyRepaint();
            var panelType = m_RuntimePanel.GetType();
            panelType.GetMethod("ApplyStyles", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.Invoke(m_RuntimePanel, null);
            panelType.GetMethod("ValidateLayout", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.Invoke(m_RuntimePanel, null);

            m_Handler = panelGo.AddComponent<PanelEventHandler>();
            m_Handler.panel = m_RuntimePanel;
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Handler != null)
                m_Handler.panel = null;
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
        }

        private Vector2 PanelPosToBottomLeftScreen(Vector2 panelPos)
        {
            float h = Screen.height > 0 ? Screen.height : 0f;
            return new Vector2(panelPos.x, h - panelPos.y);
        }

        [Test]
        public void PointerEvents_MoveDownUpClickScrollEnterExit_ForwardToPanel()
        {
            int moveCount = 0;
            int downCount = 0;
            int upCount = 0;
            int clickCount = 0;
            int wheelCount = 0;
            Vector3 lastWheelDelta = Vector3.zero;
            int enterCount = 0;
            int leaveCount = 0;

            m_TargetElement.RegisterCallback<PointerMoveEvent>(_ => moveCount++);
            m_TargetElement.RegisterCallback<PointerDownEvent>(_ => downCount++);
            m_TargetElement.RegisterCallback<PointerUpEvent>(_ => upCount++);
            m_TargetElement.RegisterCallback<ClickEvent>(_ => clickCount++);
            m_TargetElement.RegisterCallback<WheelEvent>(evt => { wheelCount++; lastWheelDelta = evt.delta; });
            m_TargetElement.RegisterCallback<PointerEnterEvent>(_ => enterCount++);
            m_TargetElement.RegisterCallback<PointerLeaveEvent>(_ => leaveCount++);

            var ped = new PointerEventData(m_EventSystem)
            {
                pointerId = -1,
                button = PointerEventData.InputButton.Left,
                position = PanelPosToBottomLeftScreen(new Vector2(50f, 50f)),
                delta = new Vector2(4f, 2f),
                clickCount = 1,
                scrollDelta = new Vector2(0f, 2f),
            };

            m_Handler.OnPointerEnter(ped);
            m_Handler.OnPointerMove(ped);
            m_Handler.OnPointerDown(ped);
            m_Handler.OnPointerUp(ped);
            m_Handler.OnPointerClick(ped);
            m_Handler.OnScroll(ped);
            m_Handler.OnPointerExit(ped);

            Assert.GreaterOrEqual(enterCount, 1, "Expected PointerEnterEvent on panel target.");
            Assert.GreaterOrEqual(moveCount, 1, "Expected PointerMoveEvent on panel target.");
            Assert.AreEqual(1, downCount, "Expected PointerDownEvent on panel target.");
            Assert.AreEqual(1, upCount, "Expected PointerUpEvent on panel target.");
            Assert.AreEqual(1, clickCount, "Expected exactly 1 ClickEvent (no duplicate on Down->Up->Click).");
            Assert.AreEqual(1, wheelCount, "Expected WheelEvent on panel target.");
            Assert.Less(lastWheelDelta.y, 0f, "Positive UGUI scrollDelta.y should invert to negative UIElements wheel delta.y.");
            Assert.GreaterOrEqual(leaveCount, 1, "Expected PointerLeaveEvent on panel exit.");

            // Standalone OnPointerClick without prior OnPointerDown must also deliver ClickEvent.
            m_Handler.OnPointerClick(ped);
            Assert.AreEqual(2, clickCount, "Standalone OnPointerClick must dispatch ClickEvent.");
        }

        [Test]
        public void NavigationAndSelectionEvents_SubmitCancelMoveSelectDeselect_ForwardToPanel()
        {
            int submitCount = 0;
            int cancelCount = 0;
            NavigationMoveEvent.Direction lastMoveDir = NavigationMoveEvent.Direction.None;

            m_TargetElement.RegisterCallback<NavigationSubmitEvent>(evt => { submitCount++; evt.StopPropagation(); });
            m_TargetElement.RegisterCallback<NavigationCancelEvent>(evt => { cancelCount++; evt.StopPropagation(); });
            m_TargetElement.RegisterCallback<NavigationMoveEvent>(evt => { lastMoveDir = evt.direction; evt.StopPropagation(); });

            m_TargetElement.Focus();
            Assert.AreSame(m_TargetElement, m_RuntimePanel.focusController.focusedElement);

            var baseData = new BaseEventData(m_EventSystem);
            m_Handler.OnSubmit(baseData);
            Assert.AreEqual(1, submitCount);
            Assert.IsTrue(baseData.used, "Stopped UIElements event must mark BaseEventData as used.");

            var cancelData = new BaseEventData(m_EventSystem);
            m_Handler.OnCancel(cancelData);
            Assert.AreEqual(1, cancelCount);
            Assert.IsTrue(cancelData.used);

            var axisData = new AxisEventData(m_EventSystem) { moveDir = MoveDirection.Right, moveVector = Vector2.right };
            m_Handler.OnMove(axisData);
            Assert.AreEqual(NavigationMoveEvent.Direction.Right, lastMoveDir);
            Assert.IsTrue(axisData.used);

            m_Handler.OnDeselect(new BaseEventData(m_EventSystem));
            Assert.IsNull(m_RuntimePanel.focusController.focusedElement, "OnDeselect should blur panel focus.");

            m_Handler.OnSelect(new BaseEventData(m_EventSystem));
            Assert.AreSame(m_TargetElement, m_RuntimePanel.focusController.focusedElement, "OnSelect should restore panel focus.");
        }

        [Test]
        public void NullPanel_DoesNotThrow()
        {
            m_Handler.panel = null;
            var ped = new PointerEventData(m_EventSystem);
            var bed = new BaseEventData(m_EventSystem);
            var aed = new AxisEventData(m_EventSystem);

            Assert.DoesNotThrow(() =>
            {
                m_Handler.OnPointerEnter(ped);
                m_Handler.OnPointerMove(ped);
                m_Handler.OnPointerDown(ped);
                m_Handler.OnPointerUp(ped);
                m_Handler.OnPointerClick(ped);
                m_Handler.OnScroll(ped);
                m_Handler.OnPointerExit(ped);
                m_Handler.OnSelect(bed);
                m_Handler.OnDeselect(bed);
                m_Handler.OnSubmit(bed);
                m_Handler.OnCancel(bed);
                m_Handler.OnMove(aed);
            });
        }

        [Test]
        public void SteadyStateForwarding_ZeroGCAlloc()
        {
            int moves = 0;
            int submits = 0;
            m_TargetElement.RegisterCallback<PointerMoveEvent>(_ => moves++);
            m_TargetElement.RegisterCallback<NavigationSubmitEvent>(_ => submits++);
            m_TargetElement.Focus();

            var ped = new PointerEventData(m_EventSystem)
            {
                pointerId = -1,
                button = PointerEventData.InputButton.Left,
                position = PanelPosToBottomLeftScreen(new Vector2(60f, 60f)),
                delta = new Vector2(1f, 0f),
                scrollDelta = new Vector2(0f, 1f),
            };
            var bed = new BaseEventData(m_EventSystem);
            var aed = new AxisEventData(m_EventSystem) { moveDir = MoveDirection.Down, moveVector = Vector2.down };

            // Warm up UIElements event pools and dispatcher paths
            for (int i = 0; i < 4; i++)
            {
                m_Handler.OnPointerMove(ped);
                m_Handler.OnScroll(ped);
                m_Handler.OnSubmit(bed);
                m_Handler.OnCancel(bed);
                m_Handler.OnMove(aed);
            }

            // Measure baseline cost of UIElements core EventDispatcher (without PanelEventHandler)
            // using the exact same pooled event sequence so we isolate PanelEventHandler's own GC delta.
            var reusableWheelEvent = new Event { type = EventType.ScrollWheel, delta = new Vector2(0f, -3f) };
            long baseBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
            {
                using (var e = PointerMoveEvent.GetPooled()) m_RuntimePanel.visualTree.SendEvent(e);
                using (var e = WheelEvent.GetPooled(reusableWheelEvent)) m_RuntimePanel.visualTree.SendEvent(e);
                using (var e = NavigationSubmitEvent.GetPooled()) m_RuntimePanel.visualTree.SendEvent(e);
                using (var e = NavigationCancelEvent.GetPooled()) m_RuntimePanel.visualTree.SendEvent(e);
                using (var e = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down)) m_RuntimePanel.visualTree.SendEvent(e);
            }
            long baseAlloc = GC.GetAllocatedBytesForCurrentThread() - baseBefore;

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
            {
                m_Handler.OnPointerMove(ped);
                m_Handler.OnScroll(ped);
                m_Handler.OnSubmit(bed);
                m_Handler.OnCancel(bed);
                m_Handler.OnMove(aed);
            }
            long handlerAlloc = GC.GetAllocatedBytesForCurrentThread() - before;

            // Also verify 0 B absolute GC when forwarding to a mock IPanel (no core EventDispatcher).
            var mockPanel = new ZeroAllocMockPanel();
            m_Handler.panel = mockPanel;
            for (int i = 0; i < 4; i++)
            {
                m_Handler.OnPointerMove(ped);
                m_Handler.OnPointerDown(ped);
                m_Handler.OnPointerUp(ped);
                m_Handler.OnPointerClick(ped);
                m_Handler.OnScroll(ped);
                m_Handler.OnSubmit(bed);
                m_Handler.OnCancel(bed);
                m_Handler.OnMove(aed);
            }
            long mockBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++)
            {
                m_Handler.OnPointerMove(ped);
                m_Handler.OnPointerDown(ped);
                m_Handler.OnPointerUp(ped);
                m_Handler.OnPointerClick(ped);
                m_Handler.OnScroll(ped);
                m_Handler.OnSubmit(bed);
                m_Handler.OnCancel(bed);
                m_Handler.OnMove(aed);
            }
            long mockAlloc = GC.GetAllocatedBytesForCurrentThread() - mockBefore;
            m_Handler.panel = m_RuntimePanel;

            Assert.GreaterOrEqual(moves, 24);
            Assert.GreaterOrEqual(submits, 24);
            Assert.LessOrEqual(handlerAlloc, baseAlloc, "PanelEventHandler must add 0 B GC overhead beyond UIElements core dispatch.");
            Assert.AreEqual(0L, mockAlloc, "PanelEventHandler steady-state event creation/pooling/forwarding must allocate 0 B.");
        }

        private sealed class ZeroAllocMockPanel : IPanel
        {
            private readonly VisualElement m_Root = new VisualElement();
            public VisualElement visualTree => m_Root;
            public EventDispatcher dispatcher => null;
            public ContextType contextType => ContextType.Player;
            public FocusController focusController => null;
            public ContextualMenuManager contextualMenuManager => null;
            public bool isDirty => false;
            public float scaledPixelsPerPoint => 1f;
            public VisualElement Pick(Vector2 point) => m_Root;
            public VisualElement PickAll(Vector2 point, List<VisualElement> picked) => m_Root;
            public void Dispose() { }
        }
    }
}
#endif
