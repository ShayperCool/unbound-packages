// Clean-room Unbound TMP_Dropdown implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TMPro
{
    [RequireComponent(typeof(RectTransform))]
    public partial class TMP_Dropdown : Selectable, IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        protected internal partial class DropdownItem : MonoBehaviour, IPointerEnterHandler, ICancelHandler
        {
            [SerializeField] private TMP_Text m_Text;
            [SerializeField] private Image m_Image;
            [SerializeField] private RectTransform m_RectTransform;
            [SerializeField] private Toggle m_Toggle;

            public TMP_Text text { get => m_Text; set => m_Text = value; }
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
                var dd = GetComponentInParent<TMP_Dropdown>();
                if (dd != null) dd.Hide();
            }
        }

        [Serializable]
        public partial class OptionData
        {
            [SerializeField] private string m_Text;
            [SerializeField] private Sprite m_Image;
            [SerializeField] private Color m_Color = Color.white;

            public string text { get => m_Text; set => m_Text = value; }
            public Sprite image { get => m_Image; set => m_Image = value; }
            public Color color { get => m_Color; set => m_Color = value; }

            public OptionData() { }
            public OptionData(string text) { m_Text = text; }
            public OptionData(Sprite image) { m_Image = image; }
            public OptionData(string text, Sprite image, Color color) { m_Text = text; m_Image = image; m_Color = color; }
        }

        [Serializable]
        public partial class OptionDataList
        {
            [SerializeField] private List<OptionData> m_Options;
            public List<OptionData> options { get => m_Options; set => m_Options = value; }
            public OptionDataList() { m_Options = new List<OptionData>(); }
        }

        [Serializable]
        public partial class DropdownEvent : UnityEvent<int> { }

        [SerializeField] private RectTransform m_Template;
        [SerializeField] private TMP_Text m_CaptionText;
        [SerializeField] private Image m_CaptionImage;
        [SerializeField] private Graphic m_Placeholder;
        [SerializeField] private TMP_Text m_ItemText;
        [SerializeField] private Image m_ItemImage;
        [SerializeField] private int m_Value;
        [SerializeField] private bool m_MultiSelect;
        [SerializeField] private OptionDataList m_Options = new OptionDataList();
        [SerializeField] private DropdownEvent m_OnValueChanged = new DropdownEvent();
        [SerializeField] private float m_AlphaFadeSpeed = 0.15f;

        private GameObject m_DropdownObj;
        private GameObject m_BlockerObj;
        private readonly List<DropdownItem> m_ActiveItems = new List<DropdownItem>();
        private static readonly OptionData s_BlankOption = new OptionData();

        protected TMP_Dropdown() { }

        public RectTransform template { get => m_Template; set { m_Template = value; RefreshShownValue(); } }
        public TMP_Text captionText { get => m_CaptionText; set { m_CaptionText = value; RefreshShownValue(); } }
        public Image captionImage { get => m_CaptionImage; set { m_CaptionImage = value; RefreshShownValue(); } }
        public Graphic placeholder { get => m_Placeholder; set { m_Placeholder = value; RefreshShownValue(); } }
        public TMP_Text itemText { get => m_ItemText; set { m_ItemText = value; RefreshShownValue(); } }
        public Image itemImage { get => m_ItemImage; set { m_ItemImage = value; RefreshShownValue(); } }
        public DropdownEvent onValueChanged { get => m_OnValueChanged; set => m_OnValueChanged = value; }
        public float alphaFadeSpeed { get => m_AlphaFadeSpeed; set => m_AlphaFadeSpeed = value; }
        public bool MultiSelect { get => m_MultiSelect; set => m_MultiSelect = value; }
        public bool IsExpanded => m_DropdownObj != null;

        public List<OptionData> options
        {
            get
            {
                if (m_Options == null) m_Options = new OptionDataList();
                if (m_Options.options == null) m_Options.options = new List<OptionData>();
                return m_Options.options;
            }
            set
            {
                if (m_Options == null) m_Options = new OptionDataList();
                m_Options.options = value;
                RefreshShownValue();
            }
        }

        public int value
        {
            get => m_Value;
            set => ApplyIndex(value, true);
        }

        public void SetValueWithoutNotify(int input) => ApplyIndex(input, false);

        private void ApplyIndex(int input, bool notify)
        {
            if (options.Count == 0)
            {
                m_Value = 0;
                RefreshShownValue();
                return;
            }
            int next = m_MultiSelect ? input : Mathf.Clamp(input, 0, options.Count - 1);
            if (m_Value == next)
                return;
            m_Value = next;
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
            OptionData chosen = s_BlankOption;
            if (options.Count > 0)
            {
                int idx = Mathf.Clamp(m_Value, 0, options.Count - 1);
                chosen = options[idx] ?? s_BlankOption;
            }
            if (m_CaptionText != null)
                m_CaptionText.text = chosen.text ?? string.Empty;
            if (m_CaptionImage != null)
            {
                m_CaptionImage.sprite = chosen.image;
                m_CaptionImage.enabled = m_CaptionImage.sprite != null;
            }
            if (m_Placeholder != null)
                m_Placeholder.enabled = options.Count == 0;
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
            if (!IsActive() || !IsInteractable() || m_DropdownObj != null || m_Template == null)
                return;

            Canvas root = GetComponentInParent<Canvas>();
            if (root == null) return;
            root = root.rootCanvas;

            m_DropdownObj = CreateDropdownList(m_Template.gameObject);
            if (m_DropdownObj == null) return;
            m_DropdownObj.name = "Dropdown List";
            m_DropdownObj.SetActive(true);
            m_DropdownObj.transform.SetParent(m_Template.parent, false);

            var popupCanvas = m_DropdownObj.GetComponent<Canvas>() ?? m_DropdownObj.AddComponent<Canvas>();
            popupCanvas.overrideSorting = true;
            popupCanvas.sortingOrder = 30000;
            if (m_DropdownObj.GetComponent<GraphicRaycaster>() == null)
                m_DropdownObj.AddComponent<GraphicRaycaster>();

            var templateItem = m_DropdownObj.GetComponentInChildren<DropdownItem>(true);
            if (templateItem == null)
            {
                var itemToggle = m_DropdownObj.GetComponentInChildren<Toggle>(true);
                if (itemToggle != null)
                {
                    templateItem = itemToggle.gameObject.AddComponent<DropdownItem>();
                    templateItem.toggle = itemToggle;
                    templateItem.rectTransform = itemToggle.GetComponent<RectTransform>();
                    templateItem.text = m_ItemText != null ? itemToggle.GetComponentInChildren<TMP_Text>(true) : null;
                    templateItem.image = m_ItemImage != null ? itemToggle.GetComponentInChildren<Image>(true) : null;
                }
            }
            if (templateItem != null)
            {
                var content = templateItem.rectTransform != null ? templateItem.rectTransform.parent : templateItem.transform.parent;
                templateItem.gameObject.SetActive(true);
                m_ActiveItems.Clear();
                for (int i = 0; i < options.Count; i++)
                {
                    int idx = i;
                    var item = CreateItem(templateItem);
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
                    m_ActiveItems.Add(item);
                }
                templateItem.gameObject.SetActive(false);
            }

            m_BlockerObj = CreateBlocker(root);
            if (m_BlockerObj != null)
            {
                var blockerCanvas = m_BlockerObj.GetComponent<Canvas>() ?? m_BlockerObj.AddComponent<Canvas>();
                blockerCanvas.overrideSorting = true;
                blockerCanvas.sortingOrder = popupCanvas.sortingOrder - 1;
                if (m_BlockerObj.GetComponent<GraphicRaycaster>() == null)
                    m_BlockerObj.AddComponent<GraphicRaycaster>();
            }
        }

        protected virtual GameObject CreateBlocker(Canvas rootCanvas)
        {
            var go = new GameObject("Blocker");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(rootCanvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = Color.clear;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(Hide);
            return go;
        }

        protected virtual void DestroyBlocker(GameObject blocker)
        {
            if (blocker != null)
            {
                if (Application.isPlaying) Destroy(blocker);
                else DestroyImmediate(blocker);
            }
        }

        protected virtual GameObject CreateDropdownList(GameObject template) => Instantiate(template);
        protected virtual void DestroyDropdownList(GameObject dropdownList)
        {
            if (dropdownList != null)
            {
                if (Application.isPlaying) Destroy(dropdownList);
                else DestroyImmediate(dropdownList);
            }
        }

        protected virtual DropdownItem CreateItem(DropdownItem itemTemplate) => Instantiate(itemTemplate);
        protected virtual void DestroyItem(DropdownItem item) { }

        public void Hide()
        {
            if (m_DropdownObj != null)
            {
                for (int i = 0; i < m_ActiveItems.Count; i++)
                    DestroyItem(m_ActiveItems[i]);
                m_ActiveItems.Clear();
                DestroyDropdownList(m_DropdownObj);
                m_DropdownObj = null;
            }
            if (m_BlockerObj != null)
            {
                DestroyBlocker(m_BlockerObj);
                m_BlockerObj = null;
            }
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
