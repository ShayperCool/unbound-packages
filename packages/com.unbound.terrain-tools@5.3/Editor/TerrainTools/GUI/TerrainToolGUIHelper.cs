using System;
using UnityEngine;

[Serializable]
internal class TerrainFloatMinMaxValue
{
    [SerializeField] private bool m_Expanded = false;
    [SerializeField] private float m_Value = 0f;
    [SerializeField] private float m_MinValue = 0f;
    [SerializeField] private float m_MaxValue = 1f;
    [SerializeField] private bool m_shouldClampMin = false;
    [SerializeField] private bool m_shouldClampMax = false;
    [SerializeField] private float m_MinClampValue = 0f;
    [SerializeField] private float m_MaxClampValue = 1f;
    [SerializeField] private float m_MouseSensitivity = 1f;
    [SerializeField] private bool m_WrapValue = false;

    public float value
    {
        get => m_Value;
        set => m_Value = value;
    }

    public TerrainFloatMinMaxValue() { }

    public TerrainFloatMinMaxValue(float val, float min, float max)
    {
        m_Value = val;
        m_MinValue = min;
        m_MaxValue = max;
    }
}

[Serializable]
internal class TerrainIntMinMaxValue
{
    [SerializeField] private bool m_Expanded = false;
    [SerializeField] private int m_Value = 0;
    [SerializeField] private int m_MinValue = 0;
    [SerializeField] private int m_MaxValue = 10;

    public int value
    {
        get => m_Value;
        set => m_Value = value;
    }

    public TerrainIntMinMaxValue() { }

    public TerrainIntMinMaxValue(int val, int min, int max)
    {
        m_Value = val;
        m_MinValue = min;
        m_MaxValue = max;
    }
}

internal static class TerrainToolGUIHelper
{
}
