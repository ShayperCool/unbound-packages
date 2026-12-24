using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.ProBuilder
{
    public enum Axis
    {
        Right = 0,
        Left = 1,
        Up = 2,
        Down = 3,
        Forward = 4,
        Backward = 5
    }

    [Flags]
    public enum CullingMode
    {
        None = 0,
        Back = 1,
        Front = 2,
        FrontBack = 3
    }

    public enum ExtrudeMethod
    {
        IndividualFaces = 0,
        VertexNormal = 1,
        FaceNormal = 2
    }

    public enum HandleOrientation
    {
        World = 0,
        ActiveObject = 1,
        ActiveElement = 2
    }

    [Flags]
    public enum MeshArrays
    {
        Position = 1,
        Texture0 = 2,
        Texture1 = 4,
        Lightmap = 4,
        Texture2 = 8,
        Texture3 = 16,
        Color = 32,
        Normal = 64,
        Tangent = 128,
        All = 255
    }

    public enum MeshSyncState
    {
        Null = 0,
        InstanceIDMismatch = 1,
        Lightmap = 2,
        InSync = 3,
        NeedsRebuild = 4
    }

    public enum PivotLocation
    {
        Center = 0,
        FirstVertex = 1
    }

    public enum PivotPoint
    {
        Center = 0,
        IndividualOrigins = 1,
        ActiveElement = 2
    }

    public enum ProjectionAxis
    {
        X = 0,
        Y = 1,
        Z = 2,
        XNegative = 3,
        YNegative = 4,
        ZNegative = 5
    }

    public enum RectSelectMode
    {
        Partial = 0,
        Complete = 1
    }

    [Flags]
    public enum RefreshMask
    {
        UV = 1,
        Colors = 2,
        Normals = 4,
        Tangents = 8,
        Collisions = 16,
        Bounds = 22,
        All = 31
    }

    [Flags]
    public enum SelectMode
    {
        None = 0,
        Vertex = 1,
        Edge = 2,
        Face = 4,
        TextureVertex = 8,
        TextureEdge = 16,
        TextureFace = 32,
        InputTool = 64,
        Any = 255
    }

    public enum SelectionModifierBehavior
    {
        Add = 0,
        Subtract = 1,
        Difference = 2
    }

    public enum ShapeType
    {
        Cube = 0,
        Stair = 1,
        CurvedStair = 2,
        Prism = 3,
        Cylinder = 4,
        Plane = 5,
        Door = 6,
        Pipe = 7,
        Cone = 8,
        Sprite = 9,
        Arch = 10,
        Sphere = 11,
        Torus = 12
    }

    public enum SortMethod
    {
        Clockwise = 0,
        CounterClockwise = 1
    }

    public enum WindingOrder
    {
        Unknown = 0,
        Clockwise = 1,
        CounterClockwise = 2
    }

    internal enum EntityType
    {
        Detail = 0,
        Occluder = 1,
        Trigger = 2,
        Collider = 3,
        Mover = 4
    }

    internal enum BezierTangentMode
    {
        Free = 0,
        Aligned = 1,
        Mirrored = 2
    }

    internal enum BezierTangentDirection
    {
        In = 0,
        Out = 1
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    internal sealed class ProGridsConditionalSnapAttribute : Attribute
    {
    }

    public sealed class ActionResult
    {
        public enum Status
        {
            Success = 0,
            Failure = 1,
            Canceled = 2,
            NoChange = 3
        }

        public Status status { get; private set; }
        public string notification { get; private set; }

        public static ActionResult Success => new ActionResult(Status.Success, "");
        public static ActionResult NoSelection => new ActionResult(Status.Canceled, "Nothing Selected");
        public static ActionResult UserCanceled => new ActionResult(Status.Canceled, "User Canceled");

        public ActionResult(Status status, string notification)
        {
            this.status = status;
            this.notification = notification;
        }

        public bool ToBool() => status == Status.Success;

        public static bool FromBool(bool success) => success;

        public static implicit operator bool(ActionResult res) => res != null && res.status == Status.Success;
    }

    public struct SimpleTuple<T1, T2>
    {
        private T1 m_Item1;
        private T2 m_Item2;

        public T1 item1 { get => m_Item1; set => m_Item1 = value; }
        public T2 item2 { get => m_Item2; set => m_Item2 = value; }

        public SimpleTuple(T1 item1, T2 item2)
        {
            m_Item1 = item1;
            m_Item2 = item2;
        }

        public override string ToString() => $"{m_Item1}, {m_Item2}";
    }

    public struct Normal : IEquatable<Normal>
    {
        public Vector3 normal { readonly get; set; }
        public Vector4 tangent { readonly get; set; }
        public Vector3 bitangent { readonly get; set; }

        public bool Equals(Normal other) =>
            Math.Approx3(normal, other.normal) &&
            Math.Approx4(tangent, other.tangent) &&
            Math.Approx3(bitangent, other.bitangent);

        public override bool Equals(object obj) => obj is Normal other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = normal.GetHashCode();
                hash = (hash * 397) ^ tangent.GetHashCode();
                hash = (hash * 397) ^ bitangent.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(Normal a, Normal b) => a.Equals(b);
        public static bool operator !=(Normal a, Normal b) => !a.Equals(b);
    }

    public struct PickerOptions
    {
        public bool depthTest { readonly get; set; }
        public RectSelectMode rectSelectMode { readonly get; set; }

        public static PickerOptions Default => new PickerOptions
        {
            depthTest = true,
            rectSelectMode = RectSelectMode.Partial
        };

        public bool Equals(PickerOptions other) => depthTest == other.depthTest && rectSelectMode == other.rectSelectMode;
        public override bool Equals(object obj) => obj is PickerOptions other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (depthTest.GetHashCode() * 397) ^ (int)rectSelectMode;
            }
        }

        public static bool operator ==(PickerOptions a, PickerOptions b) => a.Equals(b);
        public static bool operator !=(PickerOptions a, PickerOptions b) => !a.Equals(b);
    }

    [Serializable]
    internal struct Triangle : IEquatable<Triangle>
    {
        [SerializeField] private int m_A;
        [SerializeField] private int m_B;
        [SerializeField] private int m_C;

        public int a => m_A;
        public int b => m_B;
        public int c => m_C;

        public Triangle(int a, int b, int c)
        {
            m_A = a;
            m_B = b;
            m_C = c;
        }

        public bool Equals(Triangle other) => m_A == other.m_A && m_B == other.m_B && m_C == other.m_C;
        public override bool Equals(object obj) => obj is Triangle other && Equals(other);
        public override int GetHashCode() => (m_A * 397) ^ (m_B * 17) ^ m_C;
    }

    [Serializable]
    internal class SemVer
    {
        [SerializeField] private int m_Major = -1;
        [SerializeField] private int m_Minor = -1;
        [SerializeField] private int m_Patch = -1;
        [SerializeField] private int m_Build = -1;
        [SerializeField] private string m_Type = "";
        [SerializeField] private string m_Metadata = "";
        [SerializeField] private string m_Date = "";

        public int major => m_Major;
        public int minor => m_Minor;
        public int patch => m_Patch;
        public int build => m_Build;
        public string type => m_Type;
        public string metadata => m_Metadata;
        public string date => m_Date;

        public SemVer() { }

        public SemVer(int major, int minor, int patch, int build = -1, string type = "", string date = "", string metadata = "")
        {
            m_Major = major;
            m_Minor = minor;
            m_Patch = patch;
            m_Build = build;
            m_Type = type ?? "";
            m_Date = date ?? "";
            m_Metadata = metadata ?? "";
        }
    }

    [Serializable]
    internal class ChangelogEntry
    {
        [SerializeField] private SemVer m_VersionInfo;
        [SerializeField] private string m_ReleaseNotes;

        public SemVer versionInfo => m_VersionInfo;
        public string releaseNotes => m_ReleaseNotes;

        public ChangelogEntry(SemVer version, string releaseNotes)
        {
            m_VersionInfo = version;
            m_ReleaseNotes = releaseNotes;
        }
    }

    [Serializable]
    internal class Changelog
    {
        [SerializeField] private List<ChangelogEntry> m_Entries = new List<ChangelogEntry>();
        public List<ChangelogEntry> entries => m_Entries;
    }
}
