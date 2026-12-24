namespace UnityEditor.VFX.Block
{
    internal partial class CollisionBase : global::UnityEditor.VFX.VFXBlock
    {
        public enum Behavior { Collision = 0, Kill = 1 }
        public enum CollisionAttributesMode { None = 0, Collided = 1 }
        public enum Mode { Solid = 0, Inverted = 1 }
        public enum RadiusMode { None = 0, FromSize = 1, Custom = 2 }
        public global::UnityEditor.VFX.Block.CollisionBase.Behavior behavior = (global::UnityEditor.VFX.Block.CollisionBase.Behavior)1;
        public global::UnityEditor.VFX.Block.CollisionBase.Mode mode = (global::UnityEditor.VFX.Block.CollisionBase.Mode)0;
        public global::UnityEditor.VFX.Block.CollisionBase.RadiusMode radiusMode = (global::UnityEditor.VFX.Block.CollisionBase.RadiusMode)0;
        public global::UnityEditor.VFX.Block.CollisionBase.CollisionAttributesMode collisionAttributes;
        public bool roughSurface = false;
        public bool writeRoughNormal = true;
        public bool overrideBounceThreshold = false;
    }
}
