// Clean-room Unbound UGUI DefaultControls factory (MIT License)
using System;
using UnityEngine;

namespace UnityEngine.UI
{
    public static partial class DefaultControls
    {
        public interface IFactoryControls
        {
            GameObject CreateGameObject(string name, params Type[] components);
        }

        public partial struct Resources
        {
            public Sprite standard;
            public Sprite background;
            public Sprite inputField;
            public Sprite knob;
            public Sprite checkmark;
            public Sprite dropdown;
            public Sprite mask;
        }

        private sealed class DefaultFactory : IFactoryControls
        {
            public static readonly IFactoryControls Instance = new DefaultFactory();
            public GameObject CreateGameObject(string name, params Type[] components) => new GameObject(name, components);
        }

        private static IFactoryControls s_Factory = DefaultFactory.Instance;

        public static IFactoryControls factory
        {
            get => s_Factory;
            set => s_Factory = value ?? DefaultFactory.Instance;
        }

        private static GameObject CreateRoot(string name, Vector2 size)
        {
            var go = s_Factory.CreateGameObject(name, typeof(RectTransform));
            go.GetComponent<RectTransform>().sizeDelta = size;
            return go;
        }

        private static GameObject CreateChild(string name, GameObject parent, params Type[] components)
        {
            var go = s_Factory.CreateGameObject(name, components);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        public static GameObject CreatePanel(Resources resources)
        {
            var go = CreateRoot("Panel", new Vector2(100f, 100f));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = resources.background;
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, 0.392f);
            return go;
        }

        public static GameObject CreateButton(Resources resources)
        {
            var root = CreateRoot("Button", new Vector2(160f, 30f));
            var img = root.AddComponent<Image>();
            img.sprite = resources.standard;
            img.type = Image.Type.Sliced;
            var btn = root.AddComponent<Button>();
            btn.targetGraphic = img;

            var lbl = CreateChild("Text (Legacy)", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var lrt = lbl.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.sizeDelta = Vector2.zero;
            var txt = lbl.GetComponent<Text>();
            txt.text = "Button";
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.2f, 0.2f, 0.2f, 1f);
            return root;
        }

        public static GameObject CreateText(Resources resources)
        {
            var go = CreateRoot("Text (Legacy)", new Vector2(160f, 30f));
            var txt = go.AddComponent<Text>();
            txt.text = "New Text";
            txt.color = new Color(0.2f, 0.2f, 0.2f, 1f);
            return go;
        }

        public static GameObject CreateImage(Resources resources)
        {
            var go = CreateRoot("Image", new Vector2(100f, 100f));
            go.AddComponent<Image>();
            return go;
        }

        public static GameObject CreateRawImage(Resources resources)
        {
            var go = CreateRoot("RawImage", new Vector2(100f, 100f));
            go.AddComponent<RawImage>();
            return go;
        }

        public static GameObject CreateSlider(Resources resources)
        {
            var root = CreateRoot("Slider", new Vector2(160f, 20f));
            var slider = root.AddComponent<Slider>();
            var bg = CreateChild("Background", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bg.GetComponent<Image>().sprite = resources.background;
            var fillArea = CreateChild("Fill Area", root, typeof(RectTransform));
            var fill = CreateChild("Fill", fillArea, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fill.GetComponent<Image>().sprite = resources.standard;
            var handleArea = CreateChild("Handle Slide Area", root, typeof(RectTransform));
            var handle = CreateChild("Handle", handleArea, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var handleImg = handle.GetComponent<Image>();
            handleImg.sprite = resources.knob;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            return root;
        }

        public static GameObject CreateScrollbar(Resources resources)
        {
            var root = CreateRoot("Scrollbar", new Vector2(160f, 20f));
            var bg = root.AddComponent<Image>();
            bg.sprite = resources.background;
            var sb = root.AddComponent<Scrollbar>();
            var area = CreateChild("Sliding Area", root, typeof(RectTransform));
            var handle = CreateChild("Handle", area, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var handleImg = handle.GetComponent<Image>();
            handleImg.sprite = resources.standard;
            sb.handleRect = handle.GetComponent<RectTransform>();
            sb.targetGraphic = handleImg;
            return root;
        }

        public static GameObject CreateToggle(Resources resources)
        {
            var root = CreateRoot("Toggle", new Vector2(160f, 20f));
            var toggle = root.AddComponent<Toggle>();
            var bg = CreateChild("Background", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = resources.standard;
            var ck = CreateChild("Checkmark", bg, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var ckImg = ck.GetComponent<Image>();
            ckImg.sprite = resources.checkmark;
            toggle.isOn = true;
            toggle.graphic = ckImg;
            toggle.targetGraphic = bgImg;
            return root;
        }

        public static GameObject CreateInputField(Resources resources)
        {
            var root = CreateRoot("InputField (Legacy)", new Vector2(160f, 30f));
            var img = root.AddComponent<Image>();
            img.sprite = resources.inputField;
            var input = root.AddComponent<InputField>();
            var ph = CreateChild("Placeholder", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var phTxt = ph.GetComponent<Text>();
            phTxt.text = "Enter text...";
            var txtGo = CreateChild("Text (Legacy)", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            input.textComponent = txtGo.GetComponent<Text>();
            input.placeholder = phTxt;
            input.targetGraphic = img;
            return root;
        }

        public static GameObject CreateDropdown(Resources resources)
        {
            var root = CreateRoot("Dropdown (Legacy)", new Vector2(160f, 30f));
            var img = root.AddComponent<Image>();
            img.sprite = resources.standard;
            var dd = root.AddComponent<Dropdown>();
            var cap = CreateChild("Label", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            dd.captionText = cap.GetComponent<Text>();
            dd.targetGraphic = img;
            dd.options.Add(new Dropdown.OptionData("Option A"));
            dd.options.Add(new Dropdown.OptionData("Option B"));
            dd.options.Add(new Dropdown.OptionData("Option C"));
            dd.RefreshShownValue();
            return root;
        }

        public static GameObject CreateScrollView(Resources resources)
        {
            var root = CreateRoot("Scroll View", new Vector2(200f, 200f));
            var sr = root.AddComponent<ScrollRect>();
            var vp = CreateChild("Viewport", root, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var content = CreateChild("Content", vp, typeof(RectTransform));
            sr.viewport = vp.GetComponent<RectTransform>();
            sr.content = content.GetComponent<RectTransform>();
            return root;
        }
    }
}
