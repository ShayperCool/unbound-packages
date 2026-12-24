// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_TIMELINE
using Cinemachine;
using UnityEngine.Playables;

internal sealed class CinemachineShotPlayable : PlayableBehaviour
{
    public CinemachineVirtualCameraBase VirtualCamera;
    public bool IsValid => VirtualCamera != null;
}
#endif
