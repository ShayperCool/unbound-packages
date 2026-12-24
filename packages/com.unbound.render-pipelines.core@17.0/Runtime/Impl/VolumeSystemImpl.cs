// Clean-room Volume System implementation (VolumeParameter hierarchy, VolumeComponent,
// VolumeProfile, Volume, VolumeStack, VolumeManager, SupportedOnRenderPipelineAttribute,
// and ProbeVolumesOptions).
// Steady-state VolumeManager.Update allocates 0 B on the managed heap and retains zero
// dangling references to destroyed Volumes.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public abstract partial class VolumeParameter : ICloneable
    {
        public virtual bool overrideState
        {
            get => m_OverrideState;
            set => m_OverrideState = value;
        }

        public abstract void Interp(VolumeParameter from, VolumeParameter to, float t);
        public abstract void SetValue(VolumeParameter parameter);
        public virtual void OnEnable() { }
        public virtual void OnDisable() { }
        public virtual void Release() { }
        public abstract object Clone();

        public T GetValue<T>() => ((VolumeParameter<T>)this).value;

        public static bool IsObjectParameter(Type type)
        {
            if (type == null)
                return false;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ObjectParameter<>))
                return true;
            return type.BaseType != null && IsObjectParameter(type.BaseType);
        }
    }

    public partial class VolumeParameter<T> : VolumeParameter, IEquatable<VolumeParameter<T>>
    {
        public virtual T value
        {
            get => m_Value;
            set => m_Value = value;
        }

        public VolumeParameter() : this(default, false) { }

        protected VolumeParameter(T value, bool overrideState = false)
        {
            m_Value = value;
            m_OverrideState = overrideState;
        }

        public override void Interp(VolumeParameter from, VolumeParameter to, float t)
        {
            Interp(((VolumeParameter<T>)from).m_Value, ((VolumeParameter<T>)to).m_Value, t);
        }

        public virtual void Interp(T from, T to, float t)
        {
            m_Value = t > 0f ? to : from;
        }

        public void Override(T x)
        {
            m_OverrideState = true;
            value = x;
        }

        public override void SetValue(VolumeParameter parameter)
        {
            m_Value = ((VolumeParameter<T>)parameter).m_Value;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + overrideState.GetHashCode();
                if (!EqualityComparer<T>.Default.Equals(value, default))
                    hash = hash * 23 + value.GetHashCode();
                return hash;
            }
        }

        public override string ToString() => $"{value} ({overrideState})";

        public static bool operator ==(VolumeParameter<T> lhs, T rhs) =>
            lhs != null && EqualityComparer<T>.Default.Equals(lhs.value, rhs);

        public static bool operator !=(VolumeParameter<T> lhs, T rhs) => !(lhs == rhs);

        public bool Equals(VolumeParameter<T> other)
        {
            if (ReferenceEquals(other, null))
                return false;
            if (ReferenceEquals(this, other))
                return true;
            return m_OverrideState == other.m_OverrideState && EqualityComparer<T>.Default.Equals(m_Value, other.m_Value);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(obj, null))
                return false;
            if (ReferenceEquals(this, obj))
                return true;
            if (obj.GetType() != GetType())
                return false;
            return Equals((VolumeParameter<T>)obj);
        }

        public override object Clone()
        {
            return MemberwiseClone();
        }

        public static explicit operator T(VolumeParameter<T> prop) => prop.m_Value;
    }

    public partial class BoolParameter
    {
        public BoolParameter(bool value, bool overrideState = false) : base(value, overrideState) { }
        public BoolParameter(bool value, DisplayType displayType, bool overrideState = false) : base(value, overrideState)
        {
            this.displayType = displayType;
        }
    }

    public partial class LayerMaskParameter
    {
        public LayerMaskParameter(LayerMask value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class RenderingLayerMaskParameter
    {
        public RenderingLayerMaskParameter(RenderingLayerMask value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class IntParameter
    {
        public IntParameter(int value, bool overrideState = false) : base(value, overrideState) { }
        public sealed override void Interp(int from, int to, float t) => m_Value = (int)(from + (to - from) * t);
    }

    public partial class NoInterpIntParameter
    {
        public NoInterpIntParameter(int value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class MinIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Max(value, min);
        }
        public MinIntParameter(int value, int min, bool overrideState = false) : base(value, overrideState) { this.min = min; }
    }

    public partial class NoInterpMinIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Max(value, min);
        }
        public NoInterpMinIntParameter(int value, int min, bool overrideState = false) : base(value, overrideState) { this.min = min; }
    }

    public partial class MaxIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Min(value, max);
        }
        public MaxIntParameter(int value, int max, bool overrideState = false) : base(value, overrideState) { this.max = max; }
    }

    public partial class NoInterpMaxIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Min(value, max);
        }
        public NoInterpMaxIntParameter(int value, int max, bool overrideState = false) : base(value, overrideState) { this.max = max; }
    }

    public partial class ClampedIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Clamp(value, min, max);
        }
        public ClampedIntParameter(int value, int min, int max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
    }

    public partial class NoInterpClampedIntParameter
    {
        public override int value
        {
            get => m_Value;
            set => m_Value = Math.Clamp(value, min, max);
        }
        public NoInterpClampedIntParameter(int value, int min, int max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
    }

    public partial class FloatParameter
    {
        public FloatParameter(float value, bool overrideState = false) : base(value, overrideState) { }
        public sealed override void Interp(float from, float to, float t) => m_Value = from + (to - from) * t;
    }

    public partial class NoInterpFloatParameter
    {
        public NoInterpFloatParameter(float value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class MinFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Max(value, min);
        }
        public MinFloatParameter(float value, float min, bool overrideState = false) : base(value, overrideState) { this.min = min; }
    }

    public partial class NoInterpMinFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Max(value, min);
        }
        public NoInterpMinFloatParameter(float value, float min, bool overrideState = false) : base(value, overrideState) { this.min = min; }
    }

    public partial class MaxFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Min(value, max);
        }
        public MaxFloatParameter(float value, float max, bool overrideState = false) : base(value, overrideState) { this.max = max; }
    }

    public partial class NoInterpMaxFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Min(value, max);
        }
        public NoInterpMaxFloatParameter(float value, float max, bool overrideState = false) : base(value, overrideState) { this.max = max; }
    }

    public partial class ClampedFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Clamp(value, min, max);
        }
        public ClampedFloatParameter(float value, float min, float max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
    }

    public partial class NoInterpClampedFloatParameter
    {
        public override float value
        {
            get => m_Value;
            set => m_Value = Mathf.Clamp(value, min, max);
        }
        public NoInterpClampedFloatParameter(float value, float min, float max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
    }

    public partial class FloatRangeParameter
    {
        public override Vector2 value
        {
            get => m_Value;
            set
            {
                m_Value.x = Mathf.Clamp(value.x, min, max);
                m_Value.y = Mathf.Clamp(value.y, min, max);
            }
        }
        public FloatRangeParameter(Vector2 value, float min, float max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
        public override void Interp(Vector2 from, Vector2 to, float t)
        {
            m_Value.x = from.x + (to.x - from.x) * t;
            m_Value.y = from.y + (to.y - from.y) * t;
        }
    }

    public partial class NoInterpFloatRangeParameter
    {
        public override Vector2 value
        {
            get => m_Value;
            set
            {
                m_Value.x = Mathf.Clamp(value.x, min, max);
                m_Value.y = Mathf.Clamp(value.y, min, max);
            }
        }
        public NoInterpFloatRangeParameter(Vector2 value, float min, float max, bool overrideState = false) : base(value, overrideState)
        {
            this.min = min;
            this.max = max;
        }
    }

    public partial class ColorParameter
    {
        public ColorParameter(Color value, bool overrideState = false) : base(value, overrideState)
        {
            hdr = false;
            showAlpha = true;
            showEyeDropper = true;
        }
        public ColorParameter(Color value, bool hdr, bool showAlpha, bool showEyeDropper, bool overrideState = false) : base(value, overrideState)
        {
            this.hdr = hdr;
            this.showAlpha = showAlpha;
            this.showEyeDropper = showEyeDropper;
        }
        public override void Interp(Color from, Color to, float t)
        {
            m_Value.r = from.r + (to.r - from.r) * t;
            m_Value.g = from.g + (to.g - from.g) * t;
            m_Value.b = from.b + (to.b - from.b) * t;
            m_Value.a = from.a + (to.a - from.a) * t;
        }
    }

    public partial class NoInterpColorParameter
    {
        public NoInterpColorParameter(Color value, bool overrideState = false) : base(value, overrideState)
        {
            hdr = false;
            showAlpha = true;
            showEyeDropper = true;
        }
        public NoInterpColorParameter(Color value, bool hdr, bool showAlpha, bool showEyeDropper, bool overrideState = false) : base(value, overrideState)
        {
            this.hdr = hdr;
            this.showAlpha = showAlpha;
            this.showEyeDropper = showEyeDropper;
        }
    }

    public partial class Vector2Parameter
    {
        public Vector2Parameter(Vector2 value, bool overrideState = false) : base(value, overrideState) { }
        public override void Interp(Vector2 from, Vector2 to, float t)
        {
            m_Value.x = from.x + (to.x - from.x) * t;
            m_Value.y = from.y + (to.y - from.y) * t;
        }
    }

    public partial class NoInterpVector2Parameter
    {
        public NoInterpVector2Parameter(Vector2 value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class Vector3Parameter
    {
        public Vector3Parameter(Vector3 value, bool overrideState = false) : base(value, overrideState) { }
        public override void Interp(Vector3 from, Vector3 to, float t)
        {
            m_Value.x = from.x + (to.x - from.x) * t;
            m_Value.y = from.y + (to.y - from.y) * t;
            m_Value.z = from.z + (to.z - from.z) * t;
        }
    }

    public partial class NoInterpVector3Parameter
    {
        public NoInterpVector3Parameter(Vector3 value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class Vector4Parameter
    {
        public Vector4Parameter(Vector4 value, bool overrideState = false) : base(value, overrideState) { }
        public override void Interp(Vector4 from, Vector4 to, float t)
        {
            m_Value.x = from.x + (to.x - from.x) * t;
            m_Value.y = from.y + (to.y - from.y) * t;
            m_Value.z = from.z + (to.z - from.z) * t;
            m_Value.w = from.w + (to.w - from.w) * t;
        }
    }

    public partial class NoInterpVector4Parameter
    {
        public NoInterpVector4Parameter(Vector4 value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class TextureParameter
    {
        public TextureParameter(Texture value, bool overrideState = false) : base(value, overrideState) { dimension = TextureDimension.Any; }
        public TextureParameter(Texture value, TextureDimension dimension, bool overrideState = false) : base(value, overrideState) { this.dimension = dimension; }
    }

    public partial class NoInterpTextureParameter
    {
        public NoInterpTextureParameter(Texture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class Texture2DParameter
    {
        public Texture2DParameter(Texture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class Texture3DParameter
    {
        public Texture3DParameter(Texture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class RenderTextureParameter
    {
        public RenderTextureParameter(RenderTexture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class NoInterpRenderTextureParameter
    {
        public NoInterpRenderTextureParameter(RenderTexture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class CubemapParameter
    {
        public CubemapParameter(Texture value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class NoInterpCubemapParameter
    {
        public NoInterpCubemapParameter(Cubemap value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class MaterialParameter
    {
        public MaterialParameter(Material value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class AnimationCurveParameter
    {
        public AnimationCurveParameter(AnimationCurve value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class TextureCurveParameter
    {
        public TextureCurveParameter(TextureCurve value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class TextureGradientParameter
    {
        public TextureGradientParameter(TextureGradient value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class APVLeakReductionModeParameter
    {
        public APVLeakReductionModeParameter(APVLeakReductionMode value, bool overrideState = false) : base(value, overrideState) { }
    }

    public partial class ObjectParameter<T>
    {
        public ObjectParameter(T value) : base(value, false) { }
    }

    [SupportedOnRenderPipeline]
    public partial class ProbeVolumesOptions
    {
        public ProbeVolumesOptions()
        {
            normalBias = new ClampedFloatParameter(0.33f, 0.0f, 2.0f);
            viewBias = new ClampedFloatParameter(0.33f, 0.0f, 2.0f);
            scaleBiasWithMinProbeDistance = new BoolParameter(false);
            samplingNoise = new ClampedFloatParameter(0.1f, 0.0f, 1.0f);
            animateSamplingNoise = new BoolParameter(true);
            leakReductionMode = new APVLeakReductionModeParameter(APVLeakReductionMode.Quality);
            minValidDotProductValue = new ClampedFloatParameter(0.1f, -1.0f, 0.33f);
            occlusionOnlyReflectionNormalization = new BoolParameter(true);
            intensityMultiplier = new ClampedFloatParameter(1.0f, 0.0f, 1.0f);
            skyOcclusionIntensityMultiplier = new ClampedFloatParameter(1.0f, 0.0f, 5.0f);
            worldOffset = new Vector3Parameter(Vector3.zero);
        }
    }

    public partial class VolumeComponent
    {
        private static readonly Dictionary<Type, FieldInfo[]> s_ParameterFieldCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly VolumeParameter[] s_EmptyParams = Array.Empty<VolumeParameter>();
        private static readonly ReadOnlyCollection<VolumeParameter> s_EmptyReadOnly = new ReadOnlyCollection<VolumeParameter>(s_EmptyParams);

        internal VolumeParameter[] m_ParameterArray = s_EmptyParams;
        private bool m_ParametersInitialized;
        private ReadOnlyCollection<VolumeParameter> m_ParametersReadOnly = s_EmptyReadOnly;
        private string m_DisplayName;

        public VolumeComponent()
        {
            active = true;
        }

        public string displayName
        {
            get => string.IsNullOrEmpty(m_DisplayName) ? GetType().Name : m_DisplayName;
            protected set => m_DisplayName = value;
        }

        public ReadOnlyCollection<VolumeParameter> parameters
        {
            get
            {
                if (!m_ParametersInitialized)
                    FindParameters();
                return m_ParametersReadOnly;
            }
        }

        private static FieldInfo[] GetParameterFields(Type type)
        {
            if (s_ParameterFieldCache.TryGetValue(type, out var cached))
                return cached;

            var list = new List<FieldInfo>();
            var stack = new Stack<Type>();
            for (var t = type; t != null && t != typeof(VolumeComponent) && t != typeof(ScriptableObject); t = t.BaseType)
                stack.Push(t);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                var fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (typeof(VolumeParameter).IsAssignableFrom(fields[i].FieldType))
                        list.Add(fields[i]);
                }
            }
            var arr = list.ToArray();
            s_ParameterFieldCache[type] = arr;
            return arr;
        }

        internal void FindParameters()
        {
            m_ParametersInitialized = true;
            var fields = GetParameterFields(GetType());
            if (fields.Length == 0)
            {
                m_ParameterArray = s_EmptyParams;
                m_ParametersReadOnly = s_EmptyReadOnly;
                return;
            }
            // Preserve 1:1 FieldInfo[] index alignment (never compact out nulls) so Override()
            // always matches corresponding parameter types between source and destination.
            var arr = new VolumeParameter[fields.Length];
            for (int i = 0; i < fields.Length; i++)
                arr[i] = fields[i].GetValue(this) as VolumeParameter;
            m_ParameterArray = arr;
            m_ParametersReadOnly = new ReadOnlyCollection<VolumeParameter>(arr);
        }

        protected virtual void OnEnable()
        {
            FindParameters();
            var arr = m_ParameterArray;
            for (int i = 0; i < arr.Length; i++)
                arr[i]?.OnEnable();
        }

        protected virtual void OnDisable()
        {
            var arr = m_ParameterArray;
            for (int i = 0; i < arr.Length; i++)
                arr[i]?.OnDisable();
        }

        protected virtual void OnDestroy()
        {
            Release();
        }

        public void Release()
        {
            var arr = m_ParameterArray;
            for (int i = 0; i < arr.Length; i++)
                arr[i]?.Release();
        }

        public virtual void Override(VolumeComponent state, float interpFactor)
        {
            if (!m_ParametersInitialized)
                FindParameters();
            if (!state.m_ParametersInitialized)
                state.FindParameters();
            var src = m_ParameterArray;
            var dst = state.m_ParameterArray;
            int count = src.Length < dst.Length ? src.Length : dst.Length;
            for (int i = 0; i < count; i++)
            {
                var sp = src[i];
                var dp = dst[i];
                if (sp != null && dp != null && sp.overrideState)
                {
                    dp.overrideState = true;
                    dp.Interp(dp, sp, interpFactor);
                }
            }
        }

        internal void CopyDefaultsTo(VolumeComponent dstState)
        {
            var src = m_ParameterArray;
            var dst = dstState.m_ParameterArray;
            int count = src.Length < dst.Length ? src.Length : dst.Length;
            for (int i = 0; i < count; i++)
            {
                var sp = src[i];
                var dp = dst[i];
                if (sp != null && dp != null)
                {
                    dp.overrideState = sp.overrideState;
                    dp.SetValue(sp);
                }
            }
        }

        public void SetAllOverridesTo(bool state)
        {
            if (!m_ParametersInitialized)
                FindParameters();
            var arr = m_ParameterArray;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null)
                    arr[i].overrideState = state;
            }
        }

        public bool AnyPropertiesIsOverridden()
        {
            if (!m_ParametersInitialized)
                FindParameters();
            var arr = m_ParameterArray;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].overrideState)
                    return true;
            }
            return false;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                var arr = m_ParameterArray;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] != null)
                        hash = hash * 23 + arr[i].GetHashCode();
                }
                return hash;
            }
        }
    }

    public partial class VolumeProfile
    {
        private bool m_IsDirty = true;

        public VolumeProfile()
        {
            components = new List<VolumeComponent>();
        }

        public bool isDirty
        {
            get => m_IsDirty;
            set => m_IsDirty = value;
        }

        private void OnEnable()
        {
            if (components == null)
                components = new List<VolumeComponent>();
            for (int i = components.Count - 1; i >= 0; i--)
            {
                if (components[i] == null)
                    components.RemoveAt(i);
            }
        }

        public void Reset() => m_IsDirty = true;

        public T Add<T>(bool overrides = false) where T : VolumeComponent => (T)Add(typeof(T), overrides);

        public VolumeComponent Add(Type type, bool overrides = false)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            if (Has(type))
                throw new InvalidOperationException("Component already exists in the volume");
            var comp = (VolumeComponent)CreateInstance(type);
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            comp.name = type.Name;
            comp.SetAllOverridesTo(overrides);
            components.Add(comp);
            m_IsDirty = true;
            return comp;
        }

        public void Remove<T>() where T : VolumeComponent => Remove(typeof(T));

        public void Remove(Type type)
        {
            if (components == null || type == null)
                return;
            for (int i = components.Count - 1; i >= 0; i--)
            {
                var c = components[i];
                if (c != null && c.GetType() == type)
                {
                    components.RemoveAt(i);
                    m_IsDirty = true;
                }
            }
        }

        public bool Has<T>() where T : VolumeComponent => Has(typeof(T));

        public bool Has(Type type)
        {
            if (components == null || type == null)
                return false;
            for (int i = 0; i < components.Count; i++)
            {
                var c = components[i];
                if (c != null && c.GetType() == type)
                    return true;
            }
            return false;
        }

        public bool HasSubclassOf(Type type)
        {
            if (components == null || type == null)
                return false;
            for (int i = 0; i < components.Count; i++)
            {
                var c = components[i];
                if (c != null && type.IsAssignableFrom(c.GetType()))
                    return true;
            }
            return false;
        }

        public bool TryGet<T>(out T component) where T : VolumeComponent => TryGet(typeof(T), out component);

        public bool TryGet<T>(Type type, out T component) where T : VolumeComponent
        {
            component = null;
            if (components == null || type == null)
                return false;
            for (int i = 0; i < components.Count; i++)
            {
                var c = components[i];
                if (c != null && c.GetType() == type)
                {
                    component = (T)c;
                    return true;
                }
            }
            return false;
        }

        public bool TryGetSubclassOf<T>(Type type, out T component) where T : VolumeComponent
        {
            component = null;
            if (components == null || type == null)
                return false;
            for (int i = 0; i < components.Count; i++)
            {
                var c = components[i];
                if (c != null && type.IsAssignableFrom(c.GetType()))
                {
                    component = (T)c;
                    return true;
                }
            }
            return false;
        }

        public bool TryGetAllSubclassOf<T>(Type type, List<T> result) where T : VolumeComponent
        {
            if (result == null || components == null || type == null)
                return false;
            int before = result.Count;
            for (int i = 0; i < components.Count; i++)
            {
                var c = components[i];
                if (c != null && type.IsAssignableFrom(c.GetType()))
                    result.Add((T)c);
            }
            return result.Count > before;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                if (components != null)
                {
                    for (int i = 0; i < components.Count; i++)
                    {
                        if (components[i] != null)
                            hash = hash * 23 + components[i].GetHashCode();
                    }
                }
                return hash;
            }
        }
    }

    public partial class Volume
    {
        private VolumeProfile m_InternalProfile;
        private bool m_OwnsInternalProfile;
        private int m_PreviousLayer = -1;
        private float m_PreviousPriority;
        private readonly List<Collider> m_Colliders = new List<Collider>();

        public Volume()
        {
            m_IsGlobal = true;
            priority = 0f;
            blendDistance = 0f;
            weight = 1f;
        }

        public bool isGlobal
        {
            get => m_IsGlobal;
            set => m_IsGlobal = value;
        }

        internal VolumeProfile profileRef => m_InternalProfile != null ? m_InternalProfile : sharedProfile;

        public VolumeProfile profile
        {
            get
            {
                if (m_InternalProfile == null && sharedProfile != null)
                {
                    m_InternalProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                    m_InternalProfile.name = sharedProfile.name + " (Instance)";
                    m_OwnsInternalProfile = true;
                    var srcComps = sharedProfile.components;
                    if (srcComps != null)
                    {
                        for (int i = 0; i < srcComps.Count; i++)
                        {
                            var sc = srcComps[i];
                            if (sc != null)
                            {
                                var clone = UnityEngine.Object.Instantiate(sc);
                                clone.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                                m_InternalProfile.components.Add(clone);
                            }
                        }
                    }
                }
                return m_InternalProfile;
            }
            set
            {
                m_InternalProfile = value;
                m_OwnsInternalProfile = false;
            }
        }

        public List<Collider> colliders
        {
            get
            {
                if (!isGlobal)
                    GetComponents(m_Colliders);
                return m_Colliders;
            }
        }

        public bool HasInstantiatedProfile() => m_InternalProfile != null;

        private void OnEnable()
        {
            m_PreviousLayer = gameObject.layer;
            m_PreviousPriority = priority;
            VolumeManager.instance.Register(this, m_PreviousLayer);
            GetComponents(m_Colliders);
        }

        private void OnDisable()
        {
            VolumeManager.instance.Unregister(this, m_PreviousLayer);
            m_PreviousLayer = -1;
        }

        private void Update()
        {
            int curLayer = gameObject.layer;
            if (curLayer != m_PreviousLayer)
            {
                VolumeManager.instance.UpdateVolumeLayer(this, m_PreviousLayer, curLayer);
                m_PreviousLayer = curLayer;
            }
            if (priority != m_PreviousPriority)
            {
                VolumeManager.instance.SetLayerDirty(curLayer);
                m_PreviousPriority = priority;
            }
        }

        private void OnValidate()
        {
            blendDistance = Mathf.Max(blendDistance, 0f);
        }

        private void OnDestroy()
        {
            if (m_OwnsInternalProfile && m_InternalProfile != null)
            {
                var comps = m_InternalProfile.components;
                if (comps != null)
                {
                    for (int i = 0; i < comps.Count; i++)
                        CoreUtils.Destroy(comps[i]);
                }
                CoreUtils.Destroy(m_InternalProfile);
            }
            m_InternalProfile = null;
            m_OwnsInternalProfile = false;
        }
    }

    public sealed partial class VolumeStack : IDisposable
    {
        internal readonly Dictionary<Type, VolumeComponent> components = new Dictionary<Type, VolumeComponent>();
        internal VolumeComponent[] m_ComponentArray = Array.Empty<VolumeComponent>();
        internal VolumeComponent[] m_DefaultArray = Array.Empty<VolumeComponent>();
        internal int m_DefaultsGeneration;
        private bool m_IsValid;

        internal VolumeStack() { }

        public bool isValid => m_IsValid;

        internal void Reload(VolumeComponent[] defaultStates, int generation = 0)
        {
            Clear();
            int count = defaultStates != null ? defaultStates.Length : 0;
            m_ComponentArray = new VolumeComponent[count];
            m_DefaultArray = defaultStates ?? Array.Empty<VolumeComponent>();
            m_DefaultsGeneration = generation;
            for (int i = 0; i < count; i++)
            {
                var def = defaultStates[i];
                var t = def.GetType();
                var inst = (VolumeComponent)ScriptableObject.CreateInstance(t);
                inst.hideFlags = HideFlags.HideAndDontSave;
                inst.FindParameters();
                def.CopyDefaultsTo(inst);
                m_ComponentArray[i] = inst;
                components[t] = inst;
            }
            m_IsValid = true;
        }

        internal void ResetToDefaults()
        {
            var comps = m_ComponentArray;
            var defs = m_DefaultArray;
            int count = comps.Length < defs.Length ? comps.Length : defs.Length;
            for (int i = 0; i < count; i++)
            {
                defs[i].CopyDefaultsTo(comps[i]);
            }
        }

        public T GetComponent<T>() where T : VolumeComponent => (T)GetComponent(typeof(T));

        public VolumeComponent GetComponent(Type type)
        {
            if (type == null || !m_IsValid)
                return null;
            components.TryGetValue(type, out var comp);
            return comp;
        }

        internal void Clear()
        {
            for (int i = 0; i < m_ComponentArray.Length; i++)
            {
                if (m_ComponentArray[i] != null)
                    CoreUtils.Destroy(m_ComponentArray[i]);
            }
            m_ComponentArray = Array.Empty<VolumeComponent>();
            m_DefaultArray = Array.Empty<VolumeComponent>();
            components.Clear();
            m_IsValid = false;
        }

        public void Dispose()
        {
            Clear();
        }
    }

    public sealed partial class VolumeManager
    {
        private static readonly Lazy<VolumeManager> s_Instance = new Lazy<VolumeManager>(() => new VolumeManager());
        public static VolumeManager instance => s_Instance.Value;

        private sealed class VolumePriorityComparer : IComparer<Volume>
        {
            public int Compare(Volume x, Volume y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x == null) return -1;
                if (y == null) return 1;
                return x.priority.CompareTo(y.priority);
            }
        }

        private static readonly VolumePriorityComparer s_PriorityComparer = new VolumePriorityComparer();

        private const int k_MaxLayerCount = 32;
        private readonly List<Volume>[] m_VolumesByLayer = new List<Volume>[k_MaxLayerCount];
        private readonly bool[] m_LayerDirty = new bool[k_MaxLayerCount];
        private readonly List<Volume> m_TempVolumes = new List<Volume>(32);
        private readonly List<Collider> m_TempColliders = new List<Collider>(8);
        private readonly List<VolumeProfile> m_CustomDefaultProfiles = new List<VolumeProfile>();
        private readonly Dictionary<Type, VolumeComponent> m_DefaultComponentMap = new Dictionary<Type, VolumeComponent>();
        private VolumeComponent[] m_DefaultComponents = Array.Empty<VolumeComponent>();
        private int m_DefaultsGeneration;
        private Type[] m_BaseComponentTypeArray = Array.Empty<Type>();
        private ReadOnlyCollection<VolumeProfile> m_CustomDefaultProfilesRO;

        private VolumeManager()
        {
            for (int i = 0; i < k_MaxLayerCount; i++)
                m_VolumesByLayer[i] = new List<Volume>();
            m_CustomDefaultProfilesRO = new ReadOnlyCollection<VolumeProfile>(m_CustomDefaultProfiles);
        }

        public bool isInitialized { get; private set; }
        public VolumeStack stack { get; set; }
        public Type[] baseComponentTypeArray => m_BaseComponentTypeArray;
        public IEnumerable<Type> baseComponentTypes => m_BaseComponentTypeArray;
        public VolumeProfile globalDefaultProfile { get; private set; }
        public VolumeProfile qualityDefaultProfile { get; private set; }
        public ReadOnlyCollection<VolumeProfile> customDefaultProfiles => m_CustomDefaultProfilesRO;

        public void Initialize(VolumeProfile globalDefaultVolumeProfile = null, VolumeProfile qualityDefaultVolumeProfile = null)
        {
            if (isInitialized)
                Deinitialize();

            globalDefaultProfile = globalDefaultVolumeProfile;
            qualityDefaultProfile = qualityDefaultVolumeProfile;

            var allTypes = CoreUtils.GetAllTypesDerivedFrom<VolumeComponent>();
            var currentRpAssetType = GraphicsSettings.defaultRenderPipeline != null
                ? GraphicsSettings.defaultRenderPipeline.GetType()
                : null;

            var filtered = new List<Type>();
            foreach (var t in allTypes)
            {
                if (t == null || t.IsAbstract || t.ContainsGenericParameters)
                    continue;
                if (currentRpAssetType == null)
                {
                    if (t.IsDefined(typeof(SupportedOnRenderPipelineAttribute), inherit: true))
                        continue;
                }
                else if (!SupportedOnRenderPipelineAttribute.IsTypeSupportedOnRenderPipeline(t, currentRpAssetType))
                {
                    continue;
                }
                filtered.Add(t);
            }
            m_BaseComponentTypeArray = filtered.ToArray();

            RebuildDefaultStates();

            isInitialized = true;
            stack = CreateStack();
        }

        public void Deinitialize()
        {
            if (stack != null)
            {
                DestroyStack(stack);
                stack = null;
            }
            ClearDefaultStates();
            m_BaseComponentTypeArray = Array.Empty<Type>();
            globalDefaultProfile = null;
            qualityDefaultProfile = null;
            m_CustomDefaultProfiles.Clear();
            isInitialized = false;
        }

        private void ClearDefaultStates()
        {
            for (int i = 0; i < m_DefaultComponents.Length; i++)
            {
                if (m_DefaultComponents[i] != null)
                    CoreUtils.Destroy(m_DefaultComponents[i]);
            }
            m_DefaultComponents = Array.Empty<VolumeComponent>();
            m_DefaultComponentMap.Clear();
        }

        private void RebuildDefaultStates()
        {
            ClearDefaultStates();
            int count = m_BaseComponentTypeArray.Length;
            m_DefaultComponents = new VolumeComponent[count];
            for (int i = 0; i < count; i++)
            {
                var t = m_BaseComponentTypeArray[i];
                var def = (VolumeComponent)ScriptableObject.CreateInstance(t);
                def.hideFlags = HideFlags.HideAndDontSave;
                def.FindParameters();
                def.SetAllOverridesTo(false);
                m_DefaultComponents[i] = def;
                m_DefaultComponentMap[t] = def;
            }

            ApplyDefaultProfile(globalDefaultProfile);
            ApplyDefaultProfile(qualityDefaultProfile);
            for (int i = 0; i < m_CustomDefaultProfiles.Count; i++)
                ApplyDefaultProfile(m_CustomDefaultProfiles[i]);
            m_DefaultsGeneration++;
        }

        private void ApplyDefaultProfile(VolumeProfile profile)
        {
            if (profile == null || profile.components == null)
                return;
            var comps = profile.components;
            for (int i = 0; i < comps.Count; i++)
            {
                var c = comps[i];
                if (c != null && c.active && m_DefaultComponentMap.TryGetValue(c.GetType(), out var target))
                {
                    c.Override(target, 1.0f);
                    target.SetAllOverridesTo(false);
                }
            }
        }

        public void SetGlobalDefaultProfile(VolumeProfile profile)
        {
            globalDefaultProfile = profile;
            if (isInitialized)
            {
                RebuildDefaultStates();
                stack?.Reload(m_DefaultComponents, m_DefaultsGeneration);
            }
        }

        public void SetQualityDefaultProfile(VolumeProfile profile)
        {
            qualityDefaultProfile = profile;
            if (isInitialized)
            {
                RebuildDefaultStates();
                stack?.Reload(m_DefaultComponents, m_DefaultsGeneration);
            }
        }

        public void SetCustomDefaultProfiles(List<VolumeProfile> profiles)
        {
            m_CustomDefaultProfiles.Clear();
            if (profiles != null)
                m_CustomDefaultProfiles.AddRange(profiles);
            if (isInitialized)
            {
                RebuildDefaultStates();
                stack?.Reload(m_DefaultComponents, m_DefaultsGeneration);
            }
        }

        public void CheckDefaultVolumeState()
        {
            if (isInitialized)
            {
                RebuildDefaultStates();
                stack?.Reload(m_DefaultComponents, m_DefaultsGeneration);
            }
        }

        public void OnVolumeProfileChanged(VolumeProfile profile)
        {
            if (profile == null) return;
            if (profile == globalDefaultProfile || profile == qualityDefaultProfile || m_CustomDefaultProfiles.Contains(profile))
                CheckDefaultVolumeState();
        }

        public void OnVolumeComponentChanged(VolumeComponent component) { }

        public VolumeComponent GetVolumeComponentDefaultState(Type volumeComponentType)
        {
            if (volumeComponentType == null)
                return null;
            m_DefaultComponentMap.TryGetValue(volumeComponentType, out var comp);
            return comp;
        }

        public VolumeStack CreateStack()
        {
            if (!isInitialized)
                Initialize();
            var s = new VolumeStack();
            s.Reload(m_DefaultComponents, m_DefaultsGeneration);
            return s;
        }

        public void ResetMainStack()
        {
            stack?.Reload(m_DefaultComponents, m_DefaultsGeneration);
        }

        public void DestroyStack(VolumeStack stack)
        {
            stack?.Dispose();
        }

        public void Register(Volume volume) => Register(volume, volume != null ? volume.gameObject.layer : 0);

        public void Register(Volume volume, int layer)
        {
            if (volume == null || (uint)layer >= k_MaxLayerCount)
                return;
            var list = m_VolumesByLayer[layer];
            if (!list.Contains(volume))
                list.Add(volume);
            m_LayerDirty[layer] = true;
        }

        public void Unregister(Volume volume) => Unregister(volume, volume != null ? volume.gameObject.layer : -1);

        public void Unregister(Volume volume, int layer)
        {
            if (ReferenceEquals(volume, null))
                return;
            bool removed = false;
            if ((uint)layer < k_MaxLayerCount)
            {
                removed = m_VolumesByLayer[layer].Remove(volume);
                if (removed)
                    m_LayerDirty[layer] = true;
            }
            if (!removed)
            {
                for (int i = 0; i < k_MaxLayerCount; i++)
                {
                    if (m_VolumesByLayer[i].Remove(volume))
                        m_LayerDirty[i] = true;
                }
            }
        }

        internal void UpdateVolumeLayer(Volume volume, int prevLayer, int newLayer)
        {
            Unregister(volume, prevLayer);
            Register(volume, newLayer);
        }

        internal void SetLayerDirty(int layer)
        {
            if ((uint)layer < k_MaxLayerCount)
                m_LayerDirty[layer] = true;
        }

        public void CheckStack(VolumeStack stack)
        {
            if (stack != null && isInitialized && (!stack.isValid || stack.m_DefaultsGeneration != m_DefaultsGeneration))
                stack.Reload(m_DefaultComponents, m_DefaultsGeneration);
        }

        public void Update(Transform trigger, LayerMask layerMask) => Update(stack, trigger, layerMask);

        public void Update(VolumeStack stack, Transform trigger, LayerMask layerMask)
        {
            if (!isInitialized)
                Initialize();
            if (stack == null || !stack.isValid)
                return;
            if (stack.m_DefaultsGeneration != m_DefaultsGeneration)
                stack.Reload(m_DefaultComponents, m_DefaultsGeneration);

            stack.ResetToDefaults();

            var volumes = GrabVolumesZeroAlloc(layerMask);
            bool hasTrigger = trigger != null;
            Vector3 triggerPos = hasTrigger ? trigger.position : Vector3.zero;

            int volCount = volumes.Count;
            for (int i = 0; i < volCount; i++)
            {
                var vol = volumes[i];
                if (vol == null || !vol.enabled || vol.weight <= 0f)
                    continue;

                var profile = vol.profileRef;
                if (profile == null)
                    continue;
                var profileComps = profile.components;
                if (profileComps == null || profileComps.Count == 0)
                    continue;

                float weight = Mathf.Clamp01(vol.weight);
                float interpFactor;

                if (vol.isGlobal)
                {
                    interpFactor = weight;
                }
                else
                {
                    if (!hasTrigger)
                        continue;

                    m_TempColliders.Clear();
                    vol.GetComponents(m_TempColliders);
                    int colCount = m_TempColliders.Count;
                    if (colCount == 0)
                        continue;

                    float minDistSqr = float.PositiveInfinity;
                    for (int c = 0; c < colCount; c++)
                    {
                        var col = m_TempColliders[c];
                        if (col == null || !col.enabled)
                            continue;
                        Vector3 closest = col.ClosestPoint(triggerPos);
                        float d2 = (closest - triggerPos).sqrMagnitude;
                        if (d2 < minDistSqr)
                            minDistSqr = d2;
                    }

                    float blendDist = vol.blendDistance > 0f ? vol.blendDistance : 0f;
                    float blendDistSqr = blendDist * blendDist;
                    if (minDistSqr > blendDistSqr)
                        continue;

                    if (blendDistSqr > 0f)
                        interpFactor = (1.0f - (minDistSqr / blendDistSqr)) * weight;
                    else
                        interpFactor = weight;
                }

                if (interpFactor <= 0f)
                    continue;

                int compCount = profileComps.Count;
                for (int j = 0; j < compCount; j++)
                {
                    var comp = profileComps[j];
                    if (comp == null || !comp.active)
                        continue;
                    var target = stack.GetComponent(comp.GetType());
                    if (target != null)
                        comp.Override(target, interpFactor);
                }
            }
        }

        private List<Volume> GrabVolumesZeroAlloc(LayerMask mask)
        {
            m_TempVolumes.Clear();
            int maskBits = mask.value;
            if (maskBits == 0)
                return m_TempVolumes;

            int matchedLayers = 0;
            for (int layer = 0; layer < k_MaxLayerCount; layer++)
            {
                if ((maskBits & (1 << layer)) == 0)
                    continue;
                var list = m_VolumesByLayer[layer];
                if (list.Count == 0)
                    continue;

                // Compact null/destroyed entries forward without reversing sorted order
                int writeIdx = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    var v = list[i];
                    if (v != null)
                        list[writeIdx++] = v;
                }
                if (writeIdx < list.Count)
                    list.RemoveRange(writeIdx, list.Count - writeIdx);
                if (list.Count == 0)
                    continue;

                if (m_LayerDirty[layer])
                {
                    if (list.Count > 1)
                        list.Sort(s_PriorityComparer);
                    m_LayerDirty[layer] = false;
                }

                matchedLayers++;
                for (int i = 0; i < list.Count; i++)
                    m_TempVolumes.Add(list[i]);
            }

            // Only sort across layers when multiple layers contributed (O(N log N), 0 B alloc)
            if (matchedLayers > 1 && m_TempVolumes.Count > 1)
                m_TempVolumes.Sort(s_PriorityComparer);

            return m_TempVolumes;
        }

        public Volume[] GetVolumes(LayerMask layerMask)
        {
            var list = GrabVolumesZeroAlloc(layerMask);
            if (list.Count == 0)
                return Array.Empty<Volume>();
            var arr = new Volume[list.Count];
            for (int i = 0; i < list.Count; i++)
                arr[i] = list[i];
            return arr;
        }

        public bool IsComponentActiveInMask<T>(LayerMask layerMask) where T : VolumeComponent
        {
            var list = GrabVolumesZeroAlloc(layerMask);
            for (int i = 0; i < list.Count; i++)
            {
                var vol = list[i];
                if (vol == null || !vol.enabled || vol.weight <= 0f)
                    continue;
                var prof = vol.profileRef;
                if (prof != null && prof.TryGet<T>(out var comp) && comp.active)
                    return true;
            }
            return false;
        }
    }
}
