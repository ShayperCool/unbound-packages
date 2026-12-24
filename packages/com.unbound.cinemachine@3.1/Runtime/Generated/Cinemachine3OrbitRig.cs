using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    public static partial class Cinemachine3OrbitRig
    {
        [Serializable]
        public partial struct Orbit
        {
            public float Height;
            public float Radius;
        }

        [Serializable]
        public partial struct Settings
        {
            public Orbit Top;
            public Orbit Center;
            public Orbit Bottom;
            public float SplineCurvature;

            public static Settings Default => new Settings
            {
                Top = new Orbit { Height = 5f, Radius = 2f },
                Center = new Orbit { Height = 2.25f, Radius = 4f },
                Bottom = new Orbit { Height = 0.1f, Radius = 2.5f },
                SplineCurvature = 0.5f,
            };
        }
    }
}
