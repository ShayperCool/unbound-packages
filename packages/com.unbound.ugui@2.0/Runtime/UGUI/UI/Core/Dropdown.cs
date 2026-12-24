// Clean-room Unbound UGUI Dropdown implementation (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(RectTransform))]
    public partial class Dropdown : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        protected internal partial class DropdownItem : MonoBehaviour, IPointerEnterHandler, ICancelHandler
        {
            [SerializeField] private Text m_Text;
            [SerializeField] private Image m_Image;
            [SerializeField] private RectTransform m_RectTransform;
            [SerializeField] private Toggle m_Toggle;

            public Text text { get => m_Text; set => m_Text = value; }
            public Image image { get => m_Image; set => m_Image = value; }
            public RectTransform rectTransform { get => m_RectTransform; set => m_RectTransform = value; }
            public Toggle toggle { get => m_Toggle; set => m_Toggle = value; }

            public virtual void OnPointerEnter(PointerEventData eventData)
            {
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(gameObject);
            }

            public virtual void OnCancel(BaseEventData eventData)
            {
                var dropdown = GetComponentInParent<Dropdown>();
                if (dropdown != null)
                    dropdown.Hide();
            }
        }

        [Serializable]
        public partial class OptionData
        {
            [SerializeField] private string m_Text;
            [SerializeField] private Sprite m_Image;

            public string text { get => m_Text; set => m_Text = value; }
            public Sprite image { get => m_Image; set => m_Image = value; }

            public OptionData() { }
            public OptionData(string text) { this.text = text; }
            public OptionData(Sprite image) { this.image = image; }
            public OptionData(string text, Sprite image) { this.text = text; this.image = image; }
        }

        [Serializable]
        public partial class OptionDataList
        {
            [SerializeField] private List<OptionData> m_Options;

            public List<OptionData> options { get => m_Options; set => m_Options = value; }

            public OptionDataList()
            {
                m_Options = new List<OptionData>();
            }
        }

        [Serializable]
        public partial class DropdownEvent : UnityEvent<int> { }

        [SerializeField] private RectTransform m_Template;
        [SerializeField] private Text m_CaptionText;
        [SerializeField] private Image m_CaptionImage;
        [SerializeField] private Text m_ItemText;
        [SerializeField] private Image m_ItemImage;
        [SerializeField] private int m_Value;
        [SerializeField] private OptionDataList m_Options = new OptionDataList();
        [SerializeField] private DropdownEvent m_OnValueChanged = new DropdownEvent();
        [SerializeField] private float m_AlphaFadeSpeed = 0.15f;

        private GameObject m_DropdownList;
        private GameObject m_Blocker;
        private readonly List<DropdownItem> m_SpawnedItems = new List<DropdownItem>();
        private static readonly OptionData s_EmptyOption = new OptionData();

        protected Dropdown() { }

        public RectTransform template { get => m_Template; set { m_Template = value; RefreshShownValue(); } }
        public Text captionText { get => m_CaptionText; set { m_CaptionText = value; RefreshShownValue(); } }
        public Image captionImage { get => m_CaptionImage; set { m_CaptionImage = value; RefreshShownValue(); } }
        public Text itemText { get => m_ItemText; set { m_ItemText = value; RefreshShownValue(); } }
        public Image itemImage { get => m_ItemImage; set { m_ItemImage = value; RefreshShownValue(); } }
        public DropdownEvent onValueChanged { get => m_OnValueChanged; set => m_OnValueChanged = value; }
        public float alphaFadeSpeed { get => m_AlphaFadeSpeed; set => m_AlphaFadeSpeed = value; }

        public List<OptionData> options
        {
            get => m_Options.options;
            set { m_Options.options = value; RefreshShownValue(); }
        }

        public int value
        {
            get => m_Value;
            set => ApplyValue(value, true);
        }

        public void SetValueWithoutNotify(int input)
        {
            ApplyValue(input, false);
        }

        private void ApplyValue(int input, bool notify)
        {
            if (options == null || options.Count == 0)
            {
                m_Value = 0;
                RefreshShownValue();
                return;
            }

            int clamped = Mathf.Clamp(input, 0, options.Count - 1);
            if (m_Value == clamped)
                return;

            m_Value = clamped;
            RefreshShownValue();
            if (notify)
                m_OnValueChanged?.Invoke(m_Value);
        }

        protected override void Awake()
        {
            base.Awake();
            if (m_CaptionImage != null)
                m_CaptionImage.enabled = (m_CaptionImage.sprite != null);
            if (m_Template != null)
                m_Template.gameObject.SetActive(false);
        }

        protected override void Start()
        {
            base.Start();
            RefreshShownValue();
        }

        protected override void OnDisable()
        {
            Hide();
            base.OnDisable();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (IsActive())
                RefreshShownValue();
        }

        public void RefreshShownValue()
        {
            OptionData data = s_EmptyOption;
            if (options != null && options.Count > 0)
                data = options[Mathf.Clamp(m_Value, 0, options.Count - 1)] ?? s_EmptyOption;

            if (m_CaptionText != null)
                m_CaptionText.text = data.text ?? string.Empty;

            if (m_CaptionImage != null)
            {
                m_CaptionImage.sprite = data.image;
                m_CaptionImage.enabled = (m_CaptionImage.sprite != null);
            }
        }

        public void AddOptions(List<OptionData> options)
        {
            if (options == null) return;
            this.options.AddRange(options);
            RefreshShownValue();
        }

        public void AddOptions(List<string> options)
        {
            if (options == null) return;
            for (int i = 0; i < options.Count; i++)
                this.options.Add(new OptionData(options[i]));
            RefreshShownValue();
        }

        public void AddOptions(List<Sprite> options)
        {
            if (options == null) return;
            for (int i = 0; i < options.Count; i++)
                this.options.Add(new OptionData(options[i]));
            RefreshShownValue();
        }

        public void ClearOptions()
        {
            options.Clear();
            m_Value = 0;
            RefreshShownValue();
        }

        public virtual void OnPointerClick(PointerEventData eventData) => Show();
        public virtual void OnSubmit(BaseEventData eventData) => Show();
        public virtual void OnCancel(BaseEventData eventData) => Hide();

        public void Show()
        {
            if (!IsActive() || !IsInteractable() || m_DropdownList != null || m_Template == null)
                return;

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;
            rootCanvas = rootCanvas.rootCanvas;

            m_DropdownList = CreateDropdownList(m_Template.gameObject);
            if (m_DropdownList == null) return;
            m_DropdownList.name = "Dropdown List";
            m_DropdownList.SetActive(true);
            m_DropdownList.transform.SetParent(m_Template.parent, false);

            var popupCanvas = m_DropdownList.GetComponent<Canvas>() ?? m_DropdownList.AddComponent<Canvas>();
            popupCanvas.overrideSorting = true;
            popupCanvas.sortingOrder = 30000;
            if (m_DropdownList.GetComponent<GraphicRaycaster>() == null)
                m_DropdownList.AddComponent<GraphicRaycaster>();

            var itemTemplate = m_DropdownList.GetComponentInChildren<DropdownItem>(true);
            if (itemTemplate == null)
            {
                var itemToggle = m_DropdownList.GetComponentInChildren<Toggle>(true);
                if (itemToggle != null)
                {
                    itemTemplate = itemToggle.gameObject.AddComponent<DropdownItem>();
                    itemTemplate.toggle = itemToggle;
                    itemTemplate.rectTransform = itemToggle.GetComponent<RectTransform>();
                    itemTemplate.text = m_ItemText != null ? itemToggle.GetComponentInChildren<Text>(true) : null;
                    itemTemplate.image = m_ItemImage != null ? itemToggle.GetComponentInChildren<Image>(true) : null;
                }
            }
            if (itemTemplate != null)
            {
                var content = itemTemplate.rectTransform != null ? itemTemplate.rectTransform.parent : itemTemplate.transform.parent;
                itemTemplate.gameObject.SetActive(true);
                m_SpawnedItems.Clear();
                for (int i = 0; i < options.Count; i++)
                {
                    int idx = i;
                    var item = CreateItem(itemTemplate);
                    item.transform.SetParent(content, false);
                    item.gameObject.SetActive(true);
                    if (item.text != null) item.text.text = options[i].text;
                    if (item.image != null)
                    {
                        item.image.sprite = options[i].image;
                        item.image.enabled = item.image.sprite != null;
                    }
                    if (item.toggle != null)
                    {
                        item.toggle.SetIsOnWithoutNotify(idx == m_Value);
                        item.toggle.onValueChanged.AddListener(on => { if (on) { value = idx; Hide(); } });
                    }
                    m_SpawnedItems.Add(item);
                }
                itemTemplate.gameObject.SetActive(false);
            }

            m_Blocker = CreateBlocker(rootCanvas);
            if (m_Blocker != null)
            {
                var blockerCanvas = m_Blocker.GetComponent<Canvas>() ?? m_Blocker.AddComponent<Canvas>();
                blockerCanvas.overrideSorting = true;
                blockerCanvas.sortingOrder = popupCanvas.sortingOrder - 1;
                if (m_Blocker.GetComponent<GraphicRaycaster>() == null)
                    m_Blocker.AddComponent<GraphicRaycaster>();
            }
        }

        protected virtual GameObject CreateBlocker(Canvas rootCanvas)
        {
            var blocker = new GameObject("Blocker");
            var rt = blocker.AddComponent<RectTransform>();
            rt.SetParent(rootCanvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var img = blocker.AddComponent<Image>();
            img.color = Color.clear;
            var btn = blocker.AddComponent<Button>();
            btn.onClick.AddListener(Hide);
            return blocker;
        }

        protected virtual void DestroyBlocker(GameObject blocker)
        {
            Misc.Destroy(blocker);
        }

        protected virtual GameObject CreateDropdownList(GameObject template) => Instantiate(template);
        protected virtual void DestroyDropdownList(GameObject dropdownList) => Misc.Destroy(dropdownList);
        protected virtual DropdownItem CreateItem(DropdownItem itemTemplate) => Instantiate(itemTemplate);
        protected virtual void DestroyItem(DropdownItem item) { }

        public void Hide()
        {
            if (m_DropdownList != null)
            {
                for (int i = 0; i < m_SpawnedItems.Count; i++)
                    DestroyItem(m_SpawnedItems[i]);
                m_SpawnedItems.Clear();
                DestroyDropdownList(m_DropdownList);
                m_DropdownList = null;
            }
            if (m_Blocker != null)
            {
                DestroyBlocker(m_Blocker);
                m_Blocker = null;
            }
        }
    }
}
