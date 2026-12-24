using System;
using System.Collections.Generic;

namespace UnityEngine.Animations.Rigging
{
    [Obsolete("PropertyUtils is deprecated. Use ConstraintsUtils instead. (UnityUpgradable) -> ConstraintsUtils")]
    public static class PropertyUtils
    {
        public static string ConstructConstraintDataPropertyName(string property)
        {
            return ConstraintsUtils.ConstructConstraintDataPropertyName(property);
        }

        public static string ConstructCustomPropertyName(Component component, string property)
        {
            return ConstraintsUtils.ConstructCustomPropertyName(component, property);
        }
    }

    public static class ConstraintsUtils
    {
        public static Transform[] ExtractChain(Transform root, Transform tip)
        {
            if (root == null || tip == null || !tip.IsChildOf(root))
                return Array.Empty<Transform>();

            var chain = new List<Transform>();
            Transform current = tip;
            while (current != null && current != root)
            {
                chain.Add(current);
                current = current.parent;
            }
            if (current != root)
                return Array.Empty<Transform>();

            chain.Add(root);
            chain.Reverse();
            return chain.ToArray();
        }

        public static float[] ExtractLengths(Transform[] chain)
        {
            if (chain == null || chain.Length == 0)
                return Array.Empty<float>();

            float[] lengths = new float[chain.Length];
            lengths[0] = 0f;
            for (int i = 1; i < chain.Length; i++)
                lengths[i] = chain[i].localPosition.magnitude;
            return lengths;
        }

        public static float[] ExtractSteps(Transform[] chain)
        {
            if (chain == null || chain.Length == 0)
                return Array.Empty<float>();

            float[] lengths = ExtractLengths(chain);
            float totalLength = 0f;
            for (int i = 1; i < lengths.Length; i++)
                totalLength += lengths[i];

            float[] steps = new float[chain.Length];
            if (totalLength <= 0f)
            {
                float denom = chain.Length > 1 ? chain.Length - 1 : 1f;
                for (int i = 0; i < steps.Length; i++)
                    steps[i] = i / denom;
                return steps;
            }

            float cumulative = 0f;
            steps[0] = 0f;
            for (int i = 1; i < steps.Length; i++)
            {
                cumulative += lengths[i];
                steps[i] = cumulative / totalLength;
            }
            steps[steps.Length - 1] = 1f;
            return steps;
        }

        public static string ConstructConstraintDataPropertyName(string property)
        {
            return "m_Data." + property;
        }

        public static string ConstructCustomPropertyName(Component component, string property)
        {
#if UNITY_6000_3_OR_NEWER
            return component.transform.GetEntityId() + "/" + component.GetType() + "/" + property;
#else
            return component.transform.GetInstanceID() + "/" + component.GetType() + "/" + property;
#endif
        }
    }
}
