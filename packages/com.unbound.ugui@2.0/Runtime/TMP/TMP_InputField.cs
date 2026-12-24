// Clean-room Unbound TMP_InputField implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TMPro
{
    public partial class TMP_InputField : Selectable,
        IUpdateSelectedHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, ISubmitHandler, ICancelHandler, ICanvasElement, ILayoutElement, IScrollHandler
    {
        public enum ContentType { Standard = 0, Autocorrected = 1, IntegerNumber = 2, DecimalNumber = 3, Alphanumeric = 4, Name = 5, EmailAddress = 6, Password = 7, Pin = 8, Custom = 9 }
        public enum InputType { Standard = 0, AutoCorrect = 1, Password = 2 }
        public enum CharacterValidation { None = 0, Digit = 1, Integer = 2, Decimal = 3, Alphanumeric = 4, Name = 5, Regex = 6, EmailAddress = 7, CustomValidator = 8 }
        public enum LineType { SingleLine = 0, MultiLineSubmit = 1, MultiLineNewline = 2 }
        protected enum EditState { Continue = 0, Finish = 1 }

        public delegate char OnValidateInput(string text, int charIndex, char addedChar);
        [Serializable] public partial class SubmitEvent : UnityEvent<string> { }
        [Serializable] public partial class OnChangeEvent : UnityEvent<string> { }
        [Serializable] public partial class SelectionEvent : UnityEvent<string> { }
        [Serializable] public partial class TextSelectionEvent : UnityEvent<string, int, int> { }
        [Serializable] public partial class TouchScreenKeyboardEvent : UnityEvent<TouchScreenKeyboard.Status> { }

        public bool isAlert;
        protected int m_CaretPosition;
        protected int m_CaretSelectPosition;
        protected bool m_CaretVisible;
        protected UIVertex[] m_CursorVerts;
        [SerializeField] protected TMP_FontAsset m_GlobalFontAsset;
        [SerializeField] protected TMP_InputValidator m_InputValidator;
        [SerializeField] protected int m_LineLimit;
        protected Mesh m_Mesh;
        [SerializeField] protected bool m_OnFocusSelectAll = true;
        [SerializeField] protected Graphic m_Placeholder;
        protected RectTransform m_RectTransform;
        [SerializeField] protected bool m_ResetOnDeActivation = true;
        [SerializeField] protected float m_ScrollSensitivity = 1f;
        protected TouchScreenKeyboard m_SoftKeyboard;
        protected int m_StringPosition;
        protected int m_StringSelectPosition;
        [SerializeField] protected string m_Text = string.Empty;
        [SerializeField] protected TMP_Text m_TextComponent;
        protected RectMask2D m_TextComponentRectMask;
        protected RectTransform m_TextComponentRectTransform;
        [SerializeField] protected RectTransform m_TextViewport;
        protected RectMask2D m_TextViewportRectMask;
        [SerializeField] protected Scrollbar m_VerticalScrollbar;
        [SerializeField] protected TMP_ScrollbarEventHandler m_VerticalScrollbarEventHandler;
        [SerializeField] protected bool m_isRichTextEditingAllowed;
        protected bool m_isSelectAll;

        [SerializeField] private LayoutGroup m_LayoutGroup;
        [SerializeField] private ContentType m_ContentType = ContentType.Standard;
        [SerializeField] private InputType m_InputType = InputType.Standard;
        [SerializeField] private char m_AsteriskChar = '*';
        [SerializeField] private TouchScreenKeyboardType m_KeyboardType = TouchScreenKeyboardType.Default;
        [SerializeField] private LineType m_LineType = LineType.SingleLine;
        [SerializeField] private bool m_HideMobileInput;
        [SerializeField] private bool m_HideSoftKeyboard;
        [SerializeField] private CharacterValidation m_CharacterValidation = CharacterValidation.None;
        [SerializeField] private string m_RegexValue = string.Empty;
        [SerializeField] private float m_GlobalPointSize = 14f;
        [SerializeField] private int m_CharacterLimit;
        [SerializeField] private SubmitEvent m_OnEndEdit = new SubmitEvent();
        [SerializeField] private SubmitEvent m_OnSubmit = new SubmitEvent();
        [SerializeField] private SelectionEvent m_OnSelect = new SelectionEvent();
        [SerializeField] private SelectionEvent m_OnDeselect = new SelectionEvent();
        [SerializeField] private TextSelectionEvent m_OnTextSelection = new TextSelectionEvent();
        [SerializeField] private TextSelectionEvent m_OnEndTextSelection = new TextSelectionEvent();
        [SerializeField] private OnChangeEvent m_OnValueChanged = new OnChangeEvent();
        [SerializeField] private TouchScreenKeyboardEvent m_OnTouchScreenKeyboardStatusChanged = new TouchScreenKeyboardEvent();
        [SerializeField] private Color m_CaretColor = new Color(50f / 255f, 50f / 255f, 50f / 255f, 1f);
        [SerializeField] private bool m_CustomCaretColor;
        [SerializeField] private Color m_SelectionColor = new Color(168f / 255f, 206f / 255f, 255f / 255f, 192f / 255f);
        [SerializeField] private float m_CaretBlinkRate = 0.85f;
        [SerializeField] private int m_CaretWidth = 1;
        [SerializeField] private bool m_ReadOnly;
        [SerializeField] private bool m_RichText = true;
        [SerializeField] private bool m_KeepTextSelectionVisible;
        [SerializeField] private bool m_RestoreOriginalTextOnEscape = true;
        [SerializeField] private bool m_ShouldActivateOnSelect = true;

        private OnValidateInput m_OnValidateInput;
        private bool m_Focused;
        private bool m_Canceled;
        private string m_SavedText = string.Empty;
        private readonly Event m_TempEvent = new Event();

        protected TMP_InputField() { }

        public char asteriskChar { get => m_AsteriskChar; set { m_AsteriskChar = value; UpdateLabel(); } }
        public float caretBlinkRate { get => m_CaretBlinkRate; set => m_CaretBlinkRate = value; }
        public Color caretColor { get => m_CustomCaretColor ? m_CaretColor : (m_TextComponent != null ? m_TextComponent.color : Color.black); set => m_CaretColor = value; }
        public int caretPosition { get => m_CaretSelectPosition; set { selectionAnchorPosition = value; selectionFocusPosition = value; } }
        protected int caretPositionInternal { get => m_CaretPosition; set { m_CaretPosition = value; ClampCaretPos(ref m_CaretPosition); } }
        protected int caretSelectPositionInternal { get => m_CaretSelectPosition; set { m_CaretSelectPosition = value; ClampCaretPos(ref m_CaretSelectPosition); } }
        public int caretWidth { get => m_CaretWidth; set => m_CaretWidth = value; }
        public int characterLimit { get => m_CharacterLimit; set => m_CharacterLimit = Mathf.Max(0, value); }
        public CharacterValidation characterValidation { get => m_CharacterValidation; set { m_CharacterValidation = value; m_ContentType = ContentType.Custom; } }
        public ContentType contentType { get => m_ContentType; set { m_ContentType = value; SyncContentPreset(); } }
        public bool customCaretColor { get => m_CustomCaretColor; set => m_CustomCaretColor = value; }
        public TMP_FontAsset fontAsset { get => m_GlobalFontAsset; set { m_GlobalFontAsset = value; SetGlobalFontAsset(value); } }
        public InputType inputType { get => m_InputType; set { m_InputType = value; m_ContentType = ContentType.Custom; } }
        public TMP_InputValidator inputValidator { get => m_InputValidator; set { m_InputValidator = value; m_CharacterValidation = CharacterValidation.CustomValidator; } }
        public bool isFocused => m_Focused;
        public bool isRichTextEditingAllowed { get => m_isRichTextEditingAllowed; set => m_isRichTextEditingAllowed = value; }
        public bool keepTextSelectionVisible { get => m_KeepTextSelectionVisible; set => m_KeepTextSelectionVisible = value; }
        public TouchScreenKeyboardType keyboardType { get => m_KeyboardType; set { m_KeyboardType = value; m_ContentType = ContentType.Custom; } }
        public int lineLimit { get => m_LineLimit; set => m_LineLimit = Mathf.Max(0, value); }
        public LineType lineType { get => m_LineType; set { m_LineType = value; if (value != LineType.SingleLine) m_ContentType = ContentType.Custom; } }
        protected Mesh mesh => m_Mesh ?? (m_Mesh = new Mesh());
        public bool multiLine => m_LineType == LineType.MultiLineNewline || m_LineType == LineType.MultiLineSubmit;
        public SelectionEvent onDeselect { get => m_OnDeselect; set => m_OnDeselect = value; }
        public SubmitEvent onEndEdit { get => m_OnEndEdit; set => m_OnEndEdit = value; }
        public TextSelectionEvent onEndTextSelection { get => m_OnEndTextSelection; set => m_OnEndTextSelection = value; }
        public bool onFocusSelectAll { get => m_OnFocusSelectAll; set => m_OnFocusSelectAll = value; }
        public SelectionEvent onSelect { get => m_OnSelect; set => m_OnSelect = value; }
        public SubmitEvent onSubmit { get => m_OnSubmit; set => m_OnSubmit = value; }
        public TextSelectionEvent onTextSelection { get => m_OnTextSelection; set => m_OnTextSelection = value; }
        public TouchScreenKeyboardEvent onTouchScreenKeyboardStatusChanged { get => m_OnTouchScreenKeyboardStatusChanged; set => m_OnTouchScreenKeyboardStatusChanged = value; }
        public OnValidateInput onValidateInput { get => m_OnValidateInput; set => m_OnValidateInput = value; }
        public OnChangeEvent onValueChanged { get => m_OnValueChanged; set => m_OnValueChanged = value; }
        public Graphic placeholder { get => m_Placeholder; set { m_Placeholder = value; UpdateLabel(); } }
        public float pointSize { get => m_GlobalPointSize; set { m_GlobalPointSize = value; SetGlobalPointSize(value); } }
        public bool readOnly { get => m_ReadOnly; set => m_ReadOnly = value; }
        public bool resetOnDeActivation { get => m_ResetOnDeActivation; set => m_ResetOnDeActivation = value; }
        public bool restoreOriginalTextOnEscape { get => m_RestoreOriginalTextOnEscape; set => m_RestoreOriginalTextOnEscape = value; }
        public bool richText { get => m_RichText; set { m_RichText = value; if (m_TextComponent != null) m_TextComponent.richText = value; } }
        public float scrollSensitivity { get => m_ScrollSensitivity; set => m_ScrollSensitivity = value; }
        public int selectionAnchorPosition { get => m_CaretPosition; set { m_CaretPosition = value; ClampCaretPos(ref m_CaretPosition); } }
        public Color selectionColor { get => m_SelectionColor; set => m_SelectionColor = value; }
        public int selectionFocusPosition { get => m_CaretSelectPosition; set { m_CaretSelectPosition = value; ClampCaretPos(ref m_CaretSelectPosition); } }
        public int selectionStringAnchorPosition { get => m_StringPosition; set { m_StringPosition = value; ClampStringPos(ref m_StringPosition); } }
        public int selectionStringFocusPosition { get => m_StringSelectPosition; set { m_StringSelectPosition = value; ClampStringPos(ref m_StringSelectPosition); } }
        public virtual bool shouldActivateOnSelect { get => m_ShouldActivateOnSelect; set => m_ShouldActivateOnSelect = value; }
        public bool shouldHideMobileInput { get => m_HideMobileInput; set => m_HideMobileInput = value; }
        public bool shouldHideSoftKeyboard { get => m_HideSoftKeyboard; set => m_HideSoftKeyboard = value; }
        public int stringPosition { get => m_StringSelectPosition; set { selectionStringAnchorPosition = value; selectionStringFocusPosition = value; } }
        protected int stringPositionInternal { get => m_StringPosition; set { m_StringPosition = value; ClampStringPos(ref m_StringPosition); } }
        protected int stringSelectPositionInternal { get => m_StringSelectPosition; set { m_StringSelectPosition = value; ClampStringPos(ref m_StringSelectPosition); } }
        public TMP_Text textComponent { get => m_TextComponent; set { m_TextComponent = value; UpdateLabel(); } }
        public RectTransform textViewport { get => m_TextViewport; set => m_TextViewport = value; }
        public TouchScreenKeyboard touchScreenKeyboard => m_SoftKeyboard;
        public Scrollbar verticalScrollbar { get => m_VerticalScrollbar; set => m_VerticalScrollbar = value; }
        public bool wasCanceled => m_Canceled;

        public string text
        {
            get => m_Text;
            set => ApplyText(value, true);
        }

        public void SetTextWithoutNotify(string input)
        {
            ApplyText(input, !Application.isPlaying);
        }

        private void ApplyText(string raw, bool notify)
        {
            string cleaned = StripNullChars(raw ?? string.Empty);
            if (cleaned == m_Text)
                return;

            m_Text = cleaned;
            ClampStringPos(ref m_StringPosition);
            ClampStringPos(ref m_StringSelectPosition);
            ClampCaretPos(ref m_CaretPosition);
            ClampCaretPos(ref m_CaretSelectPosition);
            UpdateLabel();
            if (notify)
                m_OnValueChanged?.Invoke(m_Text);
        }

        private static string StripNullChars(string s)
        {
            if (s.IndexOf('\0') < 0)
                return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
                if (s[i] != '\0') sb.Append(s[i]);
            return sb.ToString();
        }

        private void SyncContentPreset()
        {
            switch (m_ContentType)
            {
                case ContentType.Standard: m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.None; break;
                case ContentType.IntegerNumber: m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.Integer; break;
                case ContentType.DecimalNumber: m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.Decimal; break;
                case ContentType.Alphanumeric: m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.Alphanumeric; break;
                case ContentType.Name: m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.Name; break;
                case ContentType.EmailAddress: m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_CharacterValidation = CharacterValidation.EmailAddress; break;
                case ContentType.Password: m_LineType = LineType.SingleLine; m_InputType = InputType.Password; m_CharacterValidation = CharacterValidation.None; break;
                case ContentType.Pin: m_LineType = LineType.SingleLine; m_InputType = InputType.Password; m_CharacterValidation = CharacterValidation.Integer; break;
            }
        }

        protected void ClampStringPos(ref int pos)
        {
            int len = m_Text != null ? m_Text.Length : 0;
            if (pos < 0) pos = 0;
            else if (pos > len) pos = len;
        }

        protected void ClampCaretPos(ref int pos)
        {
            int len = m_Text != null ? m_Text.Length : 0;
            if (pos < 0) pos = 0;
            else if (pos > len) pos = len;
        }

        protected void UpdateLabel()
        {
            if (m_TextComponent != null)
            {
                string shown = m_Text ?? string.Empty;
                if (m_InputType == InputType.Password && shown.Length > 0)
                    shown = new string(m_AsteriskChar, shown.Length);
                m_TextComponent.text = shown;
            }
            if (m_Placeholder != null)
                m_Placeholder.enabled = string.IsNullOrEmpty(m_Text);
        }

        public void ForceLabelUpdate() => UpdateLabel();

        public void SetGlobalFontAsset(TMP_FontAsset fontAsset)
        {
            m_GlobalFontAsset = fontAsset;
            if (m_TextComponent != null && fontAsset != null) m_TextComponent.font = fontAsset;
            if (m_Placeholder is TMP_Text p && fontAsset != null) p.font = fontAsset;
        }

        public void SetGlobalPointSize(float pointSize)
        {
            m_GlobalPointSize = pointSize;
            if (m_TextComponent != null) m_TextComponent.fontSize = pointSize;
            if (m_Placeholder is TMP_Text p) p.fontSize = pointSize;
        }

        public void ActivateInputField()
        {
            if (!IsActive() || !IsInteractable()) return;
            m_Focused = true;
            m_Canceled = false;
            m_SavedText = m_Text;
            SendOnFocus();
            UpdateLabel();
        }

        public void DeactivateInputField(bool clearSelection = false)
        {
            if (!m_Focused) return;
            m_Focused = false;
            if (m_Canceled && m_RestoreOriginalTextOnEscape)
                text = m_SavedText;
            SendOnEndEdit();
            SendOnFocusLost();
            UpdateLabel();
        }

        public void ReleaseSelection() { m_StringPosition = m_StringSelectPosition; m_CaretPosition = m_CaretSelectPosition; }
        public void MoveTextStart(bool shift) { m_StringSelectPosition = 0; m_CaretSelectPosition = 0; if (!shift) { m_StringPosition = 0; m_CaretPosition = 0; } }
        public void MoveTextEnd(bool shift) { int l = m_Text.Length; m_StringSelectPosition = l; m_CaretSelectPosition = l; if (!shift) { m_StringPosition = l; m_CaretPosition = l; } }
        public void MoveToStartOfLine(bool shift, bool ctrl) => MoveTextStart(shift);
        public void MoveToEndOfLine(bool shift, bool ctrl) => MoveTextEnd(shift);
        protected void SelectAll() { m_StringPosition = 0; m_StringSelectPosition = m_Text.Length; m_CaretPosition = 0; m_CaretSelectPosition = m_Text.Length; }

        protected void SendOnEndEdit() => m_OnEndEdit?.Invoke(m_Text);
        protected void SendOnSubmit() => m_OnSubmit?.Invoke(m_Text);
        protected void SendOnFocus() => m_OnSelect?.Invoke(m_Text);
        protected void SendOnFocusLost() => m_OnDeselect?.Invoke(m_Text);
        protected void SendOnTextSelection() => m_OnTextSelection?.Invoke(m_Text, m_StringPosition, m_StringSelectPosition);
        protected void SendOnEndTextSelection() => m_OnEndTextSelection?.Invoke(m_Text, m_StringPosition, m_StringSelectPosition);
        protected void SendTouchScreenKeyboardStatusChanged() { }

        protected virtual bool IsValidChar(char c) => c != '\0' && c != '\x7f';

        protected char Validate(string currentText, int pos, char ch)
        {
            if (m_CharacterValidation == CharacterValidation.None || !enabled) return ch;
            if (m_CharacterValidation == CharacterValidation.CustomValidator && m_InputValidator != null)
            {
                string t = currentText;
                int p = pos;
                return m_InputValidator.Validate(ref t, ref p, ch);
            }
            switch (m_CharacterValidation)
            {
                case CharacterValidation.Digit: return (ch >= '0' && ch <= '9') ? ch : '\0';
                case CharacterValidation.Integer:
                    if (ch >= '0' && ch <= '9') return ch;
                    if (ch == '-' && pos == 0 && (currentText.Length == 0 || currentText[0] != '-')) return ch;
                    return '\0';
                case CharacterValidation.Decimal:
                    if (ch >= '0' && ch <= '9') return ch;
                    if (ch == '-' && pos == 0 && (currentText.Length == 0 || currentText[0] != '-')) return ch;
                    if (ch == '.' && currentText.IndexOf('.') < 0) return ch;
                    return '\0';
                case CharacterValidation.Alphanumeric:
                    return char.IsLetterOrDigit(ch) ? ch : '\0';
                case CharacterValidation.Name:
                    if (char.IsLetter(ch)) return (pos == 0 || currentText[pos - 1] == ' ') ? char.ToUpper(ch) : char.ToLower(ch);
                    return (ch == '\'' || ch == ' ') ? ch : '\0';
                case CharacterValidation.EmailAddress:
                    if (char.IsLetterOrDigit(ch)) return ch;
                    if (ch == '@' && currentText.IndexOf('@') < 0) return ch;
                    return (ch == '.' || ch == '_' || ch == '-' || ch == '+') ? ch : '\0';
            }
            return ch;
        }

        protected virtual void Append(string input)
        {
            if (m_ReadOnly || string.IsNullOrEmpty(input)) return;
            for (int i = 0; i < input.Length; i++) Append(input[i]);
        }

        protected virtual void Append(char input)
        {
            if (m_ReadOnly || !IsValidChar(input)) return;
            if (m_CharacterLimit > 0 && m_Text.Length >= m_CharacterLimit) return;
            ClampStringPos(ref m_StringPosition);

            if (m_CharacterValidation == CharacterValidation.CustomValidator && m_InputValidator != null)
            {
                string before = m_Text;
                int pos = m_StringPosition;
                char res = m_InputValidator.Validate(ref m_Text, ref pos, input);
                m_StringPosition = pos;
                ClampStringPos(ref m_StringPosition);
                m_StringSelectPosition = m_StringPosition;
                m_CaretPosition = m_StringPosition;
                m_CaretSelectPosition = m_StringPosition;
                if (m_Text != before || res != '\0')
                {
                    UpdateLabel();
                    m_OnValueChanged?.Invoke(m_Text);
                }
                return;
            }

            char valid = m_OnValidateInput != null ? m_OnValidateInput(m_Text, m_StringPosition, input) : Validate(m_Text, m_StringPosition, input);
            if (valid == '\0') return;
            m_Text = m_Text.Insert(m_StringPosition, valid.ToString());
            m_StringPosition++;
            m_StringSelectPosition = m_StringPosition;
            m_CaretPosition = m_StringPosition;
            m_CaretSelectPosition = m_StringPosition;
            UpdateLabel();
            m_OnValueChanged?.Invoke(m_Text);
        }

        protected EditState KeyPressed(Event evt)
        {
            if (evt == null) return EditState.Continue;
            if (evt.keyCode == KeyCode.Escape) { m_Canceled = true; return EditState.Finish; }
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                if (m_LineType != LineType.MultiLineNewline) { SendOnSubmit(); return EditState.Finish; }
                Append('\n');
                return EditState.Continue;
            }
            if (evt.keyCode == KeyCode.Backspace)
            {
                if (!m_ReadOnly && m_StringPosition > 0 && m_Text.Length > 0)
                {
                    m_Text = m_Text.Remove(m_StringPosition - 1, 1);
                    m_StringPosition--;
                    m_StringSelectPosition = m_StringPosition;
                    UpdateLabel();
                    m_OnValueChanged?.Invoke(m_Text);
                }
                return EditState.Continue;
            }
            if (evt.character != '\0' && !char.IsControl(evt.character))
                Append(evt.character);
            return EditState.Continue;
        }

        public void ProcessEvent(Event e) => KeyPressed(e);
        protected void OnFocus() { if (m_OnFocusSelectAll) SelectAll(); }
        public void OnControlClick() { }

        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { }
        public virtual void OnScroll(PointerEventData eventData) { }
        public override void OnPointerDown(PointerEventData eventData) { base.OnPointerDown(eventData); ActivateInputField(); }
        public virtual void OnPointerClick(PointerEventData eventData) { if (eventData != null && eventData.button == PointerEventData.InputButton.Left) ActivateInputField(); }
        public override void OnSelect(BaseEventData eventData) { base.OnSelect(eventData); if (m_ShouldActivateOnSelect) ActivateInputField(); }
        public override void OnDeselect(BaseEventData eventData) { DeactivateInputField(); base.OnDeselect(eventData); }
        public override void OnMove(AxisEventData eventData) { base.OnMove(eventData); }
        public virtual void OnSubmit(BaseEventData eventData) { if (!m_Focused) ActivateInputField(); else SendOnSubmit(); }
        public virtual void OnCancel(BaseEventData eventData) { m_Canceled = true; DeactivateInputField(); }
        public virtual void OnUpdateSelected(BaseEventData eventData)
        {
            if (!m_Focused) return;
            while (Event.PopEvent(m_TempEvent))
            {
                if (m_TempEvent.rawType == EventType.KeyDown)
                {
                    if (KeyPressed(m_TempEvent) == EditState.Finish)
                    {
                        DeactivateInputField();
                        break;
                    }
                }
            }
            eventData?.Use();
        }
        protected virtual void LateUpdate() { }
        protected override void OnEnable() { base.OnEnable(); UpdateLabel(); }
        protected override void OnDisable() { DeactivateInputField(); base.OnDisable(); }
        protected override void OnDestroy()
        {
            if (m_Mesh != null)
            {
                if (Application.isPlaying) Destroy(m_Mesh);
                else DestroyImmediate(m_Mesh);
                m_Mesh = null;
            }
            base.OnDestroy();
        }
        protected override void OnValidate() { base.OnValidate(); UpdateLabel(); }
        protected override void DoStateTransition(SelectionState state, bool instant) => base.DoStateTransition(state, instant);
        public virtual void Rebuild(CanvasUpdate update) { }
        public virtual void LayoutComplete() { }
        public virtual void GraphicUpdateComplete() { }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0f;
        public virtual float preferredWidth => m_TextComponent != null ? m_TextComponent.preferredWidth : 0f;
        public virtual float flexibleWidth => -1f;
        public virtual float minHeight => 0f;
        public virtual float preferredHeight => m_TextComponent != null ? m_TextComponent.preferredHeight : 0f;
        public virtual float flexibleHeight => -1f;
        public virtual int layoutPriority => 1;
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
