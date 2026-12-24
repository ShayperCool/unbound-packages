// Clean-room Unbound UGUI InputField (MIT License)
using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    public partial class InputField : Selectable,
        IUpdateSelectedHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, ISubmitHandler, ICanvasElement, ILayoutElement
    {
        public enum ContentType
        {
            Standard = 0,
            Autocorrected = 1,
            IntegerNumber = 2,
            DecimalNumber = 3,
            Alphanumeric = 4,
            Name = 5,
            EmailAddress = 6,
            Password = 7,
            Pin = 8,
            Custom = 9
        }

        public enum InputType
        {
            Standard = 0,
            AutoCorrect = 1,
            Password = 2
        }

        public enum CharacterValidation
        {
            None = 0,
            Integer = 1,
            Decimal = 2,
            Alphanumeric = 3,
            Name = 4,
            EmailAddress = 5
        }

        public enum LineType
        {
            SingleLine = 0,
            MultiLineSubmit = 1,
            MultiLineNewline = 2
        }

        public delegate char OnValidateInput(string text, int charIndex, char addedChar);

        [Serializable]
        public partial class SubmitEvent : UnityEvent<string> { }

        [Serializable]
        public partial class EndEditEvent : UnityEvent<string> { }

        [Serializable]
        public partial class OnChangeEvent : UnityEvent<string> { }

        protected enum EditState
        {
            Continue = 0,
            Finish = 1
        }

        protected TouchScreenKeyboard m_Keyboard;

        [SerializeField]
        [FormerlySerializedAs("text")]
        protected Text m_TextComponent;

        [SerializeField]
        protected Graphic m_Placeholder;

        [SerializeField] private ContentType m_ContentType = ContentType.Standard;
        [FormerlySerializedAs("inputType")] [SerializeField] private InputType m_InputType = InputType.Standard;
        [FormerlySerializedAs("asteriskChar")] [SerializeField] private char m_AsteriskChar = '*';
        [FormerlySerializedAs("keyboardType")] [SerializeField] private TouchScreenKeyboardType m_KeyboardType = TouchScreenKeyboardType.Default;
        [SerializeField] private LineType m_LineType = LineType.SingleLine;
        [FormerlySerializedAs("hideMobileInput")] [SerializeField] private bool m_HideMobileInput = false;
        [FormerlySerializedAs("validation")] [SerializeField] private CharacterValidation m_CharacterValidation = CharacterValidation.None;
        [FormerlySerializedAs("characterLimit")] [SerializeField] private int m_CharacterLimit = 0;

        [FormerlySerializedAs("onSubmit")]
        [FormerlySerializedAs("m_OnSubmit")]
        [FormerlySerializedAs("m_EndEdit")]
        [FormerlySerializedAs("m_OnEndEdit")]
        [SerializeField] private SubmitEvent m_OnSubmit = new SubmitEvent();

        [SerializeField] private EndEditEvent m_OnDidEndEdit = new EndEditEvent();

        [FormerlySerializedAs("onValueChange")]
        [FormerlySerializedAs("m_OnValueChange")]
        [SerializeField] private OnChangeEvent m_OnValueChanged = new OnChangeEvent();

        [SerializeField] private OnValidateInput m_OnValidateInput;
        [FormerlySerializedAs("selectionColor")] [SerializeField] private Color m_CaretColor = new Color(50f / 255f, 50f / 255f, 50f / 255f, 1f);
        [SerializeField] private bool m_CustomCaretColor = false;
        [SerializeField] private Color m_SelectionColor = new Color(168f / 255f, 206f / 255f, 255f / 255f, 192f / 255f);

        [SerializeField]
        [FormerlySerializedAs("mValue")]
        protected string m_Text = string.Empty;

        [Range(0f, 4f)] [SerializeField] private float m_CaretBlinkRate = 0.85f;
        [Range(1, 5)] [SerializeField] private int m_CaretWidth = 1;
        [SerializeField] private bool m_ReadOnly = false;
        [SerializeField] private bool m_ShouldActivateOnSelect = true;

        protected int m_CaretPosition = 0;
        protected int m_CaretSelectPosition = 0;
        protected float m_CaretBlinkStartTime = 0f;
        protected bool m_CaretVisible = false;
        protected int m_DrawStart = 0;
        protected int m_DrawEnd = 0;
        protected UIVertex[] m_CursorVerts;
        private TextGenerator m_InputTextCache;
        protected Mesh m_Mesh;
        private bool m_Focused = false;
        private bool m_Canceled = false;
        private string m_InitialText = string.Empty;
        private readonly Event m_TempEvent = new Event();

        protected InputField() { }

        protected Mesh mesh => m_Mesh ?? (m_Mesh = new Mesh());
        protected TextGenerator cachedInputTextGenerator => m_InputTextCache ?? (m_InputTextCache = new TextGenerator());
        protected int caretPositionInternal { get => m_CaretPosition; set { m_CaretPosition = value; ClampPos(ref m_CaretPosition); } }
        protected int caretSelectPositionInternal { get => m_CaretSelectPosition; set { m_CaretSelectPosition = value; ClampPos(ref m_CaretSelectPosition); } }
        public int caretSelectPosition { get => m_CaretSelectPosition; set { selectionFocusPosition = value; } }
        public TouchScreenKeyboard touchScreenKeyboard => m_Keyboard;
        public bool shouldHideMobileInput { get => m_HideMobileInput; set => m_HideMobileInput = value; }
        public virtual bool shouldActivateOnSelect { get => m_ShouldActivateOnSelect; set => m_ShouldActivateOnSelect = value; }
        public bool isFocused => m_Focused;
        public bool wasCanceled => m_Canceled;
        public float caretBlinkRate { get => m_CaretBlinkRate; set => m_CaretBlinkRate = value; }
        public int caretWidth { get => m_CaretWidth; set => m_CaretWidth = value; }
        public Text textComponent { get => m_TextComponent; set { m_TextComponent = value; UpdateLabel(); } }
        public Graphic placeholder { get => m_Placeholder; set { m_Placeholder = value; UpdateLabel(); } }
        public Color caretColor { get => m_CustomCaretColor ? m_CaretColor : (m_TextComponent != null ? m_TextComponent.color : Color.black); set { m_CaretColor = value; } }
        public bool customCaretColor { get => m_CustomCaretColor; set => m_CustomCaretColor = value; }
        public Color selectionColor { get => m_SelectionColor; set => m_SelectionColor = value; }
        public EndEditEvent onEndEdit { get => m_OnDidEndEdit; set => m_OnDidEndEdit = value; }
        public SubmitEvent onSubmit { get => m_OnSubmit; set => m_OnSubmit = value; }
        [Obsolete("onValueChange has been renamed to onValueChanged")]
        public OnChangeEvent onValueChange { get => m_OnValueChanged; set => m_OnValueChanged = value; }
        public OnChangeEvent onValueChanged { get => m_OnValueChanged; set => m_OnValueChanged = value; }
        public OnValidateInput onValidateInput { get => m_OnValidateInput; set => m_OnValidateInput = value; }
        public int characterLimit { get => m_CharacterLimit; set => m_CharacterLimit = Mathf.Max(0, value); }
        public bool readOnly { get => m_ReadOnly; set => m_ReadOnly = value; }
        public bool multiLine => m_LineType == LineType.MultiLineNewline || m_LineType == LineType.MultiLineSubmit;
        public char asteriskChar { get => m_AsteriskChar; set { m_AsteriskChar = value; UpdateLabel(); } }

        public ContentType contentType
        {
            get => m_ContentType;
            set
            {
                m_ContentType = value;
                SyncContentTypePreset();
            }
        }

        public LineType lineType
        {
            get => m_LineType;
            set { m_LineType = value; if (value != LineType.SingleLine) m_ContentType = ContentType.Custom; }
        }

        public InputType inputType
        {
            get => m_InputType;
            set { m_InputType = value; m_ContentType = ContentType.Custom; }
        }

        public TouchScreenKeyboardType keyboardType
        {
            get => m_KeyboardType;
            set { m_KeyboardType = value; m_ContentType = ContentType.Custom; }
        }

        public CharacterValidation characterValidation
        {
            get => m_CharacterValidation;
            set { m_CharacterValidation = value; m_ContentType = ContentType.Custom; }
        }

        public int caretPosition
        {
            get => m_CaretSelectPosition;
            set { selectionAnchorPosition = value; selectionFocusPosition = value; }
        }

        public int selectionAnchorPosition
        {
            get => m_CaretPosition;
            set { m_CaretPosition = value; ClampPos(ref m_CaretPosition); }
        }

        public int selectionFocusPosition
        {
            get => m_CaretSelectPosition;
            set { m_CaretSelectPosition = value; ClampPos(ref m_CaretSelectPosition); }
        }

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
            string incoming = raw ?? string.Empty;
            if (incoming == m_Text)
                return;

            string filtered = FilterString(incoming);
            if (filtered == m_Text)
                return;

            m_Text = filtered;
            ClampPos(ref m_CaretPosition);
            ClampPos(ref m_CaretSelectPosition);
            UpdateLabel();
            if (notify)
                m_OnValueChanged?.Invoke(m_Text);
        }

        private string FilterString(string source)
        {
            if (string.IsNullOrEmpty(source))
                return string.Empty;

            bool needsValidation = m_CharacterValidation != CharacterValidation.None || m_OnValidateInput != null;
            if (!needsValidation)
            {
                if (m_CharacterLimit > 0 && source.Length > m_CharacterLimit)
                    return source.Substring(0, m_CharacterLimit);
                return source;
            }

            var sb = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                if (m_CharacterLimit > 0 && sb.Length >= m_CharacterLimit)
                    break;
                char ch = source[i];
                if (m_OnValidateInput != null)
                    ch = m_OnValidateInput(sb.ToString(), sb.Length, ch);
                else
                    ch = Validate(sb.ToString(), sb.Length, ch);
                if (ch != '\0')
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private void SyncContentTypePreset()
        {
            switch (m_ContentType)
            {
                case ContentType.Standard:
                    m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.Default; m_CharacterValidation = CharacterValidation.None; break;
                case ContentType.Autocorrected:
                    m_InputType = InputType.AutoCorrect; m_KeyboardType = TouchScreenKeyboardType.Default; m_CharacterValidation = CharacterValidation.None; break;
                case ContentType.IntegerNumber:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.NumberPad; m_CharacterValidation = CharacterValidation.Integer; break;
                case ContentType.DecimalNumber:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.NumbersAndPunctuation; m_CharacterValidation = CharacterValidation.Decimal; break;
                case ContentType.Alphanumeric:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.ASCIICapable; m_CharacterValidation = CharacterValidation.Alphanumeric; break;
                case ContentType.Name:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.NamePhonePad; m_CharacterValidation = CharacterValidation.Name; break;
                case ContentType.EmailAddress:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Standard; m_KeyboardType = TouchScreenKeyboardType.EmailAddress; m_CharacterValidation = CharacterValidation.EmailAddress; break;
                case ContentType.Password:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Password; m_KeyboardType = TouchScreenKeyboardType.Default; m_CharacterValidation = CharacterValidation.None; break;
                case ContentType.Pin:
                    m_LineType = LineType.SingleLine; m_InputType = InputType.Password; m_KeyboardType = TouchScreenKeyboardType.NumberPad; m_CharacterValidation = CharacterValidation.Integer; break;
            }
        }

        protected char Validate(string currentText, int pos, char ch)
        {
            if (m_CharacterValidation == CharacterValidation.None || !enabled)
                return ch;

            switch (m_CharacterValidation)
            {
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
                    if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) return ch;
                    return '\0';

                case CharacterValidation.Name:
                    if (char.IsLetter(ch))
                    {
                        bool startOfWord = pos == 0 || (pos > 0 && currentText[pos - 1] == ' ');
                        return startOfWord ? char.ToUpper(ch) : char.ToLower(ch);
                    }
                    if (ch == '\'' || ch == ' ')
                        return ch;
                    return '\0';

                case CharacterValidation.EmailAddress:
                    if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) return ch;
                    if (ch == '@' && currentText.IndexOf('@') < 0) return ch;
                    if (ch == '.' || ch == '_' || ch == '-' || ch == '+') return ch;
                    return '\0';
            }
            return '\0';
        }

        protected void ClampPos(ref int pos)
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

        public void MoveTextEnd(bool shift)
        {
            int len = m_Text != null ? m_Text.Length : 0;
            m_CaretSelectPosition = len;
            if (!shift) m_CaretPosition = len;
        }

        public void MoveTextStart(bool shift)
        {
            m_CaretSelectPosition = 0;
            if (!shift) m_CaretPosition = 0;
        }

        protected void SelectAll()
        {
            m_CaretPosition = 0;
            m_CaretSelectPosition = m_Text != null ? m_Text.Length : 0;
        }

        public void ActivateInputField()
        {
            if (m_TextComponent == null || !IsActive() || !IsInteractable())
                return;
            m_Focused = true;
            m_Canceled = false;
            m_InitialText = m_Text;
            UpdateLabel();
        }

        public void DeactivateInputField()
        {
            if (!m_Focused) return;
            m_Focused = false;
            if (m_Canceled)
                text = m_InitialText;
            SendOnEndEdit();
            UpdateLabel();
        }

        protected void SendOnEndEdit() => m_OnDidEndEdit?.Invoke(m_Text);
        protected void SendOnSubmit() => m_OnSubmit?.Invoke(m_Text);

        protected virtual void Append(string input)
        {
            if (m_ReadOnly || string.IsNullOrEmpty(input)) return;
            for (int i = 0; i < input.Length; i++)
                Append(input[i]);
        }

        protected virtual void Append(char input)
        {
            if (m_ReadOnly) return;
            if (m_CharacterLimit > 0 && m_Text.Length >= m_CharacterLimit) return;
            char validated = m_OnValidateInput != null ? m_OnValidateInput(m_Text, m_CaretPosition, input) : Validate(m_Text, m_CaretPosition, input);
            if (validated == '\0') return;
            ClampPos(ref m_CaretPosition);
            m_Text = m_Text.Insert(m_CaretPosition, validated.ToString());
            m_CaretPosition++;
            m_CaretSelectPosition = m_CaretPosition;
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
                if (!m_ReadOnly && m_CaretPosition > 0 && m_Text.Length > 0)
                {
                    m_Text = m_Text.Remove(m_CaretPosition - 1, 1);
                    m_CaretPosition--;
                    m_CaretSelectPosition = m_CaretPosition;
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

        protected void OnFocus() => SelectAll();

        protected int GetCharacterIndexFromPosition(Vector2 pos) => m_Text != null ? m_Text.Length : 0;

        public Vector2 ScreenToLocal(Vector2 screen)
        {
            if (m_TextComponent == null) return screen;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_TextComponent.rectTransform, screen, null, out Vector2 local);
            return local;
        }

        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { }
        public override void OnPointerDown(PointerEventData eventData) { base.OnPointerDown(eventData); ActivateInputField(); }
        public virtual void OnPointerClick(PointerEventData eventData) { if (eventData != null && eventData.button == PointerEventData.InputButton.Left) ActivateInputField(); }
        public override void OnSelect(BaseEventData eventData) { base.OnSelect(eventData); if (m_ShouldActivateOnSelect) ActivateInputField(); }
        public override void OnDeselect(BaseEventData eventData) { DeactivateInputField(); base.OnDeselect(eventData); }
        public virtual void OnSubmit(BaseEventData eventData) { if (!m_Focused) ActivateInputField(); else SendOnSubmit(); }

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
        protected override void OnDestroy() { if (m_Mesh != null) Misc.Destroy(m_Mesh); m_Mesh = null; base.OnDestroy(); }
        protected override void OnValidate() { base.OnValidate(); UpdateLabel(); }
        protected override void DoStateTransition(SelectionState state, bool instant) { base.DoStateTransition(state, instant); }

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
