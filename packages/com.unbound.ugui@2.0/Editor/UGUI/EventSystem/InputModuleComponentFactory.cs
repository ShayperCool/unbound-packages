// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEditor.EventSystems
{
    public static partial class InputModuleComponentFactory
    {
        public static global::UnityEngine.EventSystems.BaseInputModule AddInputModule(global::UnityEngine.GameObject gameObject) { return default(global::UnityEngine.EventSystems.BaseInputModule); }
        public static void SetInputModuleComponentOverride(global::UnityEditor.EventSystems.InputModuleComponentFactory.AddInputModuleComponentDelegate addInputModuleComponentOverride) {  }
        public delegate global::UnityEngine.EventSystems.BaseInputModule AddInputModuleComponentDelegate(global::UnityEngine.GameObject gameObject);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
