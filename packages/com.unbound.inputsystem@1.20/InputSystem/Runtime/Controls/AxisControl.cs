// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Controls
{
    [Serializable]
    public unsafe partial class AxisControl : InputControl<float>
    {
        public Clamp clamp;
        public float clampMin;
        public float clampMax;
        public float clampConstant;
        public bool invert;
        public bool normalize;
        public float normalizeMin;
        public float normalizeMax;
        public float normalizeZero;
        public bool scale;
        public float scaleFactor;

        public AxisControl()
        {
            m_StateBlock.format = InputStateBlock.FormatFloat;
            m_StateBlock.sizeInBits = 32;
        }

        protected override void FinishSetup()
        {
            base.FinishSetup();
        }

        protected float Preprocess(float value)
        {
            if (scale)
                value *= scaleFactor;
            if (clamp == Clamp.ToConstantBeforeNormalize)
            {
                if (value < clampMin || value > clampMax)
                    value = clampConstant;
            }
            else if (clamp == Clamp.BeforeNormalize)
            {
                value = Mathf.Clamp(value, clampMin, clampMax);
            }
            if (normalize)
            {
                value = Processors.NormalizeProcessor.Normalize(value, normalizeMin, normalizeMax, normalizeZero);
            }
            if (clamp == Clamp.AfterNormalize)
            {
                value = Mathf.Clamp(value, clampMin, clampMax);
            }
            if (invert)
                value = -value;
            return value;
        }

        public override float ReadUnprocessedValueFromState(void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0)
                return 0f;
            float raw = m_StateBlock.ReadFloat(statePtr);
            return Preprocess(raw);
        }

        public override void WriteValueIntoState(float value, void* statePtr)
        {
            if (statePtr == null || m_StateBlock.sizeInBits == 0)
                return;
            m_StateBlock.WriteFloat(statePtr, value);
        }

        public override bool CompareValue(void* firstStatePtr, void* secondStatePtr)
        {
            float a = ReadValueFromState(firstStatePtr);
            float b = ReadValueFromState(secondStatePtr);
            return !Mathf.Approximately(a, b);
        }

        public override float EvaluateMagnitude(void* statePtr)
        {
            if (statePtr == null) return 0f;
            return Mathf.Abs(ReadValueFromState(statePtr));
        }

        protected override FourCC CalculateOptimizedControlDataType()
        {
            if (clamp == Clamp.None && !invert && !normalize && !scale && m_StateBlock.format == InputStateBlock.FormatFloat && m_StateBlock.sizeInBits == 32 && m_ProcessorStack == null)
                return InputStateBlock.FormatFloat;
            return InputStateBlock.FormatInvalid;
        }

        public enum Clamp
        {
            None = 0,
            BeforeNormalize = 1,
            AfterNormalize = 2,
            ToConstantBeforeNormalize = 3,
        }
    }
}
