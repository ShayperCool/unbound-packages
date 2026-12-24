// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial class TextContainer : global::UnityEngine.EventSystems.UIBehaviour
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector2 m_pivot;
        [global::UnityEngine.SerializeField]
        private global::TMPro.TextContainerAnchors m_anchorPosition;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rect m_rect;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Vector4 m_margins;
        public global::TMPro.TextContainerAnchors anchorPosition { get { return default(global::TMPro.TextContainerAnchors); } set { } }
        public global::UnityEngine.Vector3[] corners { get { return default(global::UnityEngine.Vector3[]); } }
        public bool hasChanged { get { return default(bool); } set { } }
        public float height { get { return default(float); } set { } }
        public bool isAutoFitting { get { return default(bool); } set { } }
        public bool isDefaultHeight { get { return default(bool); } }
        public bool isDefaultWidth { get { return default(bool); } }
        public global::UnityEngine.Vector4 margins { get { return default(global::UnityEngine.Vector4); } set { } }
        public global::UnityEngine.Vector2 pivot { get { return default(global::UnityEngine.Vector2); } set { } }
        public global::UnityEngine.Rect rect { get { return default(global::UnityEngine.Rect); } set { } }
        public global::UnityEngine.RectTransform rectTransform { get { return default(global::UnityEngine.RectTransform); } }
        public global::UnityEngine.Vector2 size { get { return default(global::UnityEngine.Vector2); } set { } }
        public global::TMPro.TextMeshPro textMeshPro { get { return default(global::TMPro.TextMeshPro); } }
        public float width { get { return default(float); } set { } }
        public global::UnityEngine.Vector3[] worldCorners { get { return default(global::UnityEngine.Vector3[]); } }
        public TextContainer() { }
        protected override void Awake() {  }
        protected override void OnDisable() {  }
        protected override void OnEnable() {  }
        protected override void OnRectTransformDimensionsChange() {  }
        protected override void OnValidate() {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
