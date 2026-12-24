// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine
{
    public sealed class DocumentationSortingAttribute : Attribute
    {
        public enum Level
        {
            Undoc = 0,
            API = 1,
            UserRef = 2
        }

        public Level Category { get; private set; }

        public DocumentationSortingAttribute(Level category)
        {
            Category = category;
        }
    }

    public sealed class SaveDuringPlayAttribute : Attribute
    {
    }

    public sealed class NoSaveDuringPlayAttribute : PropertyAttribute
    {
    }

    public sealed class TagFieldAttribute : PropertyAttribute
    {
    }

    public sealed class AxisStatePropertyAttribute : PropertyAttribute
    {
    }

    public sealed class CinemachineBlendDefinitionPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class CinemachineEmbeddedAssetPropertyAttribute : PropertyAttribute
    {
        public bool WarnIfNull;

        public CinemachineEmbeddedAssetPropertyAttribute(bool warnIfNull = false)
        {
            WarnIfNull = warnIfNull;
        }
    }

    public sealed class CinemachineImpulseChannelPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class CinemachineImpulseDefinitionPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class CinemachineImpulseEnvelopePropertyAttribute : PropertyAttribute
    {
    }

    public sealed class LensSettingsPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class NoiseSettingsPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class OrbitalTransposerHeadingPropertyAttribute : PropertyAttribute
    {
    }

    public sealed class VcamTargetPropertyAttribute : PropertyAttribute
    {
    }
}
