namespace UnityEngine.U2D.Animation
{
    internal static class TransformAccessJob
    {
        // Compose in world space first. Reassociating the products loses precision
        // differently for translated rigs, affecting both bounds and rasterization.
        public static Matrix4x4 SkinningMatrix(in Matrix4x4 worldToLocal, Transform bone, in Matrix4x4 bindPose)
            => worldToLocal * (bone.localToWorldMatrix * bindPose);
    }
}
