// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal static class Util
    {
        internal static T[] Fill<T>(T value, int count)
        {
            if (count <= 0)
                return Array.Empty<T>();

            var array = new T[count];
            for (int i = 0; i < count; i++)
                array[i] = value;
            return array;
        }

        internal static T[] Fill<T>(Func<int, T> constructor, int count)
        {
            if (count <= 0)
                return Array.Empty<T>();

            var array = new T[count];
            for (int i = 0; i < count; i++)
                array[i] = constructor(i);
            return array;
        }

        internal static T[] Duplicate<T>(T[] array)
        {
            if (array == null)
                return null;
            var copy = new T[array.Length];
            Array.Copy(array, copy, array.Length);
            return copy;
        }

        internal static Dictionary<K, V> SetValuesAsDictionary<T, K, V>(
            IEnumerable<T> source,
            Func<T, K> keySelector,
            Func<T, V> valueSelector)
        {
            var dict = new Dictionary<K, V>();
            if (source == null)
                return dict;

            foreach (var item in source)
                dict[keySelector(item)] = valueSelector(item);
            return dict;
        }

        internal static Mesh GetMesh(this GameObject go)
        {
            if (go == null)
                return null;

            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                return mf.sharedMesh;

            var smr = go.GetComponent<SkinnedMeshRenderer>();
            if (smr != null && smr.sharedMesh != null)
                return smr.sharedMesh;

            return null;
        }

        internal static List<Material> GetMaterials(this GameObject go)
        {
            var result = new List<Material>();
            if (go == null)
                return result;

            var renderers = go.GetComponents<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                if (mats == null)
                    continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null)
                        result.Add(mats[m]);
                }
            }
            return result;
        }

        internal static bool IsValid<T>(this T target) where T : IValid
        {
            return target != null && target.IsValid();
        }

        internal static string IncrementPrefix(string prefix, string name)
        {
            if (string.IsNullOrEmpty(name))
                return prefix + "0";

            if (name.StartsWith(prefix, StringComparison.Ordinal))
            {
                string suffix = name.Substring(prefix.Length);
                if (int.TryParse(suffix, out int num))
                    return prefix + (num + 1);
            }
            return prefix + name;
        }

        internal static Color32 Lerp(Color32 lhs, Color32 rhs, ColorMask mask, float alpha)
        {
            float t = Mathf.Clamp01(alpha);
            return new Color32(
                mask.r ? (byte)Mathf.RoundToInt(lhs.r * (1f - t) + rhs.r * t) : lhs.r,
                mask.g ? (byte)Mathf.RoundToInt(lhs.g * (1f - t) + rhs.g * t) : lhs.g,
                mask.b ? (byte)Mathf.RoundToInt(lhs.b * (1f - t) + rhs.b * t) : lhs.b,
                mask.a ? (byte)Mathf.RoundToInt(lhs.a * (1f - t) + rhs.a * t) : lhs.a);
        }

        internal static Color32 Lerp(Color32 lhs, Color32 rhs, float alpha)
        {
            float t = Mathf.Clamp01(alpha);
            return new Color32(
                (byte)Mathf.RoundToInt(lhs.r * (1f - t) + rhs.r * t),
                (byte)Mathf.RoundToInt(lhs.g * (1f - t) + rhs.g * t),
                (byte)Mathf.RoundToInt(lhs.b * (1f - t) + rhs.b * t),
                (byte)Mathf.RoundToInt(lhs.a * (1f - t) + rhs.a * t));
        }

        internal static AnimationCurve ClampAnimationKeys(AnimationCurve curve, float firstKeyTime, float firstKeyValue, float secondKeyTime, float secondKeyValue)
        {
            if (curve == null)
                return AnimationCurve.Linear(firstKeyTime, firstKeyValue, secondKeyTime, secondKeyValue);

            var keys = curve.keys;
            if (keys == null || keys.Length < 2)
                return AnimationCurve.Linear(firstKeyTime, firstKeyValue, secondKeyTime, secondKeyValue);

            keys[0].time = firstKeyTime;
            keys[0].value = firstKeyValue;
            keys[keys.Length - 1].time = secondKeyTime;
            keys[keys.Length - 1].value = secondKeyValue;
            curve.keys = keys;
            return curve;
        }

        internal static string ToString<T>(this IEnumerable<T> enumerable, string delim)
        {
            if (enumerable == null)
                return string.Empty;

            var sb = new StringBuilder();
            bool first = true;
            foreach (var item in enumerable)
            {
                if (!first)
                    sb.Append(delim);
                sb.Append(item);
                first = false;
            }
            return sb.ToString();
        }
    }
}
