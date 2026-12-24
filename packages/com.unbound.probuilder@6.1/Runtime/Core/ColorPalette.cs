using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    internal sealed class ColorPalette : ScriptableObject
    {
        public string current { get; set; }

        [SerializeField, FormerlySerializedAs("colors")]
        private List<Color> m_Colors = new List<Color>();

        public ReadOnlyCollection<Color> colors => new ReadOnlyCollection<Color>(m_Colors);

        public Color this[int i]
        {
            get => m_Colors[i];
            set => m_Colors[i] = value;
        }

        public int Count => m_Colors.Count;

        public void SetColors(IEnumerable<Color> colors)
        {
            m_Colors = colors != null ? new List<Color>(colors) : new List<Color>();
        }

        public void SetDefaultValues()
        {
            m_Colors = new List<Color>
            {
                Color.white, Color.red, Color.green, Color.blue,
                Color.cyan, Color.magenta, Color.yellow, Color.black,
                Color.gray, new Color(1f, 0.5f, 0f, 1f)
            };
        }
    }
}
