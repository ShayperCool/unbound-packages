using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections;

namespace UnityEngine.Animations.Rigging
{
    internal class SyncSceneToStreamLayer
    {
        private RigSyncSceneToStreamJob m_Job;
        private int[] m_ValidLayerIndices;
        private bool m_IsInitialized;

        public RigSyncSceneToStreamJob job => m_Job;
        public bool isInitialized => m_IsInitialized;

        private struct SyncedPropertyDesc
        {
            public Component component;
            public string propertyName;
            public bool isInt;
        }

        public bool Initialize(Animator animator, IList<IRigLayer> layers)
        {
            Reset();

            if (animator == null || layers == null)
                return false;

            Transform avatarRoot = animator.avatarRoot;
            var seenTransformIds = new HashSet<int>();
            var syncedTransforms = new List<Transform>();
            var floatProps = new List<SyncedPropertyDesc>();
            var intProps = new List<SyncedPropertyDesc>();

            var validLayerIndices = new List<int>();
            var validRigs = new List<Rig>();
            var rigConstraintCounts = new List<int>();
            var validConstraints = new List<Component>();

            // Collect RigTransform markers under animator
            var rigTransforms = animator.GetComponentsInChildren<RigTransform>(true);
            for (int i = 0; i < rigTransforms.Length; i++)
            {
                if (rigTransforms[i] != null)
                    TryAddTransform(rigTransforms[i].transform, avatarRoot, seenTransformIds, syncedTransforms);
            }

            // Collect valid layers, weights, and [SyncSceneToStream] fields
            for (int i = 0; i < layers.Count; i++)
            {
                IRigLayer layer = layers[i];
                if (layer == null || !layer.IsValid() || layer.constraints == null || layer.constraints.Length == 0)
                    continue;

                validLayerIndices.Add(i);
                validRigs.Add(layer.rig);
                int layerConstraintCount = 0;

                IRigConstraint[] constraints = layer.constraints;
                for (int c = 0; c < constraints.Length; c++)
                {
                    IRigConstraint constraint = constraints[c];
                    if (constraint == null || constraint.component == null)
                        continue;

                    validConstraints.Add(constraint.component);
                    layerConstraintCount++;

                    IAnimationJobData data = constraint.data;
                    if (data != null)
                    {
                        CollectSyncedFields(
                            data,
                            data.GetType(),
                            "m_Data",
                            constraint.component,
                            avatarRoot,
                            seenTransformIds,
                            syncedTransforms,
                            floatProps,
                            intProps,
                            false);
                    }
                }

                rigConstraintCounts.Add(layerConstraintCount);
            }

            if (validLayerIndices.Count == 0 && syncedTransforms.Count == 0)
                return false;

            m_ValidLayerIndices = validLayerIndices.ToArray();

            var job = default(RigSyncSceneToStreamJob);
            try
            {
                job.sceneTransforms = new NativeArray<TransformSceneHandle>(syncedTransforms.Count, Allocator.Persistent);
                job.streamTransforms = new NativeArray<TransformStreamHandle>(syncedTransforms.Count, Allocator.Persistent);

                job.sceneFloatProperties = new NativeArray<PropertySceneHandle>(floatProps.Count, Allocator.Persistent);
                job.streamFloatProperties = new NativeArray<PropertyStreamHandle>(floatProps.Count, Allocator.Persistent);
                job.floatPropertyBuffer = new NativeArray<float>(floatProps.Count, Allocator.Persistent);

                job.sceneIntProperties = new NativeArray<PropertySceneHandle>(intProps.Count, Allocator.Persistent);
                job.streamIntProperties = new NativeArray<PropertyStreamHandle>(intProps.Count, Allocator.Persistent);
                job.intPropertyBuffer = new NativeArray<int>(intProps.Count, Allocator.Persistent);

                job.rigWeightSceneProperties = new NativeArray<PropertySceneHandle>(validRigs.Count, Allocator.Persistent);
                job.rigWeightStreamProperties = new NativeArray<PropertyStreamHandle>(validRigs.Count, Allocator.Persistent);
                job.rigWeightBuffer = new NativeArray<float>(validRigs.Count, Allocator.Persistent);
                job.rigStates = new NativeArray<byte>(validRigs.Count, Allocator.Persistent);
                job.rigConstraintCounts = new NativeArray<int>(validRigs.Count, Allocator.Persistent);

                job.constraintWeightSceneProperties = new NativeArray<PropertySceneHandle>(validConstraints.Count, Allocator.Persistent);
                job.constraintWeightStreamProperties = new NativeArray<PropertyStreamHandle>(validConstraints.Count, Allocator.Persistent);
                job.modulatedConstraintWeightProperties = new NativeArray<PropertyStreamHandle>(validConstraints.Count, Allocator.Persistent);
                job.constraintWeightBuffer = new NativeArray<float>(validConstraints.Count, Allocator.Persistent);

                for (int i = 0; i < syncedTransforms.Count; i++)
                {
                    Transform t = syncedTransforms[i];
                    job.sceneTransforms[i] = animator.BindSceneTransform(t);
                    job.streamTransforms[i] = animator.BindStreamTransform(t);
                }

                for (int i = 0; i < floatProps.Count; i++)
                {
                    SyncedPropertyDesc p = floatProps[i];
                    Transform t = p.component.transform;
                    Type compType = p.component.GetType();
                    job.sceneFloatProperties[i] = animator.BindSceneProperty(t, compType, p.propertyName);
                    job.streamFloatProperties[i] = animator.BindStreamProperty(t, compType, p.propertyName);
                }

                for (int i = 0; i < intProps.Count; i++)
                {
                    SyncedPropertyDesc p = intProps[i];
                    Transform t = p.component.transform;
                    Type compType = p.component.GetType();
                    job.sceneIntProperties[i] = animator.BindSceneProperty(t, compType, p.propertyName);
                    job.streamIntProperties[i] = animator.BindStreamProperty(t, compType, p.propertyName);
                }

                for (int i = 0; i < validRigs.Count; i++)
                {
                    Rig rig = validRigs[i];
                    job.rigWeightSceneProperties[i] = animator.BindSceneProperty(rig.transform, typeof(Rig), "m_Weight");
                    job.rigWeightStreamProperties[i] = animator.BindStreamProperty(rig.transform, typeof(Rig), "m_Weight");
                    job.rigStates[i] = layers[m_ValidLayerIndices[i]].active ? (byte)1 : (byte)0;
                    job.rigConstraintCounts[i] = rigConstraintCounts[i];
                }

                for (int i = 0; i < validConstraints.Count; i++)
                {
                    Component comp = validConstraints[i];
                    Transform t = comp.transform;
                    Type compType = comp.GetType();
                    job.constraintWeightSceneProperties[i] = animator.BindSceneProperty(t, compType, "m_Weight");
                    job.constraintWeightStreamProperties[i] = animator.BindStreamProperty(t, compType, "m_Weight");
                    job.modulatedConstraintWeightProperties[i] = animator.BindCustomStreamProperty(
                        ConstraintsUtils.ConstructCustomPropertyName(comp, "m_Weight"),
                        CustomStreamPropertyType.Float);
                }
            }
            catch
            {
                job.Destroy();
                m_ValidLayerIndices = null;
                m_Job = default;
                m_IsInitialized = false;
                throw;
            }

            m_Job = job;
            m_IsInitialized = true;
            return true;
        }

