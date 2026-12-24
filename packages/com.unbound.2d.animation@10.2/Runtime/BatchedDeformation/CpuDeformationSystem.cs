namespace UnityEngine.U2D.Animation
{
    internal class CpuDeformationSystem : BaseDeformationSystem
    {
        public override DeformationMethods deformationMethod => DeformationMethods.Cpu;

        public override void Update()
        {
            int count = m_SpriteSkins.Count;
            for (int i = 0; i < count; i++)
            {
                SpriteSkin skin = m_SpriteSkins[i];
                if (skin != null && skin.isActiveAndEnabled)
                    skin.DeformCpu();
            }
        }
    }
}
