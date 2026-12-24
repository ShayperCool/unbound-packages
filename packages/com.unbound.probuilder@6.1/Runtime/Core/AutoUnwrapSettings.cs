using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [Serializable]
    public struct AutoUnwrapSettings
    {
        public enum Anchor
        {
            UpperLeft = 0,
            UpperCenter = 1,
            UpperRight = 2,
            MiddleLeft = 3,
            MiddleCenter = 4,
            MiddleRight = 5,
            LowerLeft = 6,
            LowerCenter = 7,
            LowerRight = 8,
            None = 9
        }

        public enum Fill
        {
            Fit = 0,
            Tile = 1,
            Stretch = 2
        }

        [SerializeField, FormerlySerializedAs("useWorldSpace")]
        private bool m_UseWorldSpace;
        [SerializeField, FormerlySerializedAs("flipU")]
        private bool m_FlipU;
        [SerializeField, FormerlySerializedAs("flipV")]
        private bool m_FlipV;
        [SerializeField, FormerlySerializedAs("swapUV")]
        private bool m_SwapUV;
        [SerializeField, FormerlySerializedAs("fill")]
        private Fill m_Fill;
        [SerializeField, FormerlySerializedAs("scale")]
        private Vector2 m_Scale;
        [SerializeField, FormerlySerializedAs("offset")]
        private Vector2 m_Offset;
        [SerializeField, FormerlySerializedAs("rotation")]
        private float m_Rotation;
        [SerializeField, FormerlySerializedAs("anchor")]
        private Anchor m_Anchor;

        public bool useWorldSpace { get => m_UseWorldSpace; set => m_UseWorldSpace = value; }
        public bool flipU { get => m_FlipU; set => m_FlipU = value; }
        public bool flipV { get => m_FlipV; set => m_FlipV = value; }
        public bool swapUV { get => m_SwapUV; set => m_SwapUV = value; }
        public Fill fill { get => m_Fill; set => m_Fill = value; }
        public Vector2 scale { get => m_Scale; set => m_Scale = value; }
        public Vector2 offset { get => m_Offset; set => m_Offset = value; }
        public float rotation { get => m_Rotation; set => m_Rotation = value; }
        public Anchor anchor { get => m_Anchor; set => m_Anchor = value; }

        public static AutoUnwrapSettings defaultAutoUnwrapSettings
        {
            get
            {
                var s = new AutoUnwrapSettings();
                s.Reset();
                return s;
            }
        }

        public static AutoUnwrapSettings tile
        {
            get
            {
                var s = defaultAutoUnwrapSettings;
                s.m_Fill = Fill.Tile;
                return s;
            }
        }

        public static AutoUnwrapSettings fit
        {
            get
            {
                var s = defaultAutoUnwrapSettings;
                s.m_Fill = Fill.Fit;
                return s;
            }
        }

        public static AutoUnwrapSettings stretch
        {
            get
            {
                var s = defaultAutoUnwrapSettings;
                s.m_Fill = Fill.Stretch;
                return s;
            }
        }

        public AutoUnwrapSettings(AutoUnwrapSettings unwrapSettings)
        {
            m_UseWorldSpace = unwrapSettings.m_UseWorldSpace;
            m_FlipU = unwrapSettings.m_FlipU;
            m_FlipV = unwrapSettings.m_FlipV;
            m_SwapUV = unwrapSettings.m_SwapUV;
            m_Fill = unwrapSettings.m_Fill;
            m_Scale = unwrapSettings.m_Scale;
            m_Offset = unwrapSettings.m_Offset;
            m_Rotation = unwrapSettings.m_Rotation;
            m_Anchor = unwrapSettings.m_Anchor;
        }

        public void Reset()
        {
            m_UseWorldSpace = false;
            m_FlipU = false;
            m_FlipV = false;
            m_SwapUV = false;
            m_Fill = Fill.Tile;
            m_Scale = Vector2.one;
            m_Offset = Vector2.zero;
            m_Rotation = 0f;
            m_Anchor = Anchor.None;
        }

        public override string ToString()
        {
            return $"Use World Space: {m_UseWorldSpace}\nFlip U: {m_FlipU}\nFlip V: {m_FlipV}\nSwap UV: {m_SwapUV}\nFill Mode: {m_Fill}\nAnchor: {m_Anchor}\nScale: {m_Scale}\nOffset: {m_Offset}\nRotation: {m_Rotation}";
        }
    }

    [Serializable]
    public sealed class UnwrapParameters
    {
        internal const float k_HardAngle = 88f;
        internal const float k_PackMargin = 20f;
        internal const float k_AngleError = 8f;
        internal const float k_AreaError = 15f;

        [SerializeField, FormerlySerializedAs("hardAngle")]
        private float m_HardAngle = k_HardAngle;
        [SerializeField, FormerlySerializedAs("packMargin")]
        private float m_PackMargin = k_PackMargin;
        [SerializeField, FormerlySerializedAs("angleError")]
        private float m_AngleError = k_AngleError;
        [SerializeField, FormerlySerializedAs("areaError")]
        private float m_AreaError = k_AreaError;

        public float hardAngle { get => m_HardAngle; set => m_HardAngle = value; }
        public float packMargin { get => m_PackMargin; set => m_PackMargin = value; }
        public float angleError { get => m_AngleError; set => m_AngleError = value; }
        public float areaError { get => m_AreaError; set => m_AreaError = value; }

        public UnwrapParameters()
        {
            Reset();
        }

        public UnwrapParameters(UnwrapParameters other)
        {
            if (other == null)
            {
                Reset();
                return;
            }
            m_HardAngle = other.m_HardAngle;
            m_PackMargin = other.m_PackMargin;
            m_AngleError = other.m_AngleError;
            m_AreaError = other.m_AreaError;
        }

        public void Reset()
        {
            m_HardAngle = k_HardAngle;
            m_PackMargin = k_PackMargin;
            m_AngleError = k_AngleError;
            m_AreaError = k_AreaError;
        }

        public override string ToString() =>
            $"hardAngle: {m_HardAngle}\npackMargin: {m_PackMargin}\nangleError: {m_AngleError}\nareaError: {m_AreaError}";
    }
}
