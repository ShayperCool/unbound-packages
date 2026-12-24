// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class DebugUI
    {
        public DebugUI() {  }
        public partial class BitField : global::UnityEngine.Rendering.DebugUI.EnumField<global::System.Enum>
        {
            public BitField() {  }
            public global::System.Type enumType { get; set; }
        }
        public partial class BoolField : global::UnityEngine.Rendering.DebugUI.Field<bool>
        {
            public BoolField() {  }
        }
        public partial class Button : global::UnityEngine.Rendering.DebugUI.Widget
        {
            public Button() {  }
            public global::System.Action action { get; set; }
        }
        public partial class ColorField : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Color>
        {
            public int decimals;
            public bool hdr;
            public float incStep;
            public float incStepMult;
            public bool showAlpha;
            public bool showPicker;
            public ColorField() {  }
            public override global::UnityEngine.Color ValidateValue(global::UnityEngine.Color value) { return default; }
        }
        public partial class Container : global::UnityEngine.Rendering.DebugUI.Widget, global::UnityEngine.Rendering.DebugUI.IContainer
        {
            public override global::UnityEngine.Rendering.DebugUI.Panel panel { get => default; }
            public override int GetHashCode() { return default; }
            protected virtual void OnItemAdded(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
            protected virtual void OnItemRemoved(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
        }
        public partial class EnumField : global::UnityEngine.Rendering.DebugUI.EnumField<int>
        {
            public EnumField() {  }
            public global::System.Type autoEnum { set { } }
            public int currentIndex { get; set; }
            public global::System.Func<int> getIndex { get; set; }
            public global::System.Action<int> setIndex { get; set; }
            public override void SetValue(int value) {  }
        }
        public abstract partial class EnumField<T> : global::UnityEngine.Rendering.DebugUI.Field<T>
        {
            public global::UnityEngine.GUIContent[] enumNames;
            public int[] enumValues { get; set; }
            protected void AutoFillFromType(global::System.Type enumType) {  }
        }
        public abstract partial class Field<T> : global::UnityEngine.Rendering.DebugUI.Widget, global::UnityEngine.Rendering.DebugUI.IValueField
        {
            public global::System.Action<global::UnityEngine.Rendering.DebugUI.Field<T>, T> onValueChanged;
            public global::System.Func<T> getter { get; set; }
            public global::System.Action<T> setter { get; set; }
            public T GetValue() { return default; }
            public void SetValue(object value) {  }
            public virtual void SetValue(T value) {  }
            public virtual T ValidateValue(T value) { return default; }
            object UnityEngine.Rendering.DebugUI.IValueField.GetValue() { return default; }
            object UnityEngine.Rendering.DebugUI.IValueField.ValidateValue(object value) { return default; }
        }
        [global::System.Flags]
        public enum Flags
        {
            None = 0,
            EditorOnly = 2,
            RuntimeOnly = 4,
            EditorForceUpdate = 8,
            FrequentlyUsed = 16,
        }
        public partial class FloatField : global::UnityEngine.Rendering.DebugUI.Field<float>
        {
            public int decimals;
            public float incStep;
            public float incStepMult;
            public global::System.Func<float> max;
            public global::System.Func<float> min;
            public FloatField() {  }
            public override float ValidateValue(float value) { return default; }
        }
        public partial class Foldout : global::UnityEngine.Rendering.DebugUI.Container, global::UnityEngine.Rendering.DebugUI.IValueField
        {
            public global::System.Collections.Generic.List<global::UnityEngine.Rendering.DebugUI.Foldout.ContextMenuItem> contextMenuItems;
            public bool isHeader;
            public bool opened;
            public Foldout() {  }
            public Foldout(string displayName, global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> children, string[] columnLabels = default, string[] columnTooltips = default) {  }
            public string[] columnLabels { get; set; }
            public string[] columnTooltips { get; set; }
            public bool isReadOnly { get => default; }
            public bool GetValue() { return default; }
            public void SetValue(bool value) {  }
            public void SetValue(object value) {  }
            public object ValidateValue(object value) { return default; }
            object UnityEngine.Rendering.DebugUI.IValueField.GetValue() { return default; }
            public partial struct ContextMenuItem
            {
                public global::System.Action action;
                public string displayName;
            }
        }
        public partial class HBox : global::UnityEngine.Rendering.DebugUI.Container
        {
            public HBox() {  }
        }
        public partial class HistoryBoolField : global::UnityEngine.Rendering.DebugUI.BoolField
        {
            public HistoryBoolField() {  }
            public int historyDepth { get => default; }
            public global::System.Func<bool>[] historyGetter { get; set; }
            public bool GetHistoryValue(int historyIndex) { return default; }
        }
        public partial class HistoryEnumField : global::UnityEngine.Rendering.DebugUI.EnumField
        {
            public HistoryEnumField() {  }
            public int historyDepth { get => default; }
            public global::System.Func<int>[] historyIndexGetter { get; set; }
            public int GetHistoryValue(int historyIndex) { return default; }
        }
        public partial interface IContainer
        {
            global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> children { get; }
            string displayName { get; set; }
            string queryPath { get; }
        }
        public partial interface IValueField
        {
            object GetValue();
            void SetValue(object value);
            object ValidateValue(object value);
        }
        public partial class IntField : global::UnityEngine.Rendering.DebugUI.Field<int>
        {
            public int incStep;
            public int intStepMult;
            public global::System.Func<int> max;
            public global::System.Func<int> min;
            public IntField() {  }
            public override int ValidateValue(int value) { return default; }
        }
        [global::System.Obsolete("Mask field is not longer supported. Please use a BitField or implement your own Widget. #from(6000.2)", false)]
        public partial class MaskField : global::UnityEngine.Rendering.DebugUI.EnumField<uint>
        {
            public MaskField() {  }
            public void Fill(string[] names) {  }
            public override void SetValue(uint value) {  }
        }
        public partial class MessageBox : global::UnityEngine.Rendering.DebugUI.Widget
        {
            public global::System.Func<string> messageCallback;
            public global::UnityEngine.Rendering.DebugUI.MessageBox.Style style;
            public MessageBox() {  }
            public string message { get => default; }
            public enum Style
            {
                Info = 0,
                Warning = 1,
                Error = 2,
            }
        }
        public partial class ObjectField : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Object>
        {
            public global::System.Type type;
            public ObjectField() {  }
        }
        public partial class ObjectListField : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Object[]>
        {
            public global::System.Type type;
            public ObjectListField() {  }
        }
        public partial class ObjectPopupField : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Object>
        {
            public ObjectPopupField() {  }
            public global::System.Func<global::System.Collections.Generic.IEnumerable<global::UnityEngine.Object>> getObjects { get; set; }
        }
        public partial class Panel : global::System.IComparable<global::UnityEngine.Rendering.DebugUI.Panel>, global::UnityEngine.Rendering.DebugUI.IContainer
        {
            public event global::System.Action<global::UnityEngine.Rendering.DebugUI.Panel> onSetDirty;
            public string displayName { get; set; }
            public string documentationUrl { get; set; }
            public bool editorForceUpdate { get => default; }
            public global::UnityEngine.Rendering.DebugUI.Flags flags { get; set; }
            public int groupIndex { get; set; }
            public bool isEditorOnly { get => default; }
            public bool isInactiveInEditor { get => default; }
            public bool isRuntimeOnly { get => default; }
            public string queryPath { get => default; }
            public override int GetHashCode() { return default; }
            protected virtual void OnItemAdded(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
            protected virtual void OnItemRemoved(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
            public void SetDirty() {  }
            int System.IComparable<UnityEngine.Rendering.DebugUI.Panel>.CompareTo(global::UnityEngine.Rendering.DebugUI.Panel other) { return default; }
        }
        public partial class ProgressBarValue : global::UnityEngine.Rendering.DebugUI.Value
        {
            public float max;
            public float min;
            public ProgressBarValue() {  }
            public override string FormatString(object value) { return default; }
        }
        public partial class RenderingLayerField : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.RenderingLayerMask>, global::UnityEngine.Rendering.DebugUI.IContainer
        {
            public RenderingLayerField() {  }
            public global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> children { get => default; }
            public global::System.Func<int, global::UnityEngine.Vector4> getRenderingLayerColor { get; set; }
            public string[] renderingLayersNames { get => default; }
            public global::System.Action<global::UnityEngine.Vector4, int> setRenderingLayerColor { get; set; }
        }
        public partial class RuntimeDebugShadersMessageBox : global::UnityEngine.Rendering.DebugUI.MessageBox
        {
            public RuntimeDebugShadersMessageBox() {  }
        }
        public partial class Table : global::UnityEngine.Rendering.DebugUI.Container
        {
            public bool isReadOnly;
            public global::UnityEngine.Vector2 scroll;
            public Table() {  }
#if UNITY_EDITOR
            public global::UnityEditor.IMGUI.Controls.MultiColumnHeader Header { get => default; }
#endif
            public bool GetColumnVisibility(int index) { return default; }
            protected override void OnItemAdded(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
            protected override void OnItemRemoved(global::UnityEngine.Rendering.ObservableList<global::UnityEngine.Rendering.DebugUI.Widget> sender, global::UnityEngine.Rendering.ListChangedEventArgs<global::UnityEngine.Rendering.DebugUI.Widget> e) {  }
            public void SetColumnVisibility(int index, bool visible) {  }
            public partial class Row : global::UnityEngine.Rendering.DebugUI.Foldout
            {
                public Row() {  }
            }
        }
        public partial class UIntField : global::UnityEngine.Rendering.DebugUI.Field<uint>
        {
            public uint incStep;
            public uint intStepMult;
            public global::System.Func<uint> max;
            public global::System.Func<uint> min;
            public UIntField() {  }
            public override uint ValidateValue(uint value) { return default; }
        }
        public partial class VBox : global::UnityEngine.Rendering.DebugUI.Container
        {
            public VBox() {  }
        }
        public partial class Value : global::UnityEngine.Rendering.DebugUI.Widget
        {
            public string formatString;
            public float refreshRate;
            public Value() {  }
            public global::System.Func<object> getter { get; set; }
            public virtual string FormatString(object value) { return default; }
            public virtual object GetValue() { return default; }
        }
        public partial class ValueTuple : global::UnityEngine.Rendering.DebugUI.Widget
        {
            public int pinnedElementIndex;
            public global::UnityEngine.Rendering.DebugUI.Value[] values;
            public ValueTuple() {  }
            public int numElements { get => default; }
            public float refreshRate { get => default; }
        }
        public partial class Vector2Field : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Vector2>
        {
            public int decimals;
            public float incStep;
            public float incStepMult;
            public Vector2Field() {  }
        }
        public partial class Vector3Field : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Vector3>
        {
            public int decimals;
            public float incStep;
            public float incStepMult;
            public Vector3Field() {  }
        }
        public partial class Vector4Field : global::UnityEngine.Rendering.DebugUI.Field<global::UnityEngine.Vector4>
        {
            public int decimals;
            public float incStep;
            public float incStepMult;
            public Vector4Field() {  }
        }
        public abstract partial class Widget
        {
            public global::System.Func<bool> isHiddenCallback;
            protected global::UnityEngine.Rendering.DebugUI.Panel m_Panel;
            protected global::UnityEngine.Rendering.DebugUI.IContainer m_Parent;
            public string displayName { get; set; }
            public global::UnityEngine.Rendering.DebugUI.Flags flags { get; set; }
            public bool isEditorOnly { get => default; }
            public bool isHidden { get => default; }
            public bool isInactiveInEditor { get => default; }
            public bool isRuntimeOnly { get => default; }
            public global::UnityEngine.Rendering.DebugUI.Widget.NameAndTooltip nameAndTooltip { set { } }
            public virtual global::UnityEngine.Rendering.DebugUI.Panel panel { get => default; }
            public virtual global::UnityEngine.Rendering.DebugUI.IContainer parent { get => default; }
            public string queryPath { get => default; }
            public string tooltip { get; set; }
            public override int GetHashCode() { return default; }
            public partial struct NameAndTooltip
            {
                public string name;
                public string tooltip;
            }
        }
    }
}
