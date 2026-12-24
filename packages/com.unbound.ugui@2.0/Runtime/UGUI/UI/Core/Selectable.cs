// Clean-room Unbound UGUI Selectable (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [SelectionBase]
    [DisallowMultipleComponent]
    public partial class Selectable : UIBehaviour,
        IMoveHandler, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        protected static Selectable[] s_Selectables = new Selectable[10];
        protected static int s_SelectableCount = 0;

        private bool m_EnableCalled = false;

        [FormerlySerializedAs("navigation")]
        [SerializeField] private Navigation m_Navigation = Navigation.defaultNavigation;

        [FormerlySerializedAs("transition")]
        [SerializeField] private Transition m_Transition = Transition.ColorTint;

        [FormerlySerializedAs("colors")]
        [SerializeField] private ColorBlock m_Colors = ColorBlock.defaultColorBlock;

        [FormerlySerializedAs("spriteState")]
        [SerializeField] private SpriteState m_SpriteState;

        [FormerlySerializedAs("animationTriggers")]
        [SerializeField] private AnimationTriggers m_AnimationTriggers = new AnimationTriggers();

        [SerializeField] private bool m_Interactable = true;

        [FormerlySerializedAs("highlightGraphic")]
        [FormerlySerializedAs("m_HighlightGraphic")]
        [SerializeField] private Graphic m_TargetGraphic;

        private bool m_GroupsAllowInteraction = true;
        protected int m_CurrentIndex = -1;

        private bool m_IsPointerInside;
        private bool m_IsPointerDown;
        private bool m_HasSelection;

        private readonly List<CanvasGroup> m_CanvasGroupCache = new List<CanvasGroup>();

        public enum Transition
        {
            None = 0,
            ColorTint = 1,
            SpriteSwap = 2,
            Animation = 3
        }

        protected enum SelectionState
        {
            Normal = 0,
            Highlighted = 1,
            Pressed = 2,
            Selected = 3,
            Disabled = 4
        }

        protected Selectable() { }

        public static Selectable[] allSelectablesArray
        {
            get
            {
                var temp = new Selectable[s_SelectableCount];
                Array.Copy(s_Selectables, temp, s_SelectableCount);
                return temp;
            }
        }

        public static int allSelectableCount => s_SelectableCount;

        [Obsolete("Replaced with allSelectablesArray to have better performance when disabling a element", false)]
        public static List<Selectable> allSelectables => new List<Selectable>(allSelectablesArray);

        public static int AllSelectablesNoAlloc(Selectable[] selectables)
        {
            int copyCount = selectables.Length < s_SelectableCount ? selectables.Length : s_SelectableCount;
            Array.Copy(s_Selectables, selectables, copyCount);
            return copyCount;
        }

        public Navigation navigation { get => m_Navigation; set { if (SetPropertyUtility.SetStruct(ref m_Navigation, value)) OnSetProperty(); } }
        public Transition transition { get => m_Transition; set { if (SetPropertyUtility.SetStruct(ref m_Transition, value)) OnSetProperty(); } }
        public ColorBlock colors { get => m_Colors; set { if (SetPropertyUtility.SetStruct(ref m_Colors, value)) OnSetProperty(); } }
        public SpriteState spriteState { get => m_SpriteState; set { if (SetPropertyUtility.SetStruct(ref m_SpriteState, value)) OnSetProperty(); } }
        public AnimationTriggers animationTriggers { get => m_AnimationTriggers; set { if (SetPropertyUtility.SetClass(ref m_AnimationTriggers, value)) OnSetProperty(); } }
        public Graphic targetGraphic { get => m_TargetGraphic; set { if (SetPropertyUtility.SetClass(ref m_TargetGraphic, value)) OnSetProperty(); } }

        public bool interactable
        {
            get => m_Interactable;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_Interactable, value))
                {
                    if (!m_Interactable && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                        EventSystem.current.SetSelectedGameObject(null);
                    OnSetProperty();
                }
            }
        }

        private bool isPointerInside { get => m_IsPointerInside; set => m_IsPointerInside = value; }
        private bool isPointerDown { get => m_IsPointerDown; set => m_IsPointerDown = value; }
        private bool hasSelection { get => m_HasSelection; set => m_HasSelection = value; }

        public Image image
        {
            get => m_TargetGraphic as Image;
            set => m_TargetGraphic = value;
        }