        public void Update(IRigLayer[] layers)
        {
            if (!m_IsInitialized || m_ValidLayerIndices == null || layers == null)
                return;

            for (int i = 0; i < m_ValidLayerIndices.Length; i++)
            {
                int layerIdx = m_ValidLayerIndices[i];
                IRigLayer layer = layerIdx < layers.Length ? layers[layerIdx] : null;
                m_Job.rigStates[i] = (layer != null && layer.IsValid() && layer.active) ? (byte)1 : (byte)0;
            }
        }

        public void Reset()
        {
            if (m_IsInitialized)
                m_Job.Destroy();
            m_Job = default;
            m_ValidLayerIndices = null;
            m_IsInitialized = false;
        }

        private static void TryAddTransform(
            Transform transform,
            Transform avatarRoot,
            HashSet<int> seenIds,
            List<Transform> output)
        {
            if (transform == null || avatarRoot == null)
                return;
            if (!transform.IsChildOf(avatarRoot))
                return;

#if UNITY_6000_3_OR_NEWER
            int id = transform.GetEntityId().GetHashCode();
#else
            int id = transform.GetInstanceID();
#endif
            if (seenIds.Add(id))
                output.Add(transform);
        }

        private static void CollectSyncedFields(
            object container,
            Type containerType,
            string prefix,
            Component component,
            Transform avatarRoot,
            HashSet<int> seenTransformIds,
            List<Transform> syncedTransforms,
            List<SyncedPropertyDesc> floatProps,
            List<SyncedPropertyDesc> intProps,
            bool parentTagged)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo[] fields = containerType.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field.IsStatic || field.IsNotSerialized)
                    continue;

