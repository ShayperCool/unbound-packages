// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEditor.SettingsManagement;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal static class PrefUtility
    {
        [UserSetting("Brush", "Lock Brush Size To Object", "Scale brush radius proportionally to scene view zoom.")]
        internal static readonly Pref<bool> lockBrushToFirst = new Pref<bool>("brush.lockBrushToFirst", false, SettingsScope.User);

        [UserSetting("Brush", "Hide Wireframe", "Hide selection wireframe while sculpting or painting.")]
        internal static readonly Pref<bool> hideWireframe = new Pref<bool>("brush.hideWireframe", true, SettingsScope.User);

        [UserSetting("Brush", "Rebuild Colliders", "Automatically refresh MeshCollider geometry after brush strokes.")]
        internal static readonly Pref<bool> rebuildColliders = new Pref<bool>("brush.rebuildColliders", true, SettingsScope.User);

        [UserSetting("Brush", "Brush Color", "Color of the Scene View brush ring handle.")]
        internal static readonly Pref<Color> brushColor = new Pref<Color>("brush.color", new Color(0.2f, 0.85f, 0.45f, 0.9f), SettingsScope.User);

        [UserSetting("Brush", "Brush Mirror Color", "Color of mirrored brush rings in Scene View.")]
        internal static readonly Pref<Color> brushMirrorColor = new Pref<Color>("brush.mirrorColor", new Color(0.25f, 0.6f, 1f, 0.85f), SettingsScope.User);

        [UserSetting("Brush", "Use GPU Compute", "Accelerate vertex color painting and mesh raycasting with compute shaders when supported.")]
        internal static readonly Pref<bool> useGpuCompute = new Pref<bool>("brush.useGpuCompute", true, SettingsScope.User);

        [UserSetting("Brush", "Ignore Unselected", "Only allow brush strokes to affect currently selected GameObjects.")]
        internal static readonly Pref<bool> ignoreUnselected = new Pref<bool>("brush.ignoreUnselected", false, SettingsScope.User);

        internal static readonly Pref<bool> floatingEditorWindow = new Pref<bool>("editor.floatingWindow", false, SettingsScope.User);
        internal static readonly Pref<bool> lockBrushSize = new Pref<bool>("editor.lockBrushSize", false, SettingsScope.User);
        internal static readonly Pref<Culling> brushCulling = new Pref<Culling>("brush.culling", Culling.Back, SettingsScope.User);
        internal static readonly Pref<ColorMask> colorMask = new Pref<ColorMask>("paint.colorMask", ColorMask.All, SettingsScope.User);

        private static Gradient s_DefaultGradient;

        internal static Gradient brushGradient
        {
            get
            {
                if (s_DefaultGradient == null)
                {
                    string serialized = PolybrushSettings.Get<string>("brush.gradient", SettingsScope.User, string.Empty);
                    if (!GradientSerializer.Deserialize(serialized, out s_DefaultGradient))
                    {
                        s_DefaultGradient = new Gradient();
                        s_DefaultGradient.SetKeys(
                            new[]
                            {
                                new GradientColorKey(new Color(0.15f, 0.55f, 1f, 1f), 0f),
                                new GradientColorKey(new Color(0.2f, 0.95f, 0.4f, 1f), 1f)
                            },
                            new[]
                            {
                                new GradientAlphaKey(0.25f, 0f),
                                new GradientAlphaKey(0.9f, 1f)
                            });
                    }
                }
                return s_DefaultGradient;
            }
            set
            {
                if (value == null)
                    return;
                s_DefaultGradient = value;
                PolybrushSettings.Set("brush.gradient", value.Serialize(), SettingsScope.User);
                PolybrushSettings.Save();
            }
        }
    }
}