#if PACKAGE_ANIMATION || !UNBOUND_ASMDEF_VERSION_DEFINES_ACTIVE
        public Animator animator => GetComponent<Animator>();
#endif

        protected override void Awake()
        {
            if (m_TargetGraphic == null)
                m_TargetGraphic = GetComponent<Graphic>();
        }

        protected override void OnCanvasGroupChanged()
        {
            bool parentGroupAllowsInteraction = ParentGroupAllowsInteraction();
            if (parentGroupAllowsInteraction != m_GroupsAllowInteraction)
            {
                m_GroupsAllowInteraction = parentGroupAllowsInteraction;
                OnSetProperty();
            }
        }

        private bool ParentGroupAllowsInteraction()
        {
            Transform t = transform;
            while (t != null)
            {
                t.GetComponents(m_CanvasGroupCache);
                for (int i = 0; i < m_CanvasGroupCache.Count; i++)
                {
                    var cg = m_CanvasGroupCache[i];
                    if (cg.enabled && !cg.interactable)
                        return false;
                    if (cg.ignoreParentGroups)
                        return true;
                }
                t = t.parent;
            }
            return true;
        }

        public virtual bool IsInteractable()
        {
            return m_GroupsAllowInteraction && m_Interactable;
        }

        protected override void OnDidApplyAnimationProperties() => OnSetProperty();

        protected override void OnEnable()
        {
            if (m_EnableCalled)
                return;
            base.OnEnable();

            if (s_SelectableCount == s_Selectables.Length)
            {
                var temp = new Selectable[s_Selectables.Length * 2];
                Array.Copy(s_Selectables, temp, s_Selectables.Length);
                s_Selectables = temp;
            }

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                hasSelection = true;

            m_CurrentIndex = s_SelectableCount;
            s_Selectables[m_CurrentIndex] = this;
            s_SelectableCount++;

            isPointerDown = false;
            m_GroupsAllowInteraction = ParentGroupAllowsInteraction();
            DoStateTransition(currentSelectionState, true);
            m_EnableCalled = true;
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            OnCanvasGroupChanged();
        }

        private void OnSetProperty()
        {
            DoStateTransition(currentSelectionState, !Application.isPlaying);
        }

        protected override void OnDisable()
        {
            if (!m_EnableCalled)
                return;

            if (m_CurrentIndex >= 0 && m_CurrentIndex < s_SelectableCount)
            {
                s_SelectableCount--;
                s_Selectables[s_SelectableCount].m_CurrentIndex = m_CurrentIndex;
                s_Selectables[m_CurrentIndex] = s_Selectables[s_SelectableCount];
                s_Selectables[s_SelectableCount] = null;
                m_CurrentIndex = -1;
            }

            InstantClearState();
            base.OnDisable();
            m_EnableCalled = false;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_Colors.fadeDuration = Mathf.Max(m_Colors.fadeDuration, 0.0f);
            if (isActiveAndEnabled)
            {
                if (!interactable && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
                DoSpriteSwap(null);
                StartColorTween(Color.white, true);
                TriggerAnimation(m_AnimationTriggers.normalTrigger);
                InternalEvaluateAndTransitionToSelectionState(true);
            }
        }

        protected override void Reset()
        {
            m_TargetGraphic = GetComponent<Graphic>();
        }

        protected SelectionState currentSelectionState
        {
            get
            {
                if (!IsInteractable()) return SelectionState.Disabled;
                if (isPointerDown) return SelectionState.Pressed;
                if (hasSelection) return SelectionState.Selected;
                if (isPointerInside) return SelectionState.Highlighted;
                return SelectionState.Normal;
            }
        }

        protected virtual void InstantClearState()
        {
            string triggerName = m_AnimationTriggers.normalTrigger;
            isPointerInside = false;
            isPointerDown = false;
            hasSelection = false;

            switch (m_Transition)
            {
                case Transition.ColorTint:
                    StartColorTween(Color.white, true);
                    break;
                case Transition.SpriteSwap:
                    DoSpriteSwap(null);
                    break;
                case Transition.Animation:
                    TriggerAnimation(triggerName);
                    break;
            }
        }

        protected virtual void DoStateTransition(SelectionState state, bool instant)
        {
            if (!gameObject.activeInHierarchy)
                return;

            Color tintColor;
            Sprite transitionSprite;
            string triggerName;

            switch (state)
            {
                case SelectionState.Normal:
                    tintColor = m_Colors.normalColor;
                    transitionSprite = null;
                    triggerName = m_AnimationTriggers.normalTrigger;
                    break;
                case SelectionState.Highlighted:
                    tintColor = m_Colors.highlightedColor;
                    transitionSprite = m_SpriteState.highlightedSprite;
                    triggerName = m_AnimationTriggers.highlightedTrigger;
                    break;
                case SelectionState.Pressed:
                    tintColor = m_Colors.pressedColor;
                    transitionSprite = m_SpriteState.pressedSprite;
                    triggerName = m_AnimationTriggers.pressedTrigger;
                    break;
                case SelectionState.Selected:
                    tintColor = m_Colors.selectedColor;
                    transitionSprite = m_SpriteState.selectedSprite;
                    triggerName = m_AnimationTriggers.selectedTrigger;
                    break;
                case SelectionState.Disabled:
                    tintColor = m_Colors.disabledColor;
                    transitionSprite = m_SpriteState.disabledSprite;
                    triggerName = m_AnimationTriggers.disabledTrigger;
                    break;
                default:
                    tintColor = Color.black;
                    transitionSprite = null;
                    triggerName = string.Empty;
                    break;
            }

            switch (m_Transition)
            {
                case Transition.ColorTint:
                    StartColorTween(tintColor * m_Colors.colorMultiplier, instant);
                    break;
                case Transition.SpriteSwap:
                    DoSpriteSwap(transitionSprite);
                    break;
                case Transition.Animation:
                    TriggerAnimation(triggerName);
                    break;
            }
        }

        public Selectable FindSelectable(Vector3 dir)
        {
            dir = dir.normalized;
            Vector3 localDir = Quaternion.Inverse(transform.rotation) * dir;
            Vector3 pos = transform.TransformPoint(GetPointOnRectEdge(transform as RectTransform, localDir));
            float maxScore = Mathf.NegativeInfinity;
            float maxFurthestScore = Mathf.NegativeInfinity;
            float score = 0;

            bool wantsWrapAround = navigation.wrapAround && (m_Navigation.mode == Navigation.Mode.Vertical || m_Navigation.mode == Navigation.Mode.Horizontal);

            Selectable bestPick = null;
            Selectable bestFurthestPick = null;

            for (int i = 0; i < s_SelectableCount; ++i)
            {
                Selectable sel = s_Selectables[i];
                if (sel == this) continue;
                if (!sel.IsInteractable() || sel.navigation.mode == Navigation.Mode.None) continue;

                var selRect = sel.transform as RectTransform;
                Vector3 selCenter = selRect != null ? (Vector3)selRect.rect.center : Vector3.zero;
                Vector3 myVector = sel.transform.TransformPoint(selCenter) - pos;
                float dot = Vector3.Dot(dir, myVector);

                if (wantsWrapAround && dot < 0)
                {
                    score = -dot * myVector.sqrMagnitude;
                    if (score > maxFurthestScore)
                    {
                        maxFurthestScore = score;
                        bestFurthestPick = sel;
                    }
                    continue;
                }

                if (dot <= 0) continue;

                score = dot / myVector.sqrMagnitude;
                if (score > maxScore)
                {
                    maxScore = score;
                    bestPick = sel;
                }
            }

            if (wantsWrapAround && bestPick == null)
                return bestFurthestPick;
            return bestPick;
        }

        private static Vector3 GetPointOnRectEdge(RectTransform rect, Vector2 dir)
        {
            if (rect == null)
                return Vector3.zero;
            if (dir != Vector2.zero)
                dir /= Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            dir = rect.rect.center + Vector2.Scale(rect.rect.size, dir * 0.5f);
            return dir;
        }

        private void Navigate(AxisEventData eventData, Selectable sel)
        {
            if (sel != null && sel.IsActive())
                eventData.selectedObject = sel.gameObject;
        }

        public virtual Selectable FindSelectableOnLeft()
        {
            if (m_Navigation.mode == Navigation.Mode.Explicit) return m_Navigation.selectOnLeft;
            if ((m_Navigation.mode & Navigation.Mode.Horizontal) != 0) return FindSelectable(transform.rotation * Vector3.left);
            return null;
        }

        public virtual Selectable FindSelectableOnRight()
        {
            if (m_Navigation.mode == Navigation.Mode.Explicit) return m_Navigation.selectOnRight;
            if ((m_Navigation.mode & Navigation.Mode.Horizontal) != 0) return FindSelectable(transform.rotation * Vector3.right);
            return null;
        }

        public virtual Selectable FindSelectableOnUp()
        {
            if (m_Navigation.mode == Navigation.Mode.Explicit) return m_Navigation.selectOnUp;
            if ((m_Navigation.mode & Navigation.Mode.Vertical) != 0) return FindSelectable(transform.rotation * Vector3.up);
            return null;
        }

        public virtual Selectable FindSelectableOnDown()
        {
            if (m_Navigation.mode == Navigation.Mode.Explicit) return m_Navigation.selectOnDown;
            if ((m_Navigation.mode & Navigation.Mode.Vertical) != 0) return FindSelectable(transform.rotation * Vector3.down);
            return null;
        }

        public virtual void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Right: Navigate(eventData, FindSelectableOnRight()); break;
                case MoveDirection.Up: Navigate(eventData, FindSelectableOnUp()); break;
                case MoveDirection.Left: Navigate(eventData, FindSelectableOnLeft()); break;
                case MoveDirection.Down: Navigate(eventData, FindSelectableOnDown()); break;
            }
        }

        private void StartColorTween(Color targetColor, bool instant)
        {
            if (m_TargetGraphic == null) return;
            m_TargetGraphic.CrossFadeColor(targetColor, instant ? 0f : m_Colors.fadeDuration, true, true);
        }

        private void DoSpriteSwap(Sprite newSprite)
        {
            if (image == null) return;
            image.overrideSprite = newSprite;
        }

        private void TriggerAnimation(string triggername)
        {
#if PACKAGE_ANIMATION
            if (transition != Transition.Animation || animator == null || !animator.isActiveAndEnabled || !animator.hasBoundPlayables || string.IsNullOrEmpty(triggername))
                return;
            animator.ResetTrigger(m_AnimationTriggers.normalTrigger);
            animator.ResetTrigger(m_AnimationTriggers.highlightedTrigger);
            animator.ResetTrigger(m_AnimationTriggers.pressedTrigger);
            animator.ResetTrigger(m_AnimationTriggers.selectedTrigger);
            animator.ResetTrigger(m_AnimationTriggers.disabledTrigger);
            animator.SetTrigger(triggername);
#endif
        }

        protected bool IsHighlighted()
        {
            if (!IsActive() || !IsInteractable()) return false;
            return (isPointerInside && !isPointerDown && !hasSelection) || hasSelection;
        }

        protected bool IsPressed()
        {
            if (!IsActive() || !IsInteractable()) return false;
            return isPointerDown;
        }

        private void EvaluateAndTransitionToSelectionState()
        {
            if (!IsActive() || !IsInteractable()) return;
            DoStateTransition(currentSelectionState, false);
        }

        private void InternalEvaluateAndTransitionToSelectionState(bool instant)
        {
            DoStateTransition(currentSelectionState, instant);
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (IsInteractable() && navigation.mode != Navigation.Mode.None && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject, eventData);
            isPointerDown = true;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            isPointerDown = false;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            isPointerInside = true;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            isPointerInside = false;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void OnSelect(BaseEventData eventData)
        {
            hasSelection = true;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void OnDeselect(BaseEventData eventData)
        {
            hasSelection = false;
            EvaluateAndTransitionToSelectionState();
        }

        public virtual void Select()
        {
            if (EventSystem.current == null || EventSystem.current.alreadySelecting)
                return;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        internal static void ResetStaticsForDomainReload()
        {
            Array.Clear(s_Selectables, 0, s_Selectables.Length);
            s_SelectableCount = 0;
        }
    }
}
