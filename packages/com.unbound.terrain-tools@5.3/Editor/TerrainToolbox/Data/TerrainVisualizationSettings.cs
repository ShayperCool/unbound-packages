using UnityEngine;
using UnityEngine.Serialization;

internal class TerrainVisualizationSettings : ScriptableObject, ISerializationCallbackReceiver
{
    public enum REFERENCESPACE
    {
        World = 0,
        Local = 1,
    }

    public enum MEASUREMENTS
    {
        Meters = 0,
        Feet = 1,
    }

    [SerializeField, FormerlySerializedAs("ColorSelection")]
    private Color[] _colorSelection = new Color[0];

    [SerializeField, FormerlySerializedAs("DistanceSelection")]
    private float[] _distanceSelection = new float[0];

    public REFERENCESPACE ReferenceSpace = REFERENCESPACE.World;
    public MEASUREMENTS CurrentMeasure = MEASUREMENTS.Meters;
    public float TerrainMaxHeight = 0f;
    public float MinDistance = 100f;
    public float MaxDistance = 500f;
    public int HeatLevels = 5;
    public float SeaLevel = 0f;
    public bool WorldSpace = false;
    public bool ModeWarning = false;

    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() { }
}
