using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnityEngine.ProBuilder.Shapes
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ShapeAttribute : Attribute
    {
        public string name;

        public ShapeAttribute(string n)
        {
            name = n;
        }
    }

    internal enum StepGenerationType
    {
        Height = 0,
        Count = 1
    }

    [Serializable]
    public abstract class Shape
    {
        public abstract void CopyShape(Shape shape);
        public abstract Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation);

        public virtual Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds)
        {
            return bounds;
        }

        protected static Bounds FinalizeShape(ProBuilderMesh mesh, List<Vector3> pos, List<Face> faces, Quaternion rotation)
        {
            if (rotation != Quaternion.identity)
            {
                for (int i = 0; i < pos.Count; i++)
                    pos[i] = rotation * pos[i];
            }
            var posArr = pos.ToArray();
            mesh.positionsInternal = posArr;
            mesh.facesInternal = faces.ToArray();
            mesh.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(posArr);
            return Math.GetBounds(posArr);
        }
    }

    [Serializable, Shape("Cube")]
    public class Cube : Shape
    {
        public Cube() { }
        public override void CopyShape(Shape shape) { }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>(24);
            var faces = new List<Face>(6);
            ShapeGenerator.BuildCubeGeometry(pos, faces, size);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Prism")]
    public class Prism : Shape
    {
        public Prism() { }
        public override void CopyShape(Shape shape) { }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>(18);
            var faces = new List<Face>(5);
            ShapeGenerator.BuildPrismGeometry(pos, faces, size);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Sprite")]
    public class Sprite : Shape
    {
        public Sprite() { }
        public override void CopyShape(Shape shape) { }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>(4);
            var faces = new List<Face>(1);
            ShapeGenerator.BuildPlaneGeometry(pos, faces, Mathf.Max(0.01f, Mathf.Abs(size.x)), Mathf.Max(0.01f, Mathf.Abs(size.y)), 0, 0, Axis.Backward);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Plane")]
    public class Plane : Shape
    {
        [SerializeField] private int m_HeightSegments = 1;
        [SerializeField] private int m_WidthSegments = 1;

        public Plane() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Plane p)
            {
                m_HeightSegments = p.m_HeightSegments;
                m_WidthSegments = p.m_WidthSegments;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            ShapeGenerator.BuildPlaneGeometry(pos, faces, Mathf.Max(0.01f, Mathf.Abs(size.x)), Mathf.Max(0.01f, Mathf.Abs(size.z)), System.Math.Max(0, m_WidthSegments), System.Math.Max(0, m_HeightSegments), Axis.Up);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Cylinder")]
    public class Cylinder : Shape
    {
        [SerializeField] private int m_AxisDivisions = 12;
        [SerializeField] private int m_HeightCuts = 0;
        [SerializeField] private bool m_Smooth = true;

        public Cylinder() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Cylinder c)
            {
                m_AxisDivisions = c.m_AxisDivisions;
                m_HeightCuts = c.m_HeightCuts;
                m_Smooth = c.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float r = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)) * 0.5f);
            float h = Mathf.Max(0.01f, Mathf.Abs(size.y));
            ShapeGenerator.BuildCylinderGeometry(pos, faces, m_AxisDivisions, r, h, m_HeightCuts, m_Smooth ? 1 : 0);
            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

    [Serializable, Shape("Cone")]
    public class Cone : Shape
    {
        [SerializeField] private int m_NumberOfSides = 12;
        [SerializeField] private bool m_Smooth = true;

        public Cone() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Cone c)
            {
                m_NumberOfSides = c.m_NumberOfSides;
                m_Smooth = c.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float r = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)) * 0.5f);
            float h = Mathf.Max(0.01f, Mathf.Abs(size.y));
            ShapeGenerator.BuildConeGeometry(pos, faces, r, h, m_NumberOfSides, m_Smooth);
            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

    [Serializable, Shape("Sphere")]
    public class Sphere : Shape
    {
        [SerializeField] private int m_Subdivisions = 2;
        [SerializeField] private bool m_Smooth = true;

        public Sphere() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Sphere s)
            {
                m_Subdivisions = s.m_Subdivisions;
                m_Smooth = s.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float r = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z))) * 0.5f);
            ShapeGenerator.BuildIcosahedronGeometry(pos, faces, r, m_Subdivisions, m_Smooth);
            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

    [Serializable, Shape("Arch")]
    public class Arch : Shape
    {
        [SerializeField] private float m_Thickness = 0.25f;
        [SerializeField] private int m_NumberOfSides = 8;
        [SerializeField] private float m_ArchDegrees = 180f;
        [SerializeField] private bool m_EndCaps = true;
        [SerializeField] private bool m_Smooth = true;

        public Arch() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Arch a)
            {
                m_Thickness = a.m_Thickness;
                m_NumberOfSides = a.m_NumberOfSides;
                m_ArchDegrees = a.m_ArchDegrees;
                m_EndCaps = a.m_EndCaps;
                m_Smooth = a.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float radius = Mathf.Max(0.05f, Mathf.Abs(size.x) * 0.5f);
            float depth = Mathf.Max(0.01f, Mathf.Abs(size.z));
            ShapeGenerator.BuildArchGeometry(pos, faces, m_ArchDegrees, radius, m_Thickness, depth, m_NumberOfSides, true, true, true, true, m_EndCaps, m_Smooth);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Door")]
    public class Door : Shape
    {
        [SerializeField] private float m_DoorHeight = 0.75f;
        [SerializeField] private float m_LegWidth = 0.25f;

        public Door() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Door d)
            {
                m_DoorHeight = d.m_DoorHeight;
                m_LegWidth = d.m_LegWidth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float w = Mathf.Max(0.1f, Mathf.Abs(size.x));
            float h = Mathf.Max(0.1f, Mathf.Abs(size.y));
            float d = Mathf.Max(0.05f, Mathf.Abs(size.z));
            float ledge = Mathf.Clamp(h - m_DoorHeight, 0.05f, h * 0.8f);
            ShapeGenerator.BuildDoorGeometry(pos, faces, w, h, ledge, m_LegWidth, d);
            return FinalizeShape(mesh, pos, faces, rotation);
        }
    }

    [Serializable, Shape("Pipe")]
    public class Pipe : Shape
    {
        [SerializeField] private float m_Thickness = 0.2f;
        [SerializeField] private int m_NumberOfSides = 12;
        [SerializeField] private int m_HeightCuts = 0;
        [SerializeField] private bool m_Smooth = true;

        public Pipe() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Pipe p)
            {
                m_Thickness = p.m_Thickness;
                m_NumberOfSides = p.m_NumberOfSides;
                m_HeightCuts = p.m_HeightCuts;
                m_Smooth = p.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float r = Mathf.Max(0.05f, Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)) * 0.5f);
            float h = Mathf.Max(0.05f, Mathf.Abs(size.y));
            ShapeGenerator.BuildPipeGeometry(pos, faces, r, h, m_Thickness, m_NumberOfSides, m_HeightCuts, m_Smooth);
            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

    [Serializable, Shape("Stairs")]
    public class Stairs : Shape
    {
        [SerializeField] private StepGenerationType m_StepGenerationType = StepGenerationType.Count;
        [SerializeField] private float m_StepsHeight = 0.2f;
        [SerializeField] private int m_StepsCount = 8;
        [SerializeField] private bool m_HomogeneousSteps = true;
        [SerializeField] private float m_Circumference = 0f;
        [SerializeField] private bool m_Sides = true;
        [SerializeField] private float m_InnerRadius = 0.5f;

        public bool sides { get => m_Sides; set => m_Sides = value; }

        public Stairs() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Stairs s)
            {
                m_StepGenerationType = s.m_StepGenerationType;
                m_StepsHeight = s.m_StepsHeight;
                m_StepsCount = s.m_StepsCount;
                m_HomogeneousSteps = s.m_HomogeneousSteps;
                m_Circumference = s.m_Circumference;
                m_Sides = s.m_Sides;
                m_InnerRadius = s.m_InnerRadius;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            int steps = m_StepGenerationType == StepGenerationType.Height && m_StepsHeight > 1e-3f
                ? System.Math.Max(2, Mathf.RoundToInt(Mathf.Abs(size.y) / m_StepsHeight))
                : System.Math.Max(2, m_StepsCount);

            if (Mathf.Abs(m_Circumference) > 1e-2f)
                ShapeGenerator.BuildCurvedStairGeometry(pos, faces, Mathf.Max(0.1f, Mathf.Abs(size.x)), Mathf.Max(0.1f, Mathf.Abs(size.y)), m_InnerRadius, m_Circumference, steps, m_Sides);
            else
                ShapeGenerator.BuildStairGeometry(pos, faces, size, steps, m_Sides);

            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

    [Serializable, Shape("Torus")]
    public class Torus : Shape
    {
        [SerializeField] private int m_Rows = 12;
        [SerializeField] private int m_Columns = 16;
        [SerializeField] private float m_TubeRadius = 0.25f;
        [SerializeField] private float m_HorizontalCircumference = 360f;
        [SerializeField] private float m_VerticalCircumference = 360f;
        [SerializeField] private bool m_Smooth = true;

        public Torus() { }

        public override void CopyShape(Shape shape)
        {
            if (shape is Torus t)
            {
                m_Rows = t.m_Rows;
                m_Columns = t.m_Columns;
                m_TubeRadius = t.m_TubeRadius;
                m_HorizontalCircumference = t.m_HorizontalCircumference;
                m_VerticalCircumference = t.m_VerticalCircumference;
                m_Smooth = t.m_Smooth;
            }
        }

        public override Bounds RebuildMesh(ProBuilderMesh mesh, Vector3 size, Quaternion rotation)
        {
            var pos = new List<Vector3>();
            var faces = new List<Face>();
            float majorR = Mathf.Max(0.1f, Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)) * 0.5f);
            float tubeR = Mathf.Clamp(m_TubeRadius, 0.02f, majorR * 0.8f);
            ShapeGenerator.BuildTorusGeometry(pos, faces, m_Rows, m_Columns, majorR, tubeR, m_Smooth, m_HorizontalCircumference, m_VerticalCircumference);
            return FinalizeShape(mesh, pos, faces, rotation);
        }

        public override Bounds UpdateBounds(ProBuilderMesh mesh, Vector3 size, Quaternion rotation, Bounds bounds) => bounds;
    }

#if UNITY_EDITOR
    [CustomPropertyDrawer(typeof(Arch))]
    public class ArchDrawer : PropertyDrawer
    {
        public ArchDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Cone))]
    public class ConeDrawer : PropertyDrawer
    {
        public ConeDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Cube))]
    public class CubeDrawer : PropertyDrawer
    {
        public CubeDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Cylinder))]
    public class CylinderDrawer : PropertyDrawer
    {
        public CylinderDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Door))]
    public class DoorDrawer : PropertyDrawer
    {
        public DoorDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Pipe))]
    public class PipeDrawer : PropertyDrawer
    {
        public PipeDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Plane))]
    public class PlaneDrawer : PropertyDrawer
    {
        public PlaneDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Prism))]
    public class PrismDrawer : PropertyDrawer
    {
        public PrismDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Sphere))]
    public class SphereDrawer : PropertyDrawer
    {
        public SphereDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Sprite))]
    public class SpriteDrawer : PropertyDrawer
    {
        public SpriteDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Stairs))]
    public class StairsDrawer : PropertyDrawer
    {
        public StairsDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }

    [CustomPropertyDrawer(typeof(Torus))]
    public class TorusDrawer : PropertyDrawer
    {
        public TorusDrawer() { }
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }
#endif
}