                bool hasAttr = parentTagged || field.IsDefined(typeof(SyncSceneToStreamAttribute), false);
                Type ft = field.FieldType;
                string path = prefix + "." + field.Name;

                if (hasAttr)
                {
                    if (ft == typeof(Transform))
                    {
                        var tr = field.GetValue(container) as Transform;
                        TryAddTransform(tr, avatarRoot, seenTransformIds, syncedTransforms);
                    }
                    else if (ft == typeof(Transform[]))
                    {
                        var arr = field.GetValue(container) as Transform[];
                        if (arr != null)
                        {
                            for (int k = 0; k < arr.Length; k++)
                                TryAddTransform(arr[k], avatarRoot, seenTransformIds, syncedTransforms);
                        }
                    }
                    else if (ft == typeof(List<Transform>))
                    {
                        var list = field.GetValue(container) as List<Transform>;
                        if (list != null)
                        {
                            for (int k = 0; k < list.Count; k++)
                                TryAddTransform(list[k], avatarRoot, seenTransformIds, syncedTransforms);
                        }
                    }
                    else if (ft == typeof(WeightedTransform))
                    {
                        var wt = (WeightedTransform)field.GetValue(container);
                        TryAddTransform(wt.transform, avatarRoot, seenTransformIds, syncedTransforms);
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".weight", isInt = false });
                    }
                    else if (ft == typeof(WeightedTransformArray))
                    {
                        var wta = (WeightedTransformArray)field.GetValue(container);
                        for (int k = 0; k < wta.Count; k++)
                        {
                            TryAddTransform(wta.GetTransform(k), avatarRoot, seenTransformIds, syncedTransforms);
                            floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".m_Item" + k + ".weight", isInt = false });
                        }
                    }
                    else if (ft == typeof(float) || ft == typeof(bool))
                    {
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path, isInt = false });
                    }
                    else if (ft == typeof(int))
                    {
                        intProps.Add(new SyncedPropertyDesc { component = component, propertyName = path, isInt = true });
                    }
                    else if (ft == typeof(Vector2))
                    {
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".x", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".y", isInt = false });
                    }
                    else if (ft == typeof(Vector3))
                    {
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".x", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".y", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".z", isInt = false });
                    }
                    else if (ft == typeof(Vector4) || ft == typeof(Quaternion))
                    {
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".x", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".y", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".z", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".w", isInt = false });
                    }
                    else if (ft == typeof(Vector3Int))
                    {
                        intProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".x", isInt = true });
                        intProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".y", isInt = true });
                        intProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".z", isInt = true });
                    }
                    else if (ft == typeof(Vector3Bool))
                    {
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".x", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".y", isInt = false });
                        floatProps.Add(new SyncedPropertyDesc { component = component, propertyName = path + ".z", isInt = false });
                    }
                    else if (ft.IsValueType && !ft.IsPrimitive && !ft.IsEnum)
                    {
                        object nestedVal = field.GetValue(container);
                        if (nestedVal != null)
                        {
                            CollectSyncedFields(nestedVal, ft, path, component, avatarRoot, seenTransformIds, syncedTransforms, floatProps, intProps, true);
                        }
                    }
                    else
                    {
                        throw new NotSupportedException($"[SyncSceneToStream] does not support field type '{ft.FullName}' on '{component.GetType().Name}.{path}'.");
                    }
                }
                else if (ft.IsValueType && !ft.IsPrimitive && !ft.IsEnum && !IsBuiltInMathType(ft))
                {
                    object nestedVal = field.GetValue(container);
                    if (nestedVal != null)
                    {
                        CollectSyncedFields(nestedVal, ft, path, component, avatarRoot, seenTransformIds, syncedTransforms, floatProps, intProps, false);
                    }
                }
            }
        }

        private static bool IsBuiltInMathType(Type t)
        {
            return t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4)
                || t == typeof(Quaternion) || t == typeof(Matrix4x4) || t == typeof(Color)
                || t == typeof(Color32) || t == typeof(Vector2Int) || t == typeof(Vector3Int)
                || t == typeof(Vector3Bool) || t == typeof(WeightedTransform) || t == typeof(WeightedTransformArray)
                || t == typeof(AffineTransform) || t == typeof(Rect) || t == typeof(Bounds);
        }
    }
}
