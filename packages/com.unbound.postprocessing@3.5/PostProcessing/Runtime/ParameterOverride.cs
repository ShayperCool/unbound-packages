using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public abstract class ParameterOverride
    {
        public bool overrideState;

        internal abstract void Interp(ParameterOverride from, ParameterOverride to, float t);
        internal abstract void SetValue(ParameterOverride parameter);
        public abstract int GetHash();

        public T GetValue<T>()
        {
            return ((ParameterOverride<T>)this).value;
        }

        protected internal virtual void OnEnable()
        {
        }

        protected internal virtual void OnDisable()
        {
        }
    }

    [Serializable]
    public class ParameterOverride<T> : ParameterOverride
    {
        public T value;

        public ParameterOverride()
            : this(default(T), false)
        {
        }

        public ParameterOverride(T value)
            : this(value, false)
        {
        }

        public ParameterOverride(T value, bool overrideState)
        {
            this.value = value;
            this.overrideState = overrideState;
        }

        internal override void Interp(ParameterOverride from, ParameterOverride to, float t)
        {
            Interp(from.GetValue<T>(), to.GetValue<T>(), t);
        }

        public virtual void Interp(T from, T to, float t)
        {
            value = t > 0f ? to : from;
        }

        public void Override(T x)
        {
            overrideState = true;
            value = x;
        }

        internal override void SetValue(ParameterOverride parameter)
        {
            value = parameter.GetValue<T>();
        }

        public override int GetHash()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + overrideState.GetHashCode();
                hash = hash * 23 + value.GetHashCode();
                return hash;
            }
        }

        public static implicit operator T(ParameterOverride<T> prop)
        {
            return prop.value;
        }
    }

    [Serializable]
    public sealed class FloatParameter : ParameterOverride<float>
    {
        public override void Interp(float from, float to, float t)
        {
            value = from + (to - from) * t;
        }
    }

    [Serializable]
    public sealed class IntParameter : ParameterOverride<int>
    {
        public override void Interp(int from, int to, float t)
        {
            value = from + (int)((to - from) * t);
        }
    }

    [Serializable]
    public sealed class BoolParameter : ParameterOverride<bool>
    {
    }

    [Serializable]
    public sealed class ColorParameter : ParameterOverride<Color>
    {
        public override void Interp(Color from, Color to, float t)
        {
            value.r = from.r + (to.r - from.r) * t;
            value.g = from.g + (to.g - from.g) * t;
            value.b = from.b + (to.b - from.b) * t;
            value.a = from.a + (to.a - from.a) * t;
        }

        public static implicit operator Vector4(ColorParameter prop)
        {
            return prop.value;
        }
    }

    [Serializable]
    public sealed class Vector2Parameter : ParameterOverride<Vector2>
    {
        public override void Interp(Vector2 from, Vector2 to, float t)
        {
            value.x = from.x + (to.x - from.x) * t;
            value.y = from.y + (to.y - from.y) * t;
        }

        public static implicit operator Vector3(Vector2Parameter prop)
        {
            return prop.value;
        }

        public static implicit operator Vector4(Vector2Parameter prop)
        {
            return prop.value;
        }
    }

    [Serializable]
    public sealed class Vector3Parameter : ParameterOverride<Vector3>
    {
        public override void Interp(Vector3 from, Vector3 to, float t)
        {
            value.x = from.x + (to.x - from.x) * t;
            value.y = from.y + (to.y - from.y) * t;
            value.z = from.z + (to.z - from.z) * t;
        }

        public static implicit operator Vector2(Vector3Parameter prop)
        {
            return prop.value;
        }

        public static implicit operator Vector4(Vector3Parameter prop)
        {
            return prop.value;
        }
    }

    [Serializable]
    public sealed class Vector4Parameter : ParameterOverride<Vector4>
    {
        public override void Interp(Vector4 from, Vector4 to, float t)
        {
            value.x = from.x + (to.x - from.x) * t;
            value.y = from.y + (to.y - from.y) * t;
            value.z = from.z + (to.z - from.z) * t;
            value.w = from.w + (to.w - from.w) * t;
        }

        public static implicit operator Vector2(Vector4Parameter prop)
        {
            return prop.value;
        }

        public static implicit operator Vector3(Vector4Parameter prop)
        {
            return prop.value;
        }
    }

    public enum TextureParameterDefault
    {
        None = 0,
        Black = 1,
        White = 2,
        Transparent = 3,
        Lut2D = 4
    }

    [Serializable]
    public sealed class TextureParameter : ParameterOverride<Texture>
    {
        public TextureParameterDefault defaultState = TextureParameterDefault.Black;

        public override void Interp(Texture from, Texture to, float t)
        {
            if (from == null && to == null)
            {
                value = null;
                return;
            }

            if (from != null && to != null)
            {
                value = TextureLerper.instance.Lerp(from, to, t);
                return;
            }

            if (defaultState == TextureParameterDefault.Lut2D)
            {
                var nonNull = from != null ? from : to;
                var lut = RuntimeUtilities.GetLutStrip(nonNull.height);
                value = from == null
                    ? TextureLerper.instance.Lerp(lut, to, t)
                    : TextureLerper.instance.Lerp(from, lut, t);
                return;
            }

            Color fallbackColor;
            switch (defaultState)
            {
                case TextureParameterDefault.Black:
                    fallbackColor = Color.black;
                    break;
                case TextureParameterDefault.White:
                    fallbackColor = Color.white;
                    break;
                case TextureParameterDefault.Transparent:
                    fallbackColor = Color.clear;
                    break;
                default:
                    base.Interp(from, to, t);
                    return;
            }

            if (from == null)
                value = TextureLerper.instance.Lerp(to, fallbackColor, 1f - t);
            else
                value = TextureLerper.instance.Lerp(from, fallbackColor, t);
        }
    }

    [Serializable]
    public sealed class SplineParameter : ParameterOverride<Spline>
    {
        protected internal override void OnEnable()
        {
            if (value != null)
                value.Cache(int.MinValue);
        }

        internal override void SetValue(ParameterOverride parameter)
        {
            var src = parameter.GetValue<Spline>();
            if (src == null)
            {
                value = null;
                return;
            }

            int frame = Time.renderedFrameCount;
            src.Cache(frame);
            if (value == null || ReferenceEquals(value, src))
                value = src.CreateEmptyClone();
            if (value.cachedData == null || value.cachedData.Length != Spline.k_Precision)
                value.cachedData = new float[Spline.k_Precision];

            float[] dst = value.cachedData;
            float[] srcData = src.cachedData;
            if (srcData != null && srcData.Length == Spline.k_Precision)
            {
                for (int i = 0; i < Spline.k_Precision; i++)
                    dst[i] = srcData[i];
            }
            value.MarkCached(frame);
        }

        public override void Interp(Spline from, Spline to, float t)
        {
            if (from == null || to == null)
            {
                base.Interp(from, to, t);
                return;
            }

            int frame = Time.renderedFrameCount;
            from.Cache(frame);
            to.Cache(frame);

            if (value == null)
                value = from.CreateEmptyClone();
            if (value.cachedData == null || value.cachedData.Length != Spline.k_Precision)
                value.cachedData = new float[Spline.k_Precision];

            float[] dst = value.cachedData;
            float[] srcFrom = from.cachedData;
            float[] srcTo = to.cachedData;
            for (int i = 0; i < Spline.k_Precision; i++)
            {
                float a = srcFrom[i];
                dst[i] = a + (srcTo[i] - a) * t;
            }
            value.MarkCached(frame);
        }
    }
}
