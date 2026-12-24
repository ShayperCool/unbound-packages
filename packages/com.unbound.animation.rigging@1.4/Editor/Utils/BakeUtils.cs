using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace UnityEditor.Animations.Rigging
{
    public interface IBakeParameters
    {
        bool canBakeToConstraint { get; }
        bool canBakeToSkeleton { get; }

        IEnumerable<EditorCurveBinding> GetConstrainedCurveBindings(RigBuilder rigBuilder, IRigConstraint constraint);
        IEnumerable<EditorCurveBinding> GetSourceCurveBindings(RigBuilder rigBuilder, IRigConstraint constraint);
    }

    public abstract class BakeParameters<T> : IBakeParameters
        where T : IRigConstraint
    {
        public abstract bool canBakeToConstraint { get; }
        public abstract bool canBakeToSkeleton { get; }

        public abstract IEnumerable<EditorCurveBinding> GetConstrainedCurveBindings(RigBuilder rigBuilder, T constraint);
        public abstract IEnumerable<EditorCurveBinding> GetSourceCurveBindings(RigBuilder rigBuilder, T constraint);

        bool IBakeParameters.canBakeToConstraint => canBakeToConstraint;
        bool IBakeParameters.canBakeToSkeleton => canBakeToSkeleton;

        IEnumerable<EditorCurveBinding> IBakeParameters.GetConstrainedCurveBindings(RigBuilder rigBuilder, IRigConstraint constraint)
        {
            return GetConstrainedCurveBindings(rigBuilder, (T)constraint);
        }

        IEnumerable<EditorCurveBinding> IBakeParameters.GetSourceCurveBindings(RigBuilder rigBuilder, IRigConstraint constraint)
        {
            return GetSourceCurveBindings(rigBuilder, (T)constraint);
        }
    }

    public static class BakeUtils
    {
        public static bool TransferMotionValidate(RigBuilder rigBuilder)
        {
            if (rigBuilder == null || !AnimationWindowUtils.HasActiveClip(rigBuilder.gameObject))
                return false;

            return rigBuilder.layers != null && rigBuilder.layers.Count > 0;
        }

        public static bool TransferMotionValidate(Rig rig)
        {
            if (rig == null)
                return false;

            var rigBuilder = rig.GetComponentInParent<RigBuilder>();
            return TransferMotionValidate(rigBuilder);
        }

        public static bool TransferMotionValidate<T>(T constraint)
            where T : MonoBehaviour, IRigConstraint
        {
            if (constraint == null || !constraint.IsValid())
                return false;

            var rigBuilder = constraint.GetComponentInParent<RigBuilder>();
            return TransferMotionValidate(rigBuilder);
        }

        public static void TransferMotionToSkeleton(RigBuilder rigBuilder)
        {
            if (!TransferMotionValidate(rigBuilder))
                return;
        }

        public static void TransferMotionToSkeleton(Rig rig)
        {
            if (!TransferMotionValidate(rig))
                return;
        }

        public static void TransferMotionToSkeleton<T>(T constraint)
            where T : MonoBehaviour, IRigConstraint
        {
            if (!TransferMotionValidate(constraint))
                return;
        }

        public static void TransferMotionToConstraint(RigBuilder rigBuilder)
        {
            if (!TransferMotionValidate(rigBuilder))
                return;
        }

        public static void TransferMotionToConstraint(Rig rig)
        {
            if (!TransferMotionValidate(rig))
                return;
        }

        public static void TransferMotionToConstraint<T>(T constraint)
            where T : MonoBehaviour, IRigConstraint
        {
            if (!TransferMotionValidate(constraint))
                return;
        }
    }
}
