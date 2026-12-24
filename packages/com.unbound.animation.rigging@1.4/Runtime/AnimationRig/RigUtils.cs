namespace UnityEngine.Animations.Rigging
{
    internal static class RigUtils
    {
        internal static bool HasRigParent(Transform transform)
        {
            return transform != null && transform.GetComponentInParent<Rig>() != null;
        }

        internal static bool HasRigBuilderParent(Transform transform)
        {
            return transform != null && transform.GetComponentInParent<RigBuilder>() != null;
        }
    }
}
