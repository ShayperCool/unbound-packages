namespace UnityEngine.U2D.IK
{
    internal class AlwaysUpdateCullingStrategy : BaseCullingStrategy
    {
        public override bool AreBonesVisible(int id) => true;
    }
}
