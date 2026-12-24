using System;
using UnityEngine;

namespace UnityEditor.TerrainTools.Erosion
{
    [Serializable]
    internal class HydraulicErosionSettings
    {
        public enum MaskSource
        {
            None = 0,
            WaterFlux = 1,
            WaterLevel = 2,
            WaterSpeed = 3,
            Sediment = 4,
            Erosion = 5,
            Deposition = 6,
        }

        [SerializeField] public int m_AddHeightAmt;
        [SerializeField] public TerrainFloatMinMaxValue m_HydroTimeDelta = new TerrainFloatMinMaxValue(0.05f, 0.001f, 0.25f);
        [SerializeField] public TerrainIntMinMaxValue m_HydroIterations = new TerrainIntMinMaxValue(100, 1, 500);
        [SerializeField] public int m_HydroLowResIterations = 25;
        [SerializeField] public float m_GravitationalConstant = -9.81f;
        [SerializeField] public TerrainFloatMinMaxValue m_SimScale = new TerrainFloatMinMaxValue(1f, 0.1f, 10f);
        [SerializeField] public TerrainFloatMinMaxValue m_IterationBlendScalar = new TerrainFloatMinMaxValue(1f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_PrecipRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_EvaporationRate = new TerrainFloatMinMaxValue(0.25f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_FlowRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public float m_SedimentScale = 0.02f;
        [SerializeField] public float m_WaterLevelScale = 0.1f;
        [SerializeField] public TerrainFloatMinMaxValue m_SedimentCapacity = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_SedimentDissolveRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_SedimentDepositRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_RiverBankDissolveRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_RiverBankDepositRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_RiverBedDissolveRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public TerrainFloatMinMaxValue m_RiverBedDepositRate = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public bool m_DoThermal = true;
        [SerializeField] public int m_ThermalIterations = 10;
        [SerializeField] public float m_ThermalTimeDelta = 0.05f;
        [SerializeField] public int m_ThermalReposeAngle = 35;
        [SerializeField] public Vector2 m_AngleOfRepose = new Vector2(30f, 45f);
        [SerializeField] public TerrainFloatMinMaxValue m_MaterialSpread = new TerrainFloatMinMaxValue(0.5f, 0f, 1f);
        [SerializeField] public bool m_AffectHeight = true;
        [SerializeField] public bool m_AffectMaterial = false;
        [SerializeField] public MaskSource m_MaskSourceSelection = MaskSource.Sediment;
        [SerializeField] public float m_MaterialOpacity = 1f;
    }
}
