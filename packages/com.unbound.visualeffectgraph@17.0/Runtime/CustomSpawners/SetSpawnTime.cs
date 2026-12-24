namespace UnityEngine.VFX
{
    internal class SetSpawnTime : VFXSpawnerCallbacks
    {
        private static readonly int s_SpawnTimeId = Shader.PropertyToID("spawnTime");

        public override void OnPlay(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
        }

        public override void OnUpdate(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
            state.vfxEventAttribute.SetFloat(s_SpawnTimeId, state.totalTime);
        }

        public override void OnStop(VFXSpawnerState state, VFXExpressionValues vfxValues, VisualEffect vfxComponent)
        {
        }
    }
}
