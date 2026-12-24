// MIT License - Copyright (c) 2026 Unbound Contributors
namespace Cinemachine
{
    internal interface ICinemachineComponent
    {
        bool IsValid { get; }
        CinemachineCore.Stage Stage { get; }
    }
}
