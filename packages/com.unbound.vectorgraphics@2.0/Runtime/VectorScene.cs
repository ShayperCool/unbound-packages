// Clean-room Unbound VectorGraphics Scene Graph & Primitives (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public enum AddressMode
    {
        Wrap = 0,
        Clamp = 1,
        Mirror = 2
    }

    public enum FillMode
    {
        NonZero = 0,
        OddEven = 1
    }

    public enum GradientFillType
    {
        Linear = 0,
        Radial = 1
    }

    public enum PathCorner
    {
        Tipped = 0,
        Round = 1,
        Beveled = 2
    }

    public enum PathEnding
    {
        Chop = 0,
        Square = 1,
        Round = 2
    }

    public enum ViewportOptions
    {
        DontPreserve = 0,
        PreserveViewport = 1,
        OnlyApplyRootViewBox = 2
    }

    public struct BezierSegment
    {
        public Vector2 P0;
        public Vector2 P1;
        public Vector2 P2;
        public Vector2 P3;
    }

    public struct BezierPathSegment
    {
        public Vector2 P0;
        public Vector2 P1;
        public Vector2 P2;
    }

    public struct BezierContour
    {
        public BezierPathSegment[] Segments { get; set; }
        public bool Closed { get; set; }
    }

    public struct GradientStop
    {
        public Color Color { get; set; }
        public float StopPercentage { get; set; }
    }

    public interface IFill
    {
        FillMode Mode { get; set; }
        float Opacity { get; set; }
    }

    public class SolidFill : IFill
    {
        public Color Color { get; set; }
        public FillMode Mode { get; set; }
        public float Opacity { get; set; }

        public SolidFill()
        {
            Opacity = 1.0f;
            Mode = FillMode.NonZero;
        }
    }

    public class GradientFill : IFill
    {
        public GradientFillType Type { get; set; }
        public GradientStop[] Stops { get; set; }
        public FillMode Mode { get; set; }
        public float Opacity { get; set; }
        public AddressMode Addressing { get; set; }
        public Vector2 RadialFocus { get; set; }

        public GradientFill()
        {
            Opacity = 1.0f;
            Mode = FillMode.NonZero;
            Addressing = AddressMode.Clamp;
        }
    }

    public class TextureFill : IFill
    {
        public Texture2D Texture { get; set; }
        public FillMode Mode { get; set; }
        public float Opacity { get; set; }
        public AddressMode Addressing { get; set; }

        public TextureFill()
        {
            Opacity = 1.0f;
            Mode = FillMode.NonZero;
            Addressing = AddressMode.Clamp;
        }
    }

    public class PatternFill : IFill
    {
        public SceneNode Pattern { get; set; }
        public Rect Rect { get; set; }
        public FillMode Mode { get; set; }
        public float Opacity { get; set; }

        public PatternFill()
        {
            Opacity = 1.0f;
            Mode = FillMode.NonZero;
        }
    }

    public class Stroke
    {
        public IFill Fill { get; set; }

        public Color Color
        {
            get => Fill is SolidFill solid ? solid.Color : Color.clear;
            set => Fill = new SolidFill { Color = value };
        }

        public Matrix2D FillTransform { get; set; }
        public float HalfThickness { get; set; }
        public float[] Pattern { get; set; }
        public float PatternOffset { get; set; }
        public float TippedCornerLimit { get; set; }

        public Stroke()
        {
            FillTransform = Matrix2D.identity;
            TippedCornerLimit = 4.0f;
        }
    }

    public struct PathProperties
    {
        public Stroke Stroke { get; set; }
        public PathEnding Head { get; set; }
        public PathEnding Tail { get; set; }
        public PathCorner Corners { get; set; }
    }

    public class Shape
    {
        public BezierContour[] Contours { get; set; }
        public IFill Fill { get; set; }
        public Matrix2D FillTransform { get; set; }
        public PathProperties PathProps { get; set; }
        public bool IsConvex { get; set; }

        public Shape()
        {
            FillTransform = Matrix2D.identity;
        }
    }

    public class SceneNode
    {
        public List<SceneNode> Children { get; set; }
        public List<Shape> Shapes { get; set; }
        public Matrix2D Transform { get; set; }
        public SceneNode Clipper { get; set; }

        public SceneNode()
        {
            Transform = Matrix2D.identity;
        }
    }

    public class Scene
    {
        public SceneNode Root { get; set; }

        public Scene()
        {
        }
    }
}
