// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace UnityEngine.Tilemaps
{
    internal enum GridInformationType
    {
        Integer,
        String,
        Float,
        Double,
        UnityObject,
        Color
    }

    [Serializable]
    [AddComponentMenu("Tilemap/Grid Information")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/GridInformation.html")]
    public class GridInformation : MonoBehaviour, ISerializationCallbackReceiver
    {
        [Serializable]
        internal struct GridInformationKey
        {
            public Vector3Int position;
            public string name;
        }

        [Serializable]
        internal struct GridInformationValue
        {
            public GridInformationType type;
            public object data;
        }

        private sealed class Vector3IntComparer : IEqualityComparer<Vector3Int>
        {
            public static readonly Vector3IntComparer Instance = new Vector3IntComparer();

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Equals(Vector3Int a, Vector3Int b)
            {
                return a.x == b.x && a.y == b.y && a.z == b.z;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int GetHashCode(Vector3Int v)
            {
                unchecked
                {
                    int h = v.x;
                    h = (h * 397) ^ v.y;
                    h = (h * 397) ^ v.z;
                    return h;
                }
            }
        }

        private struct StoredProperty
        {
            public GridInformationType Type;
            public int IntValue;
            public float FloatValue;
            public double DoubleValue;
            public Color ColorValue;
            public object RefValue;
        }

        private readonly Dictionary<string, Dictionary<Vector3Int, StoredProperty>> m_PropertiesByName =
            new Dictionary<string, Dictionary<Vector3Int, StoredProperty>>(StringComparer.Ordinal);
        private Dictionary<Vector3Int, StoredProperty> m_NullNameProperties;

        private string m_CachedLookupName;
        private Dictionary<Vector3Int, StoredProperty> m_CachedLookupMap;

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionIntKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<int> m_PositionIntValues = new List<int>();

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionStringKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<string> m_PositionStringValues = new List<string>();

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionFloatKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<float> m_PositionFloatValues = new List<float>();

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionDoubleKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<double> m_PositionDoubleValues = new List<double>();

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionObjectKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<Object> m_PositionObjectValues = new List<Object>();

        [SerializeField] [HideInInspector]
        private List<GridInformationKey> m_PositionColorKeys = new List<GridInformationKey>();
        [SerializeField] [HideInInspector]
        private List<Color> m_PositionColorValues = new List<Color>();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Dictionary<Vector3Int, StoredProperty> FindMap(string name)
        {
            if (name == null)
                return m_NullNameProperties;

            if (ReferenceEquals(name, m_CachedLookupName))
                return m_CachedLookupMap;

            if (m_PropertiesByName.TryGetValue(name, out Dictionary<Vector3Int, StoredProperty> map))
            {
                m_CachedLookupName = name;
                m_CachedLookupMap = map;
                return map;
            }
            return null;
        }

        private Dictionary<Vector3Int, StoredProperty> GetOrCreateMap(string name)
        {
            if (name == null)
            {
                if (m_NullNameProperties == null)
                    m_NullNameProperties = new Dictionary<Vector3Int, StoredProperty>(Vector3IntComparer.Instance);
                return m_NullNameProperties;
            }

            if (ReferenceEquals(name, m_CachedLookupName) && m_CachedLookupMap != null)
                return m_CachedLookupMap;

            if (!m_PropertiesByName.TryGetValue(name, out Dictionary<Vector3Int, StoredProperty> map))
            {
                map = new Dictionary<Vector3Int, StoredProperty>(Vector3IntComparer.Instance);
                m_PropertiesByName[name] = map;
            }
            m_CachedLookupName = name;
            m_CachedLookupMap = map;
            return map;
        }

        private void SerializeMap(string propName, Dictionary<Vector3Int, StoredProperty> map)
        {
            if (map == null)
                return;

            foreach (KeyValuePair<Vector3Int, StoredProperty> kvp in map)
            {
                GridInformationKey key = new GridInformationKey { position = kvp.Key, name = propName };
                StoredProperty val = kvp.Value;
                switch (val.Type)
                {
                    case GridInformationType.Integer:
                        m_PositionIntKeys.Add(key);
                        m_PositionIntValues.Add(val.IntValue);
                        break;
                    case GridInformationType.String:
                        m_PositionStringKeys.Add(key);
                        m_PositionStringValues.Add((string)val.RefValue);
                        break;
                    case GridInformationType.Float:
                        m_PositionFloatKeys.Add(key);
                        m_PositionFloatValues.Add(val.FloatValue);
                        break;
                    case GridInformationType.Double:
                        m_PositionDoubleKeys.Add(key);
                        m_PositionDoubleValues.Add(val.DoubleValue);
                        break;
                    case GridInformationType.UnityObject:
                        m_PositionObjectKeys.Add(key);
                        m_PositionObjectValues.Add((Object)val.RefValue);
                        break;
                    case GridInformationType.Color:
                        m_PositionColorKeys.Add(key);
                        m_PositionColorValues.Add(val.ColorValue);
                        break;
                }
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_PositionIntKeys.Clear();
            m_PositionIntValues.Clear();
            m_PositionStringKeys.Clear();
            m_PositionStringValues.Clear();
            m_PositionFloatKeys.Clear();
            m_PositionFloatValues.Clear();
            m_PositionDoubleKeys.Clear();
            m_PositionDoubleValues.Clear();
            m_PositionObjectKeys.Clear();
            m_PositionObjectValues.Clear();
            m_PositionColorKeys.Clear();
            m_PositionColorValues.Clear();

            foreach (KeyValuePair<string, Dictionary<Vector3Int, StoredProperty>> entry in m_PropertiesByName)
                SerializeMap(entry.Key, entry.Value);

            SerializeMap(null, m_NullNameProperties);
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            Reset();

            if (m_PositionIntKeys != null && m_PositionIntValues != null)
            {
                int count = Math.Min(m_PositionIntKeys.Count, m_PositionIntValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionIntKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.Integer,
                        IntValue = m_PositionIntValues[i]
                    };
                }
            }

            if (m_PositionStringKeys != null && m_PositionStringValues != null)
            {
                int count = Math.Min(m_PositionStringKeys.Count, m_PositionStringValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionStringKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.String,
                        RefValue = m_PositionStringValues[i]
                    };
                }
            }

            if (m_PositionFloatKeys != null && m_PositionFloatValues != null)
            {
                int count = Math.Min(m_PositionFloatKeys.Count, m_PositionFloatValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionFloatKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.Float,
                        FloatValue = m_PositionFloatValues[i]
                    };
                }
            }

            if (m_PositionDoubleKeys != null && m_PositionDoubleValues != null)
            {
                int count = Math.Min(m_PositionDoubleKeys.Count, m_PositionDoubleValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionDoubleKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.Double,
                        DoubleValue = m_PositionDoubleValues[i]
                    };
                }
            }

            if (m_PositionObjectKeys != null && m_PositionObjectValues != null)
            {
                int count = Math.Min(m_PositionObjectKeys.Count, m_PositionObjectValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionObjectKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.UnityObject,
                        RefValue = m_PositionObjectValues[i]
                    };
                }
            }

            if (m_PositionColorKeys != null && m_PositionColorValues != null)
            {
                int count = Math.Min(m_PositionColorKeys.Count, m_PositionColorValues.Count);
                for (int i = 0; i < count; i++)
                {
                    GridInformationKey k = m_PositionColorKeys[i];
                    GetOrCreateMap(k.name)[k.position] = new StoredProperty
                    {
                        Type = GridInformationType.Color,
                        ColorValue = m_PositionColorValues[i]
                    };
                }
            }
        }

        public bool SetPositionProperty<T>(Vector3Int position, string name, T positionProperty)
        {
            throw new NotImplementedException("Storing this type is not accepted in GridInformation");
        }

        public bool SetPositionProperty(Vector3Int position, string name, int positionProperty)
        {
            if (GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.Integer,
                IntValue = positionProperty
            };
            return true;
        }

        public bool SetPositionProperty(Vector3Int position, string name, string positionProperty)
        {
            if (positionProperty == null || GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.String,
                RefValue = positionProperty
            };
            return true;
        }

        public bool SetPositionProperty(Vector3Int position, string name, float positionProperty)
        {
            if (GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.Float,
                FloatValue = positionProperty
            };
            return true;
        }

        public bool SetPositionProperty(Vector3Int position, string name, double positionProperty)
        {
            if (GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.Double,
                DoubleValue = positionProperty
            };
            return true;
        }

        public bool SetPositionProperty(Vector3Int position, string name, Object positionProperty)
        {
            if (positionProperty == null || GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.UnityObject,
                RefValue = positionProperty
            };
            return true;
        }

        public bool SetPositionProperty(Vector3Int position, string name, Color positionProperty)
        {
            if (GetComponentInParent<Grid>() == null)
                return false;

            GetOrCreateMap(name)[position] = new StoredProperty
            {
                Type = GridInformationType.Color,
                ColorValue = positionProperty
            };
            return true;
        }

        public T GetPositionProperty<T>(Vector3Int position, string name, T defaultValue) where T : Object
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.UnityObject)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return prop.RefValue as T;
            }
            return defaultValue;
        }

        public int GetPositionProperty(Vector3Int position, string name, int defaultValue)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.Integer)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return prop.IntValue;
            }
            return defaultValue;
        }

        public string GetPositionProperty(Vector3Int position, string name, string defaultValue)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.String)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return (string)prop.RefValue;
            }
            return defaultValue;
        }

        public float GetPositionProperty(Vector3Int position, string name, float defaultValue)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.Float)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return prop.FloatValue;
            }
            return defaultValue;
        }

        public double GetPositionProperty(Vector3Int position, string name, double defaultValue)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.Double)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return prop.DoubleValue;
            }
            return defaultValue;
        }

        public Color GetPositionProperty(Vector3Int position, string name, Color defaultValue)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            if (map != null && map.TryGetValue(position, out StoredProperty prop))
            {
                if (prop.Type != GridInformationType.Color)
                    throw new InvalidCastException("Value stored in GridInformation is not of the right type");
                return prop.ColorValue;
            }
            return defaultValue;
        }

        public bool ErasePositionProperty(Vector3Int position, string name)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(name);
            return map != null && map.Remove(position);
        }

        public virtual void Reset()
        {
            m_PropertiesByName.Clear();
            m_NullNameProperties?.Clear();
            m_CachedLookupName = null;
            m_CachedLookupMap = null;
        }

        public Vector3Int[] GetAllPositions(string propertyName)
        {
            Dictionary<Vector3Int, StoredProperty> map = FindMap(propertyName);
            if (map == null || map.Count == 0)
                return Array.Empty<Vector3Int>();

            Vector3Int[] positions = new Vector3Int[map.Count];
            int idx = 0;
            foreach (Vector3Int pos in map.Keys)
                positions[idx++] = pos;
            return positions;
        }
    }
}
