// Clean-room Unbound VectorGraphics SVG 1.1 Parser (MIT License)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using UnityEngine;

namespace Unity.VectorGraphics
{
    public class SVGParser
    {
        public struct SceneInfo
        {
            public Scene Scene { get; }
            public Rect SceneViewport { get; }
            public Dictionary<string, SceneNode> NodeIDs { get; }
            public Dictionary<SceneNode, float> NodeOpacity { get; }

            internal SceneInfo(
                Scene scene,
                Rect sceneViewport,
                Dictionary<string, SceneNode> nodeIDs,
                Dictionary<SceneNode, float> nodeOpacity)
            {
                Scene = scene;
                SceneViewport = sceneViewport;
                NodeIDs = nodeIDs;
                NodeOpacity = nodeOpacity;
            }
        }

        public SVGParser()
        {
        }

        public static SceneInfo ImportSVG(
            TextReader textReader,
            float dpi = 0f,
            float pixelsPerUnit = 1f,
            int windowWidth = 0,
            int windowHeight = 0,
            bool clipViewport = false)
        {
            return ImportSVG(
                textReader,
                clipViewport ? ViewportOptions.PreserveViewport : ViewportOptions.DontPreserve,
                dpi,
                pixelsPerUnit,
                windowWidth,
                windowHeight);
        }

        public static SceneInfo ImportSVG(
            TextReader textReader,
            ViewportOptions viewportOptions,
            float dpi = 0f,
            float pixelsPerUnit = 1f,
            int windowWidth = 0,
            int windowHeight = 0)
        {
            if (textReader == null)
                throw new ArgumentNullException(nameof(textReader));

            var importer = new SvgDocumentParser(viewportOptions, dpi, pixelsPerUnit, windowWidth, windowHeight);
            return importer.Parse(textReader);
        }

        private sealed class SvgStyle
        {
            public string Fill = "#000000";
            public float FillOpacity = 1f;
            public FillMode FillRule = FillMode.NonZero;
            public string Stroke = "none";
            public float StrokeWidth = 1f;
            public float StrokeOpacity = 1f;
            public PathEnding StrokeLineCap = PathEnding.Chop;
            public PathCorner StrokeLineJoin = PathCorner.Tipped;
            public float StrokeMiterLimit = 4f;
            public float[] StrokeDashArray;
            public float StrokeDashOffset;
            public Color Color = Color.black;
            public string Display = "inline";
            public string Visibility = "visible";

            public SvgStyle Clone()
            {
                return new SvgStyle
                {
                    Fill = Fill,
                    FillOpacity = FillOpacity,
                    FillRule = FillRule,
                    Stroke = Stroke,
                    StrokeWidth = StrokeWidth,
                    StrokeOpacity = StrokeOpacity,
                    StrokeLineCap = StrokeLineCap,
                    StrokeLineJoin = StrokeLineJoin,
                    StrokeMiterLimit = StrokeMiterLimit,
                    StrokeDashArray = StrokeDashArray,
                    StrokeDashOffset = StrokeDashOffset,
                    Color = Color,
                    Display = Display,
                    Visibility = Visibility
                };
            }
        }

        private sealed class GradientDef
        {
            public GradientFillType Type;
            public string Href;
            public bool HasUnits;
            public bool UserSpaceOnUse;
            public bool HasSpread;
            public AddressMode Addressing = AddressMode.Clamp;
            public bool HasTransform;
            public Matrix2D Transform = Matrix2D.identity;
            public List<GradientStop> Stops;

            // Linear
            public string X1, Y1, X2, Y2;
            // Radial
            public string Cx, Cy, R, Fx, Fy;
        }

        private sealed class PatternDef
        {
            public Rect Rect;
            public SceneNode Node;
        }

        private sealed class SvgDocumentParser
        {
            private readonly ViewportOptions m_ViewportOptions;
            private readonly float m_Dpi;
            private readonly float m_PixelsPerUnit;
            private readonly int m_WindowWidth;
            private readonly int m_WindowHeight;

            private readonly SVGStyleSheet m_StyleSheet = new SVGStyleSheet();
            private readonly Dictionary<string, SceneNode> m_NodeIDs = new Dictionary<string, SceneNode>(StringComparer.Ordinal);
            private readonly Dictionary<SceneNode, float> m_NodeOpacity = new Dictionary<SceneNode, float>();
            private readonly Dictionary<string, GradientDef> m_Gradients = new Dictionary<string, GradientDef>(StringComparer.Ordinal);
            private readonly Dictionary<(string id, float opacity, FillMode mode), GradientFill> m_GradientFillCache =
                new Dictionary<(string, float, FillMode), GradientFill>();
            private readonly Dictionary<string, SceneNode> m_ClipPaths = new Dictionary<string, SceneNode>(StringComparer.Ordinal);
            private readonly Dictionary<string, PatternDef> m_Patterns = new Dictionary<string, PatternDef>(StringComparer.Ordinal);
            private readonly Dictionary<string, XmlElement> m_XmlById = new Dictionary<string, XmlElement>(StringComparer.Ordinal);
            private readonly HashSet<string> m_ActiveUseIds = new HashSet<string>(StringComparer.Ordinal);

            private Rect m_Viewport;
            private Rect m_RawViewport;

            public SvgDocumentParser(ViewportOptions viewportOptions, float dpi, float pixelsPerUnit, int windowWidth, int windowHeight)
            {
                m_ViewportOptions = viewportOptions;
                m_Dpi = dpi > 0f ? dpi : 90f;
                m_PixelsPerUnit = pixelsPerUnit > 0f ? pixelsPerUnit : 1f;
                m_WindowWidth = windowWidth;
                m_WindowHeight = windowHeight;
            }

            public SceneInfo Parse(TextReader reader)
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    IgnoreComments = true,
                    IgnoreProcessingInstructions = true,
                    IgnoreWhitespace = true
                };

                var doc = new XmlDocument { XmlResolver = null };
                using (var xmlReader = XmlReader.Create(reader, settings))
                {
                    doc.Load(xmlReader);
                }

                XmlElement rootEl = doc.DocumentElement;
                if (rootEl == null || !string.Equals(rootEl.LocalName, "svg", StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException("SVG document root element must be <svg>.");
                }

                // Pre-pass: index all elements with id, parse <style>, <linearGradient>, <radialGradient>
                PreScanElement(rootEl);

                // Resolve viewport and viewBox (m_RawViewport in SVG units, m_Viewport scaled by 1/m_PixelsPerUnit)
                m_RawViewport = ResolveRootViewport(rootEl, out Rect viewBox, out bool hasViewBox);
                float invPpu = 1f / m_PixelsPerUnit;
                m_Viewport = new Rect(
                    m_RawViewport.x * invPpu,
                    m_RawViewport.y * invPpu,
                    m_RawViewport.width * invPpu,
                    m_RawViewport.height * invPpu);

                // Parse <clipPath> and <pattern> definitions now that viewport & styles are known
                PreParseClipPathsAndPatterns(rootEl);

                var rootNode = new SceneNode { Children = new List<SceneNode>() };
                string rootId = GetAttr(rootEl, "id");
                if (!string.IsNullOrEmpty(rootId))
                    m_NodeIDs[rootId] = rootNode;

                SceneNode contentParent = rootNode;
                Matrix2D rootContentTransform = Matrix2D.identity;
                if (m_PixelsPerUnit != 1f)
                {
                    rootContentTransform = Matrix2D.Scale(new Vector2(invPpu, invPpu));
                }
                if (hasViewBox && (m_ViewportOptions == ViewportOptions.PreserveViewport || m_ViewportOptions == ViewportOptions.OnlyApplyRootViewBox))
                {
                    Matrix2D vbMatrix = ComputeViewBoxMatrix(viewBox, m_RawViewport, GetAttr(rootEl, "preserveAspectRatio"));
                    rootContentTransform = rootContentTransform * vbMatrix;
                }
                if (rootContentTransform != Matrix2D.identity)
                {
                    var vbNode = new SceneNode
                    {
                        Transform = rootContentTransform,
                        Children = new List<SceneNode>()
                    };
                    rootNode.Children.Add(vbNode);
                    contentParent = vbNode;
                }

                if (m_ViewportOptions == ViewportOptions.PreserveViewport && m_Viewport.width > 0f && m_Viewport.height > 0f)
                {
                    var clipShape = new Shape { Fill = new SolidFill { Color = Color.white } };
                    VectorUtils.MakeRectangleShape(clipShape, m_Viewport);
                    rootNode.Clipper = new SceneNode { Shapes = new List<Shape> { clipShape } };
                }

                var baseStyle = new SvgStyle();
                ApplyElementStyles(rootEl, baseStyle, out float rootOpacity);
                if (rootOpacity < 1f)
                    m_NodeOpacity[rootNode] = rootOpacity;

                ParseChildren(rootEl, contentParent, baseStyle, m_RawViewport, useDepth: 0);

                var scene = new Scene { Root = rootNode };
                return new SceneInfo(scene, m_Viewport, m_NodeIDs, m_NodeOpacity);
            }

            private void PreScanElement(XmlElement el)
            {
                string id = GetAttr(el, "id");
                if (!string.IsNullOrEmpty(id))
                    m_XmlById[id] = el;

                string tag = el.LocalName;
                if (tag == "style")
                {
                    m_StyleSheet.ParseCss(el.InnerText);
                    return;
                }
                if (tag == "linearGradient" || tag == "radialGradient")
                {
                    ParseGradientDef(el, tag == "radialGradient" ? GradientFillType.Radial : GradientFillType.Linear);
                    return;
                }

                for (XmlNode child = el.FirstChild; child != null; child = child.NextSibling)
                {
                    if (child is XmlElement childEl)
                        PreScanElement(childEl);
                }
            }

            private void PreParseClipPathsAndPatterns(XmlElement el)
            {
                string tag = el.LocalName;
                if (tag == "clipPath")
                {
                    string id = GetAttr(el, "id");
                    if (!string.IsNullOrEmpty(id))
                    {
                        var clipNode = new SceneNode { Children = new List<SceneNode>() };
                        string transformStr = GetAttr(el, "transform");
                        if (!string.IsNullOrEmpty(transformStr))
                            clipNode.Transform = ParseTransform(transformStr);
                        ParseChildren(el, clipNode, new SvgStyle(), m_RawViewport, useDepth: 0);
                        m_ClipPaths[id] = clipNode;
                    }
                    return;
                }
                if (tag == "pattern")
                {
                    string id = GetAttr(el, "id");
                    if (!string.IsNullOrEmpty(id))
                    {
                        float x = ParseLength(GetAttr(el, "x"), m_RawViewport.width, 0f);
                        float y = ParseLength(GetAttr(el, "y"), m_RawViewport.height, 0f);
                        float w = ParseLength(GetAttr(el, "width"), m_RawViewport.width, 0f);
                        float h = ParseLength(GetAttr(el, "height"), m_RawViewport.height, 0f);
                        var patNode = new SceneNode { Children = new List<SceneNode>() };
                        ParseChildren(el, patNode, new SvgStyle(), new Rect(x, y, w, h), useDepth: 0);
                        m_Patterns[id] = new PatternDef { Rect = new Rect(x, y, w, h), Node = patNode };
                    }
                    return;
                }

                for (XmlNode child = el.FirstChild; child != null; child = child.NextSibling)
                {
                    if (child is XmlElement childEl)
                        PreParseClipPathsAndPatterns(childEl);
                }
            }

            private void ParseGradientDef(XmlElement el, GradientFillType type)
            {
                string id = GetAttr(el, "id");
                if (string.IsNullOrEmpty(id))
                    return;

                var def = new GradientDef { Type = type };
                string href = GetHref(el);
                if (!string.IsNullOrEmpty(href) && href[0] == '#')
                    def.Href = href.Substring(1);

                string units = GetAttr(el, "gradientUnits");
                if (!string.IsNullOrEmpty(units))
                {
                    def.HasUnits = true;
                    def.UserSpaceOnUse = string.Equals(units.Trim(), "userSpaceOnUse", StringComparison.OrdinalIgnoreCase);
                }

                string spread = GetAttr(el, "spreadMethod");
                if (!string.IsNullOrEmpty(spread))
                {
                    def.HasSpread = true;
                    def.Addressing = ParseSpreadMethod(spread);
                }

                string gTransform = GetAttr(el, "gradientTransform");
                if (!string.IsNullOrEmpty(gTransform))
                {
                    def.HasTransform = true;
                    def.Transform = ParseTransform(gTransform);
                }

                def.X1 = GetAttr(el, "x1");
                def.Y1 = GetAttr(el, "y1");
                def.X2 = GetAttr(el, "x2");
                def.Y2 = GetAttr(el, "y2");
                def.Cx = GetAttr(el, "cx");
                def.Cy = GetAttr(el, "cy");
                def.R = GetAttr(el, "r");
                def.Fx = GetAttr(el, "fx");
                def.Fy = GetAttr(el, "fy");

                List<GradientStop> stops = null;
                for (XmlNode child = el.FirstChild; child != null; child = child.NextSibling)
                {
                    if (child is XmlElement stopEl && stopEl.LocalName == "stop")
                    {
                        if (stops == null)
                            stops = new List<GradientStop>(4);
                        stops.Add(ParseGradientStop(stopEl));
                    }
                }
                def.Stops = stops;
                m_Gradients[id] = def;
            }

            private GradientStop ParseGradientStop(XmlElement stopEl)
            {
                string offsetStr = GetAttr(stopEl, "offset");
                float offset = ParsePercentageOrFloat(offsetStr, 0f);
                offset = Mathf.Clamp01(offset);

                string stopColorStr = GetAttr(stopEl, "stop-color");
                string stopOpacityStr = GetAttr(stopEl, "stop-opacity");

                string styleStr = GetAttr(stopEl, "style");
                if (!string.IsNullOrEmpty(styleStr))
                {
                    var decls = SVGStyleSheet.ParseDeclarations(styleStr);
                    if (decls.TryGetValue("stop-color", out string sc))
                        stopColorStr = sc;
                    if (decls.TryGetValue("stop-opacity", out string so))
                        stopOpacityStr = so;
                }

                Color col = string.IsNullOrEmpty(stopColorStr) ? Color.black : ParseColor(stopColorStr, Color.black);
                if (!string.IsNullOrEmpty(stopOpacityStr))
                {
                    col.a *= Mathf.Clamp01(ParseFloat(stopOpacityStr, 1f));
                }

                return new GradientStop
                {
                    Color = col,
                    StopPercentage = offset
                };
            }

            private Rect ResolveRootViewport(XmlElement svgEl, out Rect viewBox, out bool hasViewBox)
            {
                viewBox = Rect.zero;
                hasViewBox = false;

                string vbStr = GetAttr(svgEl, "viewBox");
                if (!string.IsNullOrEmpty(vbStr))
                {
                    var nums = ParseFloatList(vbStr);
                    if (nums.Count >= 4)
                    {
                        viewBox = new Rect(nums[0], nums[1], nums[2], nums[3]);
                        hasViewBox = true;
                    }
                }

                float refW = m_WindowWidth > 0 ? m_WindowWidth : (hasViewBox ? viewBox.width : 0f);
                float refH = m_WindowHeight > 0 ? m_WindowHeight : (hasViewBox ? viewBox.height : 0f);

                string wStr = GetAttr(svgEl, "width");
                string hStr = GetAttr(svgEl, "height");
                string xStr = GetAttr(svgEl, "x");
                string yStr = GetAttr(svgEl, "y");

                float x = string.IsNullOrEmpty(xStr) ? 0f : ParseLength(xStr, refW, 0f);
                float y = string.IsNullOrEmpty(yStr) ? 0f : ParseLength(yStr, refH, 0f);
                float w = string.IsNullOrEmpty(wStr) ? (hasViewBox ? viewBox.width : m_WindowWidth) : ParseLength(wStr, refW, refW);
                float h = string.IsNullOrEmpty(hStr) ? (hasViewBox ? viewBox.height : m_WindowHeight) : ParseLength(hStr, refH, refH);

                return new Rect(x, y, w, h);
            }

            private static Matrix2D ComputeViewBoxMatrix(Rect viewBox, Rect viewport, string preserveAspectRatio)
            {
                if (viewBox.width <= 0f || viewBox.height <= 0f || viewport.width <= 0f || viewport.height <= 0f)
                    return Matrix2D.identity;

                float sx = viewport.width / viewBox.width;
                float sy = viewport.height / viewBox.height;

                string par = string.IsNullOrWhiteSpace(preserveAspectRatio) ? "xMidYMid meet" : preserveAspectRatio.Trim();
                if (par.StartsWith("none", StringComparison.OrdinalIgnoreCase))
                {
                    return Matrix2D.Translate(new Vector2(viewport.x, viewport.y)) *
                           Matrix2D.Scale(new Vector2(sx, sy)) *
                           Matrix2D.Translate(new Vector2(-viewBox.x, -viewBox.y));
                }

                bool slice = par.IndexOf("slice", StringComparison.OrdinalIgnoreCase) >= 0;
                float scale = slice ? Mathf.Max(sx, sy) : Mathf.Min(sx, sy);

                float alignX = 0.5f;
                if (par.IndexOf("xMin", StringComparison.OrdinalIgnoreCase) >= 0) alignX = 0f;
                else if (par.IndexOf("xMax", StringComparison.OrdinalIgnoreCase) >= 0) alignX = 1f;

                float alignY = 0.5f;
                if (par.IndexOf("YMin", StringComparison.OrdinalIgnoreCase) >= 0) alignY = 0f;
                else if (par.IndexOf("YMax", StringComparison.OrdinalIgnoreCase) >= 0) alignY = 1f;

                float tx = viewport.x + (viewport.width - viewBox.width * scale) * alignX - viewBox.x * scale;
                float ty = viewport.y + (viewport.height - viewBox.height * scale) * alignY - viewBox.y * scale;

                return Matrix2D.Translate(new Vector2(tx, ty)) * Matrix2D.Scale(new Vector2(scale, scale));
            }

            private void ParseChildren(XmlElement parentEl, SceneNode parentNode, SvgStyle parentStyle, Rect currentViewport, int useDepth)
            {
                for (XmlNode child = parentEl.FirstChild; child != null; child = child.NextSibling)
                {
                    if (!(child is XmlElement el))
                        continue;

                    SceneNode childNode = ParseElement(el, parentStyle, currentViewport, useDepth);
                    if (childNode != null)
                    {
                        if (parentNode.Children == null)
                            parentNode.Children = new List<SceneNode>();
                        parentNode.Children.Add(childNode);
                    }
                }
            }

            private SceneNode ParseElement(XmlElement el, SvgStyle parentStyle, Rect currentViewport, int useDepth = 0)
            {
                string tag = el.LocalName;
                switch (tag)
                {
                    case "defs":
                    case "style":
                    case "linearGradient":
                    case "radialGradient":
                    case "stop":
                    case "clipPath":
                    case "mask":
                    case "pattern":
                    case "symbol":
                    case "title":
                    case "desc":
                    case "metadata":
                    case "text":
                    case "tspan":
                    case "filter":
                        return null;
                }

                SvgStyle style = parentStyle.Clone();
                ApplyElementStyles(el, style, out float nodeOpacity);

                string id = GetAttr(el, "id");

                // display: none strips the element and its subtree from the scene graph
                if (string.Equals(style.Display, "none", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                var node = new SceneNode();
                if (!string.IsNullOrEmpty(id))
                    m_NodeIDs[id] = node;

                if (nodeOpacity != 1f)
                    m_NodeOpacity[node] = nodeOpacity;

                string transformAttr = GetAttr(el, "transform");
                if (!string.IsNullOrEmpty(transformAttr))
                    node.Transform = ParseTransform(transformAttr);

                string clipPathAttr = GetAttr(el, "clip-path");
                if (string.IsNullOrEmpty(clipPathAttr))
                {
                    string inlineStyle = GetAttr(el, "style");
                    if (!string.IsNullOrEmpty(inlineStyle))
                    {
                        var decls = SVGStyleSheet.ParseDeclarations(inlineStyle);
                        decls.TryGetValue("clip-path", out clipPathAttr);
                    }
                }
                if (!string.IsNullOrEmpty(clipPathAttr))
                {
                    string clipId = ExtractUrlId(clipPathAttr);
                    if (!string.IsNullOrEmpty(clipId) && m_ClipPaths.TryGetValue(clipId, out var clipNode))
                    {
                        node.Clipper = clipNode;
                    }
                }

                switch (tag)
                {
                    case "g":
                        ParseChildren(el, node, style, currentViewport, useDepth);
                        return node;

                    case "svg":
                        {
                            float x = ParseLength(GetAttr(el, "x"), currentViewport.width, 0f);
                            float y = ParseLength(GetAttr(el, "y"), currentViewport.height, 0f);
                            float w = ParseLength(GetAttr(el, "width"), currentViewport.width, currentViewport.width);
                            float h = ParseLength(GetAttr(el, "height"), currentViewport.height, currentViewport.height);
                            var subVp = new Rect(x, y, w, h);
                            if (x != 0f || y != 0f)
                                node.Transform = node.Transform * Matrix2D.Translate(new Vector2(x, y));

                            string vb = GetAttr(el, "viewBox");
                            SceneNode target = node;
                            if (!string.IsNullOrEmpty(vb))
                            {
                                var nums = ParseFloatList(vb);
                                if (nums.Count >= 4)
                                {
                                    var vbRect = new Rect(nums[0], nums[1], nums[2], nums[3]);
                                    Matrix2D vbMat = ComputeViewBoxMatrix(vbRect, new Rect(0f, 0f, w, h), GetAttr(el, "preserveAspectRatio"));
                                    var inner = new SceneNode { Transform = vbMat };
                                    node.Children = new List<SceneNode> { inner };
                                    target = inner;
                                }
                            }
                            ParseChildren(el, target, style, subVp, useDepth);
                            return node;
                        }

                    case "use":
                        {
                            if (useDepth >= 16)
                                return null;
                            string href = GetHref(el);
                            if (string.IsNullOrEmpty(href) || href[0] != '#')
                                return null;
                            string refId = href.Substring(1);
                            if (!m_XmlById.TryGetValue(refId, out var refEl))
                                return null;
                            if (!m_ActiveUseIds.Add(refId))
                                return null; // Cyclic <use> reference

                            try
                            {
                                float ux = ParseLength(GetAttr(el, "x"), currentViewport.width, 0f);
                                float uy = ParseLength(GetAttr(el, "y"), currentViewport.height, 0f);
                                if (ux != 0f || uy != 0f)
                                    node.Transform = node.Transform * Matrix2D.Translate(new Vector2(ux, uy));

                                if (refEl.LocalName == "symbol")
                                {
                                    ParseChildren(refEl, node, style, currentViewport, useDepth + 1);
                                }
                                else
                                {
                                    // Parse referenced element without overwriting its original NodeIDs entry
                                    SceneNode inst = ParseElementClone(refEl, style, currentViewport, useDepth + 1);
                                    if (inst != null)
                                    {
                                        node.Children = new List<SceneNode> { inst };
                                    }
                                }
                            }
                            finally
                            {
                                m_ActiveUseIds.Remove(refId);
                            }
                            return node;
                        }

                    case "rect":
                        {
                            Shape shape = ParseRect(el, style, currentViewport);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "circle":
                        {
                            Shape shape = ParseCircle(el, style, currentViewport);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "ellipse":
                        {
                            Shape shape = ParseEllipse(el, style, currentViewport);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "line":
                        {
                            Shape shape = ParseLine(el, style, currentViewport);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "polyline":
                        {
                            Shape shape = ParsePoly(el, style, closed: false);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "polygon":
                        {
                            Shape shape = ParsePoly(el, style, closed: true);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "path":
                        {
                            Shape shape = ParsePath(el, style);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    case "image":
                        {
                            Shape shape = ParseImage(el, style, currentViewport);
                            if (shape != null)
                                node.Shapes = new List<Shape> { shape };
                            return node;
                        }

                    default:
                        return null;
                }
            }

            private SceneNode ParseElementClone(XmlElement refEl, SvgStyle style, Rect currentViewport, int useDepth)
            {
                string origId = GetAttr(refEl, "id");
                SceneNode existingIdNode = null;
                bool hadId = !string.IsNullOrEmpty(origId) && m_NodeIDs.TryGetValue(origId, out existingIdNode);
                SceneNode result = ParseElement(refEl, style, currentViewport, useDepth);
                if (!string.IsNullOrEmpty(origId))
                {
                    if (hadId) m_NodeIDs[origId] = existingIdNode;
                    else m_NodeIDs.Remove(origId);
                }
                return result;
            }

            private void ApplyElementStyles(XmlElement el, SvgStyle style, out float elementOpacity)
            {
                elementOpacity = 1f;

                // W3C SVG 1.1 Section 6.4 CSS cascade: presentation attributes (specificity 0) come BEFORE author <style> rules
                // 1. Presentation attributes
                if (el.HasAttributes)
                {
                    for (int i = 0; i < el.Attributes.Count; i++)
                    {
                        XmlAttribute attr = el.Attributes[i];
                        ApplyStyleProperty(attr.LocalName, attr.Value, style, ref elementOpacity);
                    }
                }

                // 2. Tag CSS rule
                if (m_StyleSheet.TryGetRule(el.LocalName, out var tagRules))
                    ApplyStyleDictionary(tagRules, style, ref elementOpacity);

                // 3. Class CSS rules
                string classAttr = GetAttr(el, "class");
                if (!string.IsNullOrEmpty(classAttr))
                {
                    string[] classes = classAttr.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < classes.Length; i++)
                    {
                        if (m_StyleSheet.TryGetRule("." + classes[i], out var clsRules))
                            ApplyStyleDictionary(clsRules, style, ref elementOpacity);
                        if (m_StyleSheet.TryGetRule(el.LocalName + "." + classes[i], out var tagClsRules))
                            ApplyStyleDictionary(tagClsRules, style, ref elementOpacity);
                    }
                }

                // 4. ID CSS rule
                string id = GetAttr(el, "id");
                if (!string.IsNullOrEmpty(id) && m_StyleSheet.TryGetRule("#" + id, out var idRules))
                    ApplyStyleDictionary(idRules, style, ref elementOpacity);

                // 5. Inline style attribute (highest precedence)
                string inlineStyle = GetAttr(el, "style");
                if (!string.IsNullOrEmpty(inlineStyle))
                {
                    var decls = SVGStyleSheet.ParseDeclarations(inlineStyle);
                    ApplyStyleDictionary(decls, style, ref elementOpacity);
                }
            }

            private void ApplyStyleDictionary(Dictionary<string, string> dict, SvgStyle style, ref float elementOpacity)
            {
                foreach (var kv in dict)
                {
                    ApplyStyleProperty(kv.Key, kv.Value, style, ref elementOpacity);
                }
            }

            private void ApplyStyleProperty(string name, string value, SvgStyle style, ref float elementOpacity)
            {
                if (string.IsNullOrEmpty(value))
                    return;

                string v = value.Trim();
                if (string.Equals(v, "inherit", StringComparison.OrdinalIgnoreCase))
                    return;

                switch (name.ToLowerInvariant())
                {
                    case "color":
                        style.Color = ParseColor(v, style.Color);
                        break;
                    case "fill":
                        style.Fill = v;
                        break;
                    case "fill-opacity":
                        style.FillOpacity = Mathf.Clamp01(ParseFloat(v, 1f));
                        break;
                    case "fill-rule":
                        style.FillRule = string.Equals(v, "evenodd", StringComparison.OrdinalIgnoreCase)
                            ? FillMode.OddEven
                            : FillMode.NonZero;
                        break;
                    case "stroke":
                        style.Stroke = v;
                        break;
                    case "stroke-width":
                        style.StrokeWidth = Mathf.Max(0f, ParseLength(v, m_RawViewport.width, 1f));
                        break;
                    case "stroke-opacity":
                        style.StrokeOpacity = Mathf.Clamp01(ParseFloat(v, 1f));
                        break;
                    case "stroke-linecap":
                        if (string.Equals(v, "round", StringComparison.OrdinalIgnoreCase))
                            style.StrokeLineCap = PathEnding.Round;
                        else if (string.Equals(v, "square", StringComparison.OrdinalIgnoreCase))
                            style.StrokeLineCap = PathEnding.Square;
                        else
                            style.StrokeLineCap = PathEnding.Chop;
                        break;
                    case "stroke-linejoin":
                        if (string.Equals(v, "round", StringComparison.OrdinalIgnoreCase))
                            style.StrokeLineJoin = PathCorner.Round;
                        else if (string.Equals(v, "bevel", StringComparison.OrdinalIgnoreCase))
                            style.StrokeLineJoin = PathCorner.Beveled;
                        else
                            style.StrokeLineJoin = PathCorner.Tipped;
                        break;
                    case "stroke-miterlimit":
                        style.StrokeMiterLimit = Mathf.Max(1f, ParseFloat(v, 4f));
                        break;
                    case "stroke-dasharray":
                        if (string.Equals(v, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            style.StrokeDashArray = null;
                        }
                        else
                        {
                            style.StrokeDashArray = ParseDashArray(v, m_RawViewport.width);
                        }
                        break;
                    case "stroke-dashoffset":
                        style.StrokeDashOffset = ParseLength(v, m_RawViewport.width, 0f);
                        break;
                    case "opacity":
                        elementOpacity = Mathf.Clamp01(ParseFloat(v, 1f));
                        break;
                    case "display":
                        style.Display = v;
                        break;
                    case "visibility":
                        style.Visibility = v;
                        break;
                }
            }

            private void ApplyFillAndStroke(Shape shape, SvgStyle style)
            {
                if (string.Equals(style.Visibility, "hidden", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(style.Visibility, "collapse", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                Rect shapeBounds = ComputeShapeLocalBounds(shape);

                if (!string.IsNullOrEmpty(style.Fill) && !string.Equals(style.Fill, "none", StringComparison.OrdinalIgnoreCase))
                {
                    shape.Fill = ResolvePaint(style.Fill, style.FillOpacity, style.FillRule, style.Color, shapeBounds, out Matrix2D fillTransform);
                    shape.FillTransform = fillTransform;
                }

                if (!string.IsNullOrEmpty(style.Stroke) &&
                    !string.Equals(style.Stroke, "none", StringComparison.OrdinalIgnoreCase) &&
                    style.StrokeWidth > 0f)
                {
                    IFill strokeFill = ResolvePaint(style.Stroke, style.StrokeOpacity, FillMode.NonZero, style.Color, shapeBounds, out Matrix2D strokeFillTransform);
                    if (strokeFill != null)
                    {
                        var stroke = new Stroke
                        {
                            Fill = strokeFill,
                            FillTransform = strokeFillTransform,
                            HalfThickness = style.StrokeWidth * 0.5f,
                            Pattern = style.StrokeDashArray,
                            PatternOffset = style.StrokeDashOffset,
                            TippedCornerLimit = style.StrokeMiterLimit
                        };
                        shape.PathProps = new PathProperties
                        {
                            Stroke = stroke,
                            Head = style.StrokeLineCap,
                            Tail = style.StrokeLineCap,
                            Corners = style.StrokeLineJoin
                        };
                    }
                }
            }

            private IFill ResolvePaint(
                string paintStr,
                float opacity,
                FillMode fillMode,
                Color currentColor,
                Rect shapeBounds,
                out Matrix2D fillTransform)
            {
                fillTransform = Matrix2D.identity;
                if (string.IsNullOrEmpty(paintStr) || string.Equals(paintStr, "none", StringComparison.OrdinalIgnoreCase))
                    return null;

                string urlId = ExtractUrlId(paintStr);
                if (!string.IsNullOrEmpty(urlId))
                {
                    if (m_Gradients.ContainsKey(urlId))
                    {
                        return ResolveGradientFill(urlId, opacity, fillMode, shapeBounds, out fillTransform);
                    }
                    if (m_Patterns.TryGetValue(urlId, out var pat))
                    {
                        return new PatternFill
                        {
                            Pattern = pat.Node,
                            Rect = pat.Rect,
                            Opacity = opacity,
                            Mode = fillMode
                        };
                    }
                    return null;
                }

                Color c = ParseColor(paintStr, currentColor);
                c.a *= opacity;
                return new SolidFill
                {
                    Color = c,
                    Opacity = 1f,
                    Mode = fillMode
                };
            }

            private GradientFill ResolveGradientFill(
                string id,
                float opacity,
                FillMode fillMode,
                Rect shapeBounds,
                out Matrix2D fillTransform)
            {
                fillTransform = Matrix2D.identity;

                // Walk href inheritance chain
                var chain = new List<GradientDef>(4);
                var visited = new HashSet<string>(StringComparer.Ordinal);
                string curId = id;
                while (!string.IsNullOrEmpty(curId) && visited.Add(curId) && m_Gradients.TryGetValue(curId, out var def))
                {
                    chain.Add(def);
                    curId = def.Href;
                }

                if (chain.Count == 0)
                    return null;

                GradientDef primary = chain[0];
                bool userSpace = false;
                AddressMode addressing = AddressMode.Clamp;
                Matrix2D gradTransform = Matrix2D.identity;
                List<GradientStop> stops = null;

                string x1Str = null, y1Str = null, x2Str = null, y2Str = null;
                string cxStr = null, cyStr = null, rStr = null, fxStr = null, fyStr = null;
                bool hasUnits = false, hasSpread = false, hasTransform = false;

                for (int i = 0; i < chain.Count; i++)
                {
                    GradientDef d = chain[i];
                    if (!hasUnits && d.HasUnits) { userSpace = d.UserSpaceOnUse; hasUnits = true; }
                    if (!hasSpread && d.HasSpread) { addressing = d.Addressing; hasSpread = true; }
                    if (!hasTransform && d.HasTransform) { gradTransform = d.Transform; hasTransform = true; }
                    if (stops == null && d.Stops != null && d.Stops.Count > 0) stops = d.Stops;
                    if (x1Str == null && d.X1 != null) x1Str = d.X1;
                    if (y1Str == null && d.Y1 != null) y1Str = d.Y1;
                    if (x2Str == null && d.X2 != null) x2Str = d.X2;
                    if (y2Str == null && d.Y2 != null) y2Str = d.Y2;
                    if (cxStr == null && d.Cx != null) cxStr = d.Cx;
                    if (cyStr == null && d.Cy != null) cyStr = d.Cy;
                    if (rStr == null && d.R != null) rStr = d.R;
                    if (fxStr == null && d.Fx != null) fxStr = d.Fx;
                    if (fyStr == null && d.Fy != null) fyStr = d.Fy;
                }

                var cacheKey = (id, opacity, fillMode);
                if (!m_GradientFillCache.TryGetValue(cacheKey, out GradientFill fill))
                {
                    GradientStop[] stopArr = stops != null ? stops.ToArray() : new[]
                    {
                        new GradientStop { Color = Color.black, StopPercentage = 0f },
                        new GradientStop { Color = Color.white, StopPercentage = 1f }
                    };

                    fill = new GradientFill
                    {
                        Type = primary.Type,
                        Stops = stopArr,
                        Addressing = addressing,
                        Opacity = opacity,
                        Mode = fillMode
                    };
                    m_GradientFillCache[cacheKey] = fill;
                }

                Matrix2D normToLocal = Matrix2D.Translate(new Vector2(shapeBounds.x, shapeBounds.y)) *
                                       Matrix2D.Scale(new Vector2(
                                           shapeBounds.width > VectorUtils.Epsilon ? shapeBounds.width : 1f,
                                           shapeBounds.height > VectorUtils.Epsilon ? shapeBounds.height : 1f));

                if (primary.Type == GradientFillType.Linear)
                {
                    float refW = userSpace ? (m_RawViewport.width > 0f ? m_RawViewport.width : 1f) : 1f;
                    float refH = userSpace ? (m_RawViewport.height > 0f ? m_RawViewport.height : 1f) : 1f;

                    float x1 = ParseGradientCoord(x1Str, refW, 0f, userSpace);
                    float y1 = ParseGradientCoord(y1Str, refH, 0f, userSpace);
                    float x2 = ParseGradientCoord(x2Str, refW, userSpace ? refW : 1f, userSpace);
                    float y2 = ParseGradientCoord(y2Str, refH, 0f, userSpace);

                    Vector2 a = new Vector2(x1, y1);
                    Vector2 d = new Vector2(x2 - x1, y2 - y1);
                    float len = d.magnitude;
                    if (len > VectorUtils.Epsilon)
                    {
                        float angle = Mathf.Atan2(d.y, d.x);
                        Matrix2D gradToSpace = gradTransform *
                                               Matrix2D.Translate(a) *
                                               Matrix2D.RotateRH(angle) *
                                               Matrix2D.Scale(new Vector2(len, len));
                        Matrix2D spaceToGrad = gradToSpace.Inverse();
                        fillTransform = userSpace ? (spaceToGrad * normToLocal) : spaceToGrad;
                    }
                }
                else
                {
                    float refW = userSpace ? (m_RawViewport.width > 0f ? m_RawViewport.width : 1f) : 1f;
                    float refH = userSpace ? (m_RawViewport.height > 0f ? m_RawViewport.height : 1f) : 1f;
                    float refDiag = userSpace ? Mathf.Sqrt((refW * refW + refH * refH) * 0.5f) : 1f;

                    float cx = ParseGradientCoord(cxStr, refW, 0.5f * refW, userSpace);
                    float cy = ParseGradientCoord(cyStr, refH, 0.5f * refH, userSpace);
                    float r = ParseGradientCoord(rStr, refDiag, 0.5f * refDiag, userSpace);
                    float fx = fxStr != null ? ParseGradientCoord(fxStr, refW, cx, userSpace) : cx;
                    float fy = fyStr != null ? ParseGradientCoord(fyStr, refH, cy, userSpace) : cy;

                    if (r > VectorUtils.Epsilon)
                    {
                        Vector2 focus = new Vector2((fx - cx) / r, (fy - cy) / r);
                        float fLen = focus.magnitude;
                        if (fLen >= 0.999f)
                            focus *= 0.999f / fLen;
                        fill.RadialFocus = focus;

                        Matrix2D gradToSpace = gradTransform *
                                               Matrix2D.Translate(new Vector2(cx, cy)) *
                                               Matrix2D.Scale(new Vector2(2f * r, 2f * r)) *
                                               Matrix2D.Translate(new Vector2(-0.5f, -0.5f));
                        Matrix2D spaceToGrad = gradToSpace.Inverse();
                        fillTransform = userSpace ? (spaceToGrad * normToLocal) : spaceToGrad;
                    }
                }

                return fill;
            }

            private float ParseGradientCoord(string raw, float reference, float defaultVal, bool userSpace)
            {
                if (string.IsNullOrEmpty(raw))
                    return defaultVal;
                string s = raw.Trim();
                if (s.EndsWith("%", StringComparison.Ordinal))
                {
                    float pct = ParseFloat(s.Substring(0, s.Length - 1), 0f) * 0.01f;
                    return userSpace ? pct * reference : pct;
                }
                if (userSpace)
                    return ParseLength(s, reference, defaultVal);
                return ParseFloat(s, defaultVal);
            }

            private static Rect ComputeShapeLocalBounds(Shape shape)
            {
                if (shape == null || shape.Contours == null || shape.Contours.Length == 0)
                    return Rect.zero;

                float minX = float.PositiveInfinity;
                float minY = float.PositiveInfinity;
                float maxX = float.NegativeInfinity;
                float maxY = float.NegativeInfinity;
                bool any = false;

                for (int c = 0; c < shape.Contours.Length; c++)
                {
                    var contour = shape.Contours[c];
                    if (contour.Segments == null || contour.Segments.Length == 0)
                        continue;

                    int segCount = VectorUtils.SegmentCountInPath(contour.Segments, contour.Closed);
                    if (segCount == 0)
                    {
                        Vector2 p = contour.Segments[0].P0;
                        if (p.x < minX) minX = p.x;
                        if (p.y < minY) minY = p.y;
                        if (p.x > maxX) maxX = p.x;
                        if (p.y > maxY) maxY = p.y;
                        any = true;
                        continue;
                    }

                    for (int i = 0; i < segCount; i++)
                    {
                        VectorUtils.Bounds(VectorUtils.PathSegmentAtIndex(contour.Segments, i), out var bMin, out var bMax);
                        if (bMin.x < minX) minX = bMin.x;
                        if (bMin.y < minY) minY = bMin.y;
                        if (bMax.x > maxX) maxX = bMax.x;
                        if (bMax.y > maxY) maxY = bMax.y;
                        any = true;
                    }
                }

                return any ? Rect.MinMaxRect(minX, minY, maxX, maxY) : Rect.zero;
            }

            private Shape ParseRect(XmlElement el, SvgStyle style, Rect vp)
            {
                float x = ParseLength(GetAttr(el, "x"), vp.width, 0f);
                float y = ParseLength(GetAttr(el, "y"), vp.height, 0f);
                float w = ParseLength(GetAttr(el, "width"), vp.width, 0f);
                float h = ParseLength(GetAttr(el, "height"), vp.height, 0f);
                if (w <= 0f || h <= 0f)
                    return null;

                string rxStr = GetAttr(el, "rx");
                string ryStr = GetAttr(el, "ry");
                float rx = 0f, ry = 0f;
                if (!string.IsNullOrEmpty(rxStr) && !string.IsNullOrEmpty(ryStr))
                {
                    rx = Mathf.Max(0f, ParseLength(rxStr, vp.width, 0f));
                    ry = Mathf.Max(0f, ParseLength(ryStr, vp.height, 0f));
                }
                else if (!string.IsNullOrEmpty(rxStr))
                {
                    rx = ry = Mathf.Max(0f, ParseLength(rxStr, vp.width, 0f));
                }
                else if (!string.IsNullOrEmpty(ryStr))
                {
                    rx = ry = Mathf.Max(0f, ParseLength(ryStr, vp.height, 0f));
                }

                var shape = new Shape();
                var rVec = new Vector2(rx, ry);
                VectorUtils.MakeRectangleShape(shape, new Rect(x, y, w, h), rVec, rVec, rVec, rVec);
                ApplyFillAndStroke(shape, style);
                return shape;
            }

            private Shape ParseCircle(XmlElement el, SvgStyle style, Rect vp)
            {
                float cx = ParseLength(GetAttr(el, "cx"), vp.width, 0f);
                float cy = ParseLength(GetAttr(el, "cy"), vp.height, 0f);
                float r = ParseLength(GetAttr(el, "r"), Mathf.Sqrt((vp.width * vp.width + vp.height * vp.height) * 0.5f), 0f);
                if (r <= 0f)
                    return null;

                var shape = new Shape();
                VectorUtils.MakeCircleShape(shape, new Vector2(cx, cy), r);
                ApplyFillAndStroke(shape, style);
                return shape;
            }

            private Shape ParseEllipse(XmlElement el, SvgStyle style, Rect vp)
            {
                float cx = ParseLength(GetAttr(el, "cx"), vp.width, 0f);
                float cy = ParseLength(GetAttr(el, "cy"), vp.height, 0f);
                float rx = ParseLength(GetAttr(el, "rx"), vp.width, 0f);
                float ry = ParseLength(GetAttr(el, "ry"), vp.height, 0f);
                if (rx <= 0f || ry <= 0f)
                    return null;

                var shape = new Shape();
                VectorUtils.MakeEllipseShape(shape, new Vector2(cx, cy), rx, ry);
                ApplyFillAndStroke(shape, style);
                return shape;
            }

            private Shape ParseLine(XmlElement el, SvgStyle style, Rect vp)
            {
                float x1 = ParseLength(GetAttr(el, "x1"), vp.width, 0f);
                float y1 = ParseLength(GetAttr(el, "y1"), vp.height, 0f);
                float x2 = ParseLength(GetAttr(el, "x2"), vp.width, 0f);
                float y2 = ParseLength(GetAttr(el, "y2"), vp.height, 0f);

                var shape = new Shape
                {
                    Contours = new[]
                    {
                        new BezierContour
                        {
                            Segments = VectorUtils.MakePathLine(new Vector2(x1, y1), new Vector2(x2, y2)),
                            Closed = false
                        }
                    }
                };
                // Lines do not have an interior fill in SVG 1.1
                var lineStyle = style.Clone();
                lineStyle.Fill = "none";
                ApplyFillAndStroke(shape, lineStyle);
                return shape;
            }

            private Shape ParsePoly(XmlElement el, SvgStyle style, bool closed)
            {
                string ptsStr = GetAttr(el, "points");
                if (string.IsNullOrWhiteSpace(ptsStr))
                    return null;

                var nums = ParseFloatList(ptsStr);
                int ptCount = nums.Count / 2;
                if (ptCount < 2)
                    return null;

                var segs = new BezierPathSegment[ptCount];
                for (int i = 0; i < ptCount; i++)
                {
                    Vector2 p0 = new Vector2(nums[i * 2], nums[i * 2 + 1]);
                    if (i < ptCount - 1 || closed)
                    {
                        int next = (i + 1) % ptCount;
                        Vector2 p3 = new Vector2(nums[next * 2], nums[next * 2 + 1]);
                        Vector2 d = p3 - p0;
                        segs[i] = new BezierPathSegment
                        {
                            P0 = p0,
                            P1 = p0 + d * (1f / 3f),
                            P2 = p0 + d * (2f / 3f)
                        };
                    }
                    else
                    {
                        segs[i] = new BezierPathSegment { P0 = p0 };
                    }
                }

                var shape = new Shape
                {
                    Contours = new[]
                    {
                        new BezierContour { Segments = segs, Closed = closed }
                    }
                };
                ApplyFillAndStroke(shape, style);
                return shape;
            }

            private Shape ParseImage(XmlElement el, SvgStyle style, Rect vp)
            {
                float x = ParseLength(GetAttr(el, "x"), vp.width, 0f);
                float y = ParseLength(GetAttr(el, "y"), vp.height, 0f);
                float w = ParseLength(GetAttr(el, "width"), vp.width, 0f);
                float h = ParseLength(GetAttr(el, "height"), vp.height, 0f);
                if (w <= 0f || h <= 0f)
                    return null;

                string href = GetHref(el);
                if (string.IsNullOrEmpty(href))
                    return null;

                Texture2D tex = LoadImageHref(href);
                if (tex == null)
                    return null;

                var shape = new Shape();
                VectorUtils.MakeRectangleShape(shape, new Rect(x, y, w, h));
                shape.Fill = new TextureFill
                {
                    Texture = tex,
                    Addressing = AddressMode.Clamp,
                    Opacity = 1f,
                    Mode = FillMode.NonZero
                };
                // SVG Y is top-down while Texture2D V is bottom-up
                shape.FillTransform = Matrix2D.Translate(new Vector2(0f, 1f)) * Matrix2D.Scale(new Vector2(1f, -1f));
                return shape;
            }

            private static Texture2D LoadImageHref(string href)
            {
                string trimmed = href.Trim();
                if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    int commaIdx = trimmed.IndexOf(',');
                    if (commaIdx < 0)
                        return null;
                    string header = trimmed.Substring(5, commaIdx - 5);
                    if (header.IndexOf(";base64", StringComparison.OrdinalIgnoreCase) < 0)
                        return null;

                    // Case-insensitive MIME check (image/png, image/jpeg, image/jpg)
                    string mime = header.Split(';')[0].Trim();
                    if (!mime.Equals("image/png", StringComparison.OrdinalIgnoreCase) &&
                        !mime.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase) &&
                        !mime.Equals("image/jpg", StringComparison.OrdinalIgnoreCase))
                    {
                        return null;
                    }

                    string b64 = trimmed.Substring(commaIdx + 1).Trim();
                    byte[] bytes = Convert.FromBase64String(b64);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: false))
                    {
                        UnityEngine.Object.DestroyImmediate(tex);
                        return null;
                    }
                    return tex;
                }

#if UNITY_EDITOR
                if (trimmed.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(trimmed);
                }
#endif
                return null;
            }

            private Shape ParsePath(XmlElement el, SvgStyle style)
            {
                string d = GetAttr(el, "d");
                if (string.IsNullOrWhiteSpace(d))
                    return null;

                var contours = ParsePathData(d);
                if (contours.Count == 0)
                    return null;

                var shape = new Shape { Contours = contours.ToArray() };
                ApplyFillAndStroke(shape, style);
                return shape;
            }

            private static List<BezierContour> ParsePathData(string d)
            {
                var contours = new List<BezierContour>();
                var currentSegs = new List<BezierPathSegment>(16);

                int i = 0;
                int len = d.Length;
                SkipPathSeparators(d, ref i);
                if (i >= len)
                    return contours;

                if (d[i] != 'M' && d[i] != 'm')
                {
                    throw new FormatException("SVG path data must begin with a MoveTo ('M' or 'm') command.");
                }

                Vector2 cur = Vector2.zero;
                Vector2 subpathStart = Vector2.zero;
                Vector2 lastCubicCtrl = Vector2.zero;
                Vector2 lastQuadCtrl = Vector2.zero;
                char prevCmd = '\0';
                char cmd = '\0';

                while (i < len)
                {
                    SkipPathSeparators(d, ref i);
                    if (i >= len)
                        break;

                    char ch = d[i];
                    if (char.IsLetter(ch))
                    {
                        cmd = ch;
                        i++;
                    }
                    else if (cmd == '\0')
                    {
                        throw new FormatException("Unexpected token in SVG path data.");
                    }

                    bool isRel = char.IsLower(cmd);
                    char upper = char.ToUpperInvariant(cmd);

                    switch (upper)
                    {
                        case 'M':
                            {
                                if (currentSegs.Count > 0)
                                {
                                    FinalizeSubpath(contours, currentSegs, cur, closed: false);
                                }
                                float mx = ReadPathFloat(d, ref i);
                                float my = ReadPathFloat(d, ref i);
                                cur = isRel ? new Vector2(cur.x + mx, cur.y + my) : new Vector2(mx, my);
                                subpathStart = cur;
                                prevCmd = cmd;
                                // Subsequent coordinate pairs after M/m are treated as implicit L/l
                                cmd = isRel ? 'l' : 'L';
                                break;
                            }

                        case 'L':
                            {
                                float lx = ReadPathFloat(d, ref i);
                                float ly = ReadPathFloat(d, ref i);
                                Vector2 next = isRel ? new Vector2(cur.x + lx, cur.y + ly) : new Vector2(lx, ly);
                                AppendLinear(currentSegs, cur, next);
                                cur = next;
                                prevCmd = cmd;
                                break;
                            }

                        case 'H':
                            {
                                float hx = ReadPathFloat(d, ref i);
                                Vector2 next = new Vector2(isRel ? cur.x + hx : hx, cur.y);
                                AppendLinear(currentSegs, cur, next);
                                cur = next;
                                prevCmd = cmd;
                                break;
                            }

                        case 'V':
                            {
                                float vy = ReadPathFloat(d, ref i);
                                Vector2 next = new Vector2(cur.x, isRel ? cur.y + vy : vy);
                                AppendLinear(currentSegs, cur, next);
                                cur = next;
                                prevCmd = cmd;
                                break;
                            }

                        case 'C':
                            {
                                float x1 = ReadPathFloat(d, ref i);
                                float y1 = ReadPathFloat(d, ref i);
                                float x2 = ReadPathFloat(d, ref i);
                                float y2 = ReadPathFloat(d, ref i);
                                float x3 = ReadPathFloat(d, ref i);
                                float y3 = ReadPathFloat(d, ref i);
                                Vector2 p1 = isRel ? new Vector2(cur.x + x1, cur.y + y1) : new Vector2(x1, y1);
                                Vector2 p2 = isRel ? new Vector2(cur.x + x2, cur.y + y2) : new Vector2(x2, y2);
                                Vector2 p3 = isRel ? new Vector2(cur.x + x3, cur.y + y3) : new Vector2(x3, y3);
                                currentSegs.Add(new BezierPathSegment { P0 = cur, P1 = p1, P2 = p2 });
                                lastCubicCtrl = p2;
                                cur = p3;
                                prevCmd = cmd;
                                break;
                            }

                        case 'S':
                            {
                                float x2 = ReadPathFloat(d, ref i);
                                float y2 = ReadPathFloat(d, ref i);
                                float x3 = ReadPathFloat(d, ref i);
                                float y3 = ReadPathFloat(d, ref i);
                                char pu = char.ToUpperInvariant(prevCmd);
                                Vector2 p1 = (pu == 'C' || pu == 'S') ? (2f * cur - lastCubicCtrl) : cur;
                                Vector2 p2 = isRel ? new Vector2(cur.x + x2, cur.y + y2) : new Vector2(x2, y2);
                                Vector2 p3 = isRel ? new Vector2(cur.x + x3, cur.y + y3) : new Vector2(x3, y3);
                                currentSegs.Add(new BezierPathSegment { P0 = cur, P1 = p1, P2 = p2 });
                                lastCubicCtrl = p2;
                                cur = p3;
                                prevCmd = cmd;
                                break;
                            }

                        case 'Q':
                            {
                                float qx = ReadPathFloat(d, ref i);
                                float qy = ReadPathFloat(d, ref i);
                                float ex = ReadPathFloat(d, ref i);
                                float ey = ReadPathFloat(d, ref i);
                                Vector2 qCtrl = isRel ? new Vector2(cur.x + qx, cur.y + qy) : new Vector2(qx, qy);
                                Vector2 end = isRel ? new Vector2(cur.x + ex, cur.y + ey) : new Vector2(ex, ey);
                                BezierSegment cub = VectorUtils.QuadraticToCubic(cur, qCtrl, end);
                                currentSegs.Add(new BezierPathSegment { P0 = cub.P0, P1 = cub.P1, P2 = cub.P2 });
                                lastQuadCtrl = qCtrl;
                                cur = end;
                                prevCmd = cmd;
                                break;
                            }

                        case 'T':
                            {
                                float ex = ReadPathFloat(d, ref i);
                                float ey = ReadPathFloat(d, ref i);
                                char pu = char.ToUpperInvariant(prevCmd);
                                Vector2 qCtrl = (pu == 'Q' || pu == 'T') ? (2f * cur - lastQuadCtrl) : cur;
                                Vector2 end = isRel ? new Vector2(cur.x + ex, cur.y + ey) : new Vector2(ex, ey);
                                BezierSegment cub = VectorUtils.QuadraticToCubic(cur, qCtrl, end);
                                currentSegs.Add(new BezierPathSegment { P0 = cub.P0, P1 = cub.P1, P2 = cub.P2 });
                                lastQuadCtrl = qCtrl;
                                cur = end;
                                prevCmd = cmd;
                                break;
                            }

                        case 'A':
                            {
                                float rx = ReadPathFloat(d, ref i);
                                float ry = ReadPathFloat(d, ref i);
                                float xAxisRot = ReadPathFloat(d, ref i);
                                bool largeArc = ReadPathFlag(d, ref i);
                                bool sweep = ReadPathFlag(d, ref i);
                                float ex = ReadPathFloat(d, ref i);
                                float ey = ReadPathFloat(d, ref i);
                                Vector2 end = isRel ? new Vector2(cur.x + ex, cur.y + ey) : new Vector2(ex, ey);
                                AppendEllipticalArc(currentSegs, cur, rx, ry, xAxisRot, largeArc, sweep, end);
                                cur = end;
                                prevCmd = cmd;
                                break;
                            }

                        case 'Z':
                            {
                                if (currentSegs.Count > 0)
                                {
                                    if ((cur - subpathStart).sqrMagnitude > VectorUtils.Epsilon)
                                    {
                                        AppendLinear(currentSegs, cur, subpathStart);
                                    }
                                    FinalizeSubpath(contours, currentSegs, subpathStart, closed: true);
                                }
                                cur = subpathStart;
                                prevCmd = cmd;
                                cmd = '\0';
                                break;
                            }

                        default:
                            throw new FormatException($"Unknown SVG path command '{cmd}'.");
                    }
                }

                if (currentSegs.Count > 0)
                {
                    FinalizeSubpath(contours, currentSegs, cur, closed: false);
                }

                return contours;
            }

            private static void FinalizeSubpath(List<BezierContour> contours, List<BezierPathSegment> segs, Vector2 endPt, bool closed)
            {
                if (segs.Count == 0)
                    return;

                if (closed)
                {
                    contours.Add(new BezierContour { Segments = segs.ToArray(), Closed = true });
                }
                else
                {
                    segs.Add(new BezierPathSegment { P0 = endPt });
                    contours.Add(new BezierContour { Segments = segs.ToArray(), Closed = false });
                }
                segs.Clear();
            }

            private static void AppendLinear(List<BezierPathSegment> segs, Vector2 from, Vector2 to)
            {
                Vector2 d = to - from;
                segs.Add(new BezierPathSegment
                {
                    P0 = from,
                    P1 = from + d * (1f / 3f),
                    P2 = from + d * (2f / 3f)
                });
            }

            // W3C SVG 1.1 Appendix F.6 endpoint-to-center elliptical arc conversion
            private static void AppendEllipticalArc(
                List<BezierPathSegment> segs,
                Vector2 p0,
                float rxIn,
                float ryIn,
                float xAxisRotationDeg,
                bool largeArcFlag,
                bool sweepFlag,
                Vector2 p1)
            {
                if ((p1 - p0).sqrMagnitude <= VectorUtils.Epsilon * VectorUtils.Epsilon)
                    return;

                double rx = Math.Abs(rxIn);
                double ry = Math.Abs(ryIn);
                if (rx <= 1e-6 || ry <= 1e-6)
                {
                    AppendLinear(segs, p0, p1);
                    return;
                }

                double phi = xAxisRotationDeg * (Math.PI / 180.0);
                double cosPhi = Math.Cos(phi);
                double sinPhi = Math.Sin(phi);

                double dx2 = (p0.x - p1.x) * 0.5;
                double dy2 = (p0.y - p1.y) * 0.5;

                double x1p = cosPhi * dx2 + sinPhi * dy2;
                double y1p = -sinPhi * dx2 + cosPhi * dy2;

                // Ensure radii are large enough (F.6.6)
                double lambda = (x1p * x1p) / (rx * rx) + (y1p * y1p) / (ry * ry);
                if (lambda > 1.0)
                {
                    double sqrtLambda = Math.Sqrt(lambda);
                    rx *= sqrtLambda;
                    ry *= sqrtLambda;
                }

                double rx2 = rx * rx;
                double ry2 = ry * ry;
                double x1p2 = x1p * x1p;
                double y1p2 = y1p * y1p;

                double num = Math.Max(0.0, rx2 * ry2 - rx2 * y1p2 - ry2 * x1p2);
                double den = rx2 * y1p2 + ry2 * x1p2;
                double coef = den > 1e-12 ? Math.Sqrt(num / den) : 0.0;
                if (largeArcFlag == sweepFlag)
                    coef = -coef;

                double cxp = coef * (rx * y1p / ry);
                double cyp = coef * (-ry * x1p / rx);

                double cx = cosPhi * cxp - sinPhi * cyp + (p0.x + p1.x) * 0.5;
                double cy = sinPhi * cxp + cosPhi * cyp + (p0.y + p1.y) * 0.5;

                double ux = (x1p - cxp) / rx;
                double uy = (y1p - cyp) / ry;
                double vx = (-x1p - cxp) / rx;
                double vy = (-y1p - cyp) / ry;

                double theta1 = VectorAngle(1.0, 0.0, ux, uy);
                double deltaTheta = VectorAngle(ux, uy, vx, vy);
                if (!sweepFlag && deltaTheta > 0.0)
                    deltaTheta -= 2.0 * Math.PI;
                else if (sweepFlag && deltaTheta < 0.0)
                    deltaTheta += 2.0 * Math.PI;

                int segCount = Math.Max(1, (int)Math.Ceiling(Math.Abs(deltaTheta) / (Math.PI * 0.5)));
                double step = deltaTheta / segCount;
                double alpha = (4.0 / 3.0) * Math.Tan(step * 0.25);

                for (int s = 0; s < segCount; s++)
                {
                    double t0 = theta1 + s * step;
                    double t1 = theta1 + (s + 1) * step;

                    double cos0 = Math.Cos(t0), sin0 = Math.Sin(t0);
                    double cos1 = Math.Cos(t1), sin1 = Math.Sin(t1);

                    double ep0x = rx * cos0, ep0y = ry * sin0;
                    double ep3x = rx * cos1, ep3y = ry * sin1;
                    double ep1x = ep0x - alpha * rx * sin0;
                    double ep1y = ep0y + alpha * ry * cos0;
                    double ep2x = ep3x + alpha * rx * sin1;
                    double ep2y = ep3y - alpha * ry * cos1;

                    Vector2 bp0 = s == 0 ? p0 : new Vector2((float)(cosPhi * ep0x - sinPhi * ep0y + cx), (float)(sinPhi * ep0x + cosPhi * ep0y + cy));
                    Vector2 bp1 = new Vector2((float)(cosPhi * ep1x - sinPhi * ep1y + cx), (float)(sinPhi * ep1x + cosPhi * ep1y + cy));
                    Vector2 bp2 = new Vector2((float)(cosPhi * ep2x - sinPhi * ep2y + cx), (float)(sinPhi * ep2x + cosPhi * ep2y + cy));

                    segs.Add(new BezierPathSegment { P0 = bp0, P1 = bp1, P2 = bp2 });
                }
            }

            private static double VectorAngle(double ux, double uy, double vx, double vy)
            {
                double dot = ux * vx + uy * vy;
                double len = Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy));
                if (len <= 1e-12)
                    return 0.0;
                double ang = Math.Acos(Math.Clamp(dot / len, -1.0, 1.0));
                if (ux * vy - uy * vx < 0.0)
                    ang = -ang;
                return ang;
            }

            private static void SkipPathSeparators(string s, ref int i)
            {
                while (i < s.Length)
                {
                    char c = s[i];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == ',')
                        i++;
                    else
                        break;
                }
            }

            private static bool ReadPathFlag(string s, ref int i)
            {
                SkipPathSeparators(s, ref i);
                if (i >= s.Length)
                    throw new FormatException("Unexpected end of SVG path arc flag.");
                char c = s[i++];
                if (c == '0') return false;
                if (c == '1') return true;
                throw new FormatException($"Invalid SVG path arc flag '{c}'.");
            }

            private static float ReadPathFloat(string s, ref int i)
            {
                SkipPathSeparators(s, ref i);
                int start = i;
                int len = s.Length;
                if (i < len && (s[i] == '+' || s[i] == '-'))
                    i++;

                bool hasDigit = false;
                while (i < len && char.IsDigit(s[i]))
                {
                    hasDigit = true;
                    i++;
                }

                if (i < len && s[i] == '.')
                {
                    i++;
                    while (i < len && char.IsDigit(s[i]))
                    {
                        hasDigit = true;
                        i++;
                    }
                }

                if (!hasDigit)
                    throw new FormatException($"Expected numeric token in SVG path at index {start}.");

                if (i < len && (s[i] == 'e' || s[i] == 'E'))
                {
                    int expStart = i;
                    i++;
                    if (i < len && (s[i] == '+' || s[i] == '-'))
                        i++;
                    bool hasExpDigit = false;
                    while (i < len && char.IsDigit(s[i]))
                    {
                        hasExpDigit = true;
                        i++;
                    }
                    if (!hasExpDigit)
                        i = expStart;
                }

                return float.Parse(s.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            private float[] ParseDashArray(string text, float percentReference)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                string[] tokens = text.Split(new[] { ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length == 0)
                    return null;

                var list = new List<float>(tokens.Length);
                for (int i = 0; i < tokens.Length; i++)
                {
                    float val = ParseLength(tokens[i], percentReference, 0f);
                    // Per W3C SVG 1.1 Section 11.4, any negative dash value invalidates the dasharray
                    if (val < 0f)
                        return null;
                    list.Add(val);
                }
                return list.Count > 0 ? list.ToArray() : null;
            }

            private static List<float> ParseFloatList(string text)
            {
                var list = new List<float>(8);
                if (string.IsNullOrWhiteSpace(text))
                    return list;

                int i = 0;
                int len = text.Length;
                while (i < len)
                {
                    SkipPathSeparators(text, ref i);
                    if (i >= len)
                        break;
                    list.Add(ReadPathFloat(text, ref i));
                }
                return list;
            }

            private float ParseLength(string raw, float percentReference, float defaultVal)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    return defaultVal;

                string s = raw.Trim();
                int numEnd = 0;
                int len = s.Length;
                if (numEnd < len && (s[numEnd] == '+' || s[numEnd] == '-'))
                    numEnd++;
                while (numEnd < len && char.IsDigit(s[numEnd]))
                    numEnd++;
                if (numEnd < len && s[numEnd] == '.')
                {
                    numEnd++;
                    while (numEnd < len && char.IsDigit(s[numEnd]))
                        numEnd++;
                }
                if (numEnd < len && (s[numEnd] == 'e' || s[numEnd] == 'E'))
                {
                    int save = numEnd;
                    numEnd++;
                    if (numEnd < len && (s[numEnd] == '+' || s[numEnd] == '-'))
                        numEnd++;
                    int dStart = numEnd;
                    while (numEnd < len && char.IsDigit(s[numEnd]))
                        numEnd++;
                    if (numEnd == dStart)
                        numEnd = save;
                }

                if (numEnd == 0)
                    throw new FormatException($"Invalid SVG length '{raw}'.");

                float value = float.Parse(s.AsSpan(0, numEnd), NumberStyles.Float, CultureInfo.InvariantCulture);
                if (numEnd >= len)
                    return value;

                string unit = s.Substring(numEnd).Trim().ToLowerInvariant();
                switch (unit)
                {
                    case "":
                    case "px":
                        return value;
                    case "in":
                        return value * m_Dpi;
                    case "cm":
                        return value * (m_Dpi / 2.54f);
                    case "mm":
                        return value * (m_Dpi / 25.4f);
                    case "pt":
                        return value * (m_Dpi / 72f);
                    case "pc":
                        return value * (m_Dpi / 6f);
                    case "%":
                        return value * 0.01f * percentReference;
                    case "em":
                    case "ex":
                        throw new NotImplementedException($"SVG relative length unit '{unit}' is not supported.");
                    default:
                        throw new FormatException($"Unknown SVG length unit '{unit}'.");
                }
            }

            private static float ParsePercentageOrFloat(string raw, float defaultVal)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    return defaultVal;
                string s = raw.Trim();
                if (s.EndsWith("%", StringComparison.Ordinal))
                    return ParseFloat(s.Substring(0, s.Length - 1), defaultVal * 100f) * 0.01f;
                return ParseFloat(s, defaultVal);
            }

            private static float ParseFloat(string s, float defaultVal)
            {
                if (string.IsNullOrWhiteSpace(s))
                    return defaultVal;
                return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : defaultVal;
            }

            private static Matrix2D ParseTransform(string transformStr)
            {
                Matrix2D result = Matrix2D.identity;
                if (string.IsNullOrWhiteSpace(transformStr))
                    return result;

                int pos = 0;
                int len = transformStr.Length;
                while (pos < len)
                {
                    while (pos < len && !char.IsLetter(transformStr[pos]))
                        pos++;
                    if (pos >= len)
                        break;

                    int nameStart = pos;
                    while (pos < len && char.IsLetter(transformStr[pos]))
                        pos++;
                    string fn = transformStr.Substring(nameStart, pos - nameStart);

                    int openParen = transformStr.IndexOf('(', pos);
                    if (openParen < 0)
                        break;
                    int closeParen = transformStr.IndexOf(')', openParen + 1);
                    if (closeParen < 0)
                        break;

                    var args = ParseFloatList(transformStr.Substring(openParen + 1, closeParen - openParen - 1));
                    pos = closeParen + 1;

                    Matrix2D m = Matrix2D.identity;
                    switch (fn.ToLowerInvariant())
                    {
                        case "matrix":
                            if (args.Count >= 6)
                            {
                                m = new Matrix2D
                                {
                                    m00 = args[0], m10 = args[1],
                                    m01 = args[2], m11 = args[3],
                                    m02 = args[4], m12 = args[5]
                                };
                            }
                            break;
                        case "translate":
                            if (args.Count >= 1)
                            {
                                float tx = args[0];
                                float ty = args.Count >= 2 ? args[1] : 0f;
                                m = Matrix2D.Translate(new Vector2(tx, ty));
                            }
                            break;
                        case "scale":
                            if (args.Count >= 1)
                            {
                                float sx = args[0];
                                float sy = args.Count >= 2 ? args[1] : sx;
                                m = Matrix2D.Scale(new Vector2(sx, sy));
                            }
                            break;
                        case "rotate":
                            if (args.Count >= 1)
                            {
                                float rad = args[0] * Mathf.Deg2Rad;
                                if (args.Count >= 3)
                                {
                                    var c = new Vector2(args[1], args[2]);
                                    m = Matrix2D.Translate(c) * Matrix2D.RotateRH(rad) * Matrix2D.Translate(-c);
                                }
                                else
                                {
                                    m = Matrix2D.RotateRH(rad);
                                }
                            }
                            break;
                        case "skewx":
                            if (args.Count >= 1)
                                m = Matrix2D.SkewX(args[0] * Mathf.Deg2Rad);
                            break;
                        case "skewy":
                            if (args.Count >= 1)
                                m = Matrix2D.SkewY(args[0] * Mathf.Deg2Rad);
                            break;
                    }

                    result = result * m;
                }

                return result;
            }

            private static AddressMode ParseSpreadMethod(string s)
            {
                if (string.Equals(s.Trim(), "repeat", StringComparison.OrdinalIgnoreCase))
                    return AddressMode.Wrap;
                if (string.Equals(s.Trim(), "reflect", StringComparison.OrdinalIgnoreCase))
                    return AddressMode.Mirror;
                return AddressMode.Clamp;
            }

            private static string ExtractUrlId(string s)
            {
                if (string.IsNullOrEmpty(s))
                    return null;
                int urlIdx = s.IndexOf("url(", StringComparison.OrdinalIgnoreCase);
                if (urlIdx < 0)
                    return null;
                int closeIdx = s.IndexOf(')', urlIdx + 4);
                if (closeIdx < 0)
                    return null;
                string inner = s.Substring(urlIdx + 4, closeIdx - urlIdx - 4).Trim().Trim('"', '\'');
                if (inner.StartsWith("#", StringComparison.Ordinal))
                    return inner.Substring(1);
                return inner;
            }

            private static string GetAttr(XmlElement el, string name)
            {
                string val = el.GetAttribute(name);
                return string.IsNullOrEmpty(val) ? null : val;
            }

            private static string GetHref(XmlElement el)
            {
                string h = el.GetAttribute("href");
                if (!string.IsNullOrEmpty(h))
                    return h;
                h = el.GetAttribute("href", "http://www.w3.org/1999/xlink");
                if (!string.IsNullOrEmpty(h))
                    return h;
                h = el.GetAttribute("xlink:href");
                return string.IsNullOrEmpty(h) ? null : h;
            }

            private static Color ParseColor(string raw, Color currentColor)
            {
                if (string.IsNullOrWhiteSpace(raw))
                    return Color.black;

                string s = raw.Trim();
                if (string.Equals(s, "currentColor", StringComparison.OrdinalIgnoreCase))
                    return currentColor;
                if (string.Equals(s, "transparent", StringComparison.OrdinalIgnoreCase))
                    return new Color(0f, 0f, 0f, 0f);

                if (s[0] == '#')
                {
                    return ParseHexColor(s);
                }

                if (s.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase) && s.EndsWith(")", StringComparison.Ordinal))
                {
                    return ParseRgbColor(s.Substring(5, s.Length - 6), hasAlpha: true);
                }
                if (s.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) && s.EndsWith(")", StringComparison.Ordinal))
                {
                    return ParseRgbColor(s.Substring(4, s.Length - 5), hasAlpha: false);
                }
                if (s.StartsWith("hsla(", StringComparison.OrdinalIgnoreCase) && s.EndsWith(")", StringComparison.Ordinal))
                {
                    return ParseHslColor(s.Substring(5, s.Length - 6), hasAlpha: true);
                }
                if (s.StartsWith("hsl(", StringComparison.OrdinalIgnoreCase) && s.EndsWith(")", StringComparison.Ordinal))
                {
                    return ParseHslColor(s.Substring(4, s.Length - 5), hasAlpha: false);
                }

                if (s_NamedColors.TryGetValue(s, out uint rgb))
                {
                    return new Color(
                        ((rgb >> 16) & 0xFF) / 255f,
                        ((rgb >> 8) & 0xFF) / 255f,
                        (rgb & 0xFF) / 255f,
                        1f);
                }

                return Color.black;
            }

            private static Color ParseHexColor(string hex)
            {
                string h = hex.Substring(1);
                if (h.Length == 3)
                {
                    int r = HexVal(h[0]);
                    int g = HexVal(h[1]);
                    int b = HexVal(h[2]);
                    return new Color((r * 17) / 255f, (g * 17) / 255f, (b * 17) / 255f, 1f);
                }
                if (h.Length == 4)
                {
                    int r = HexVal(h[0]);
                    int g = HexVal(h[1]);
                    int b = HexVal(h[2]);
                    int a = HexVal(h[3]);
                    return new Color((r * 17) / 255f, (g * 17) / 255f, (b * 17) / 255f, (a * 17) / 255f);
                }
                if (h.Length == 6)
                {
                    int r = (HexVal(h[0]) << 4) | HexVal(h[1]);
                    int g = (HexVal(h[2]) << 4) | HexVal(h[3]);
                    int b = (HexVal(h[4]) << 4) | HexVal(h[5]);
                    return new Color(r / 255f, g / 255f, b / 255f, 1f);
                }
                if (h.Length == 8)
                {
                    int r = (HexVal(h[0]) << 4) | HexVal(h[1]);
                    int g = (HexVal(h[2]) << 4) | HexVal(h[3]);
                    int b = (HexVal(h[4]) << 4) | HexVal(h[5]);
                    int a = (HexVal(h[6]) << 4) | HexVal(h[7]);
                    return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
                }
                return Color.black;
            }

            private static int HexVal(char c)
            {
                if (c >= '0' && c <= '9') return c - '0';
                if (c >= 'a' && c <= 'f') return c - 'a' + 10;
                if (c >= 'A' && c <= 'F') return c - 'A' + 10;
                return 0;
            }

            private static Color ParseRgbColor(string inner, bool hasAlpha)
            {
                string[] parts = inner.Split(new[] { ',', ' ', '\t', '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3)
                    return Color.black;

                float r = ParseRgbChannel(parts[0]);
                float g = ParseRgbChannel(parts[1]);
                float b = ParseRgbChannel(parts[2]);
                float a = (hasAlpha && parts.Length >= 4) ? Mathf.Clamp01(ParsePercentageOrFloat(parts[3], 1f)) : 1f;
                return new Color(r, g, b, a);
            }

            private static float ParseRgbChannel(string part)
            {
                string s = part.Trim();
                if (s.EndsWith("%", StringComparison.Ordinal))
                    return Mathf.Clamp01(ParseFloat(s.Substring(0, s.Length - 1), 0f) * 0.01f);
                return Mathf.Clamp01(ParseFloat(s, 0f) / 255f);
            }

            private static Color ParseHslColor(string inner, bool hasAlpha)
            {
                string[] parts = inner.Split(new[] { ',', ' ', '\t', '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3)
                    return Color.black;

                float h = ((ParseFloat(parts[0], 0f) % 360f) + 360f) % 360f / 360f;
                float s = Mathf.Clamp01(ParsePercentageOrFloat(parts[1], 0f));
                float l = Mathf.Clamp01(ParsePercentageOrFloat(parts[2], 0f));
                float a = (hasAlpha && parts.Length >= 4) ? Mathf.Clamp01(ParsePercentageOrFloat(parts[3], 1f)) : 1f;

                if (s <= 0f)
                    return new Color(l, l, l, a);

                float q = l < 0.5f ? l * (1f + s) : (l + s - l * s);
                float p = 2f * l - q;
                return new Color(
                    HueToRgb(p, q, h + 1f / 3f),
                    HueToRgb(p, q, h),
                    HueToRgb(p, q, h - 1f / 3f),
                    a);
            }

            private static float HueToRgb(float p, float q, float t)
            {
                if (t < 0f) t += 1f;
                if (t > 1f) t -= 1f;
                if (t < 1f / 6f) return p + (q - p) * 6f * t;
                if (t < 0.5f) return q;
                if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
                return p;
            }

            // Standard W3C SVG 1.1 named colors
            private static readonly Dictionary<string, uint> s_NamedColors = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
            {
                { "aliceblue", 0xF0F8FF }, { "antiquewhite", 0xFAEBD7 }, { "aqua", 0x00FFFF },
                { "aquamarine", 0x7FFFD4 }, { "azure", 0xF0FFFF }, { "beige", 0xF5F5DC },
                { "bisque", 0xFFE4C4 }, { "black", 0x000000 }, { "blanchedalmond", 0xFFEBCD },
                { "blue", 0x0000FF }, { "blueviolet", 0x8A2BE2 }, { "brown", 0xA52A2A },
                { "burlywood", 0xDEB887 }, { "cadetblue", 0x5F9EA0 }, { "chartreuse", 0x7FFF00 },
                { "chocolate", 0xD2691E }, { "coral", 0xFF7F50 }, { "cornflowerblue", 0x6495ED },
                { "cornsilk", 0xFFF8DC }, { "crimson", 0xDC143C }, { "cyan", 0x00FFFF },
                { "darkblue", 0x00008B }, { "darkcyan", 0x008B8B }, { "darkgoldenrod", 0xB8860B },
                { "darkgray", 0xA9A9A9 }, { "darkgreen", 0x006400 }, { "darkgrey", 0xA9A9A9 },
                { "darkkhaki", 0xBDB76B }, { "darkmagenta", 0x8B008B }, { "darkolivegreen", 0x556B2F },
                { "darkorange", 0xFF8C00 }, { "darkorchid", 0x9932CC }, { "darkred", 0x8B0000 },
                { "darksalmon", 0xE9967A }, { "darkseagreen", 0x8FBC8F }, { "darkslateblue", 0x483D8B },
                { "darkslategray", 0x2F4F4F }, { "darkslategrey", 0x2F4F4F }, { "darkturquoise", 0x00CED1 },
                { "darkviolet", 0x9400D3 }, { "deeppink", 0xFF1493 }, { "deepskyblue", 0x00BFFF },
                { "dimgray", 0x696969 }, { "dimgrey", 0x696969 }, { "dodgerblue", 0x1E90FF },
                { "firebrick", 0xB22222 }, { "floralwhite", 0xFFFAF0 }, { "forestgreen", 0x228B22 },
                { "fuchsia", 0xFF00FF }, { "gainsboro", 0xDCDCDC }, { "ghostwhite", 0xF8F8FF },
                { "gold", 0xFFD700 }, { "goldenrod", 0xDAA520 }, { "gray", 0x808080 },
                { "green", 0x008000 }, { "greenyellow", 0xADFF2F }, { "grey", 0x808080 },
                { "honeydew", 0xF0FFF0 }, { "hotpink", 0xFF69B4 }, { "indianred", 0xCD5C5C },
                { "indigo", 0x4B0082 }, { "ivory", 0xFFFFF0 }, { "khaki", 0xF0E68C },
                { "lavender", 0xE6E6FA }, { "lavenderblush", 0xFFF0F5 }, { "lawngreen", 0x7CFC00 },
                { "lemonchiffon", 0xFFFACD }, { "lightblue", 0xADD8E6 }, { "lightcoral", 0xF08080 },
                { "lightcyan", 0xE0FFFF }, { "lightgoldenrodyellow", 0xFAFAD2 }, { "lightgray", 0xD3D3D3 },
                { "lightgreen", 0x90EE90 }, { "lightgrey", 0xD3D3D3 }, { "lightpink", 0xFFB6C1 },
                { "lightsalmon", 0xFFA07A }, { "lightseagreen", 0x20B2AA }, { "lightskyblue", 0x87CEFA },
                { "lightslategray", 0x778899 }, { "lightslategrey", 0x778899 }, { "lightsteelblue", 0xB0C4DE },
                { "lightyellow", 0xFFFFE0 }, { "lime", 0x00FF00 }, { "limegreen", 0x32CD32 },
                { "linen", 0xFAF0E6 }, { "magenta", 0xFF00FF }, { "maroon", 0x800000 },
                { "mediumaquamarine", 0x66CDAA }, { "mediumblue", 0x0000CD }, { "mediumorchid", 0xBA55D3 },
                { "mediumpurple", 0x9370DB }, { "mediumseagreen", 0x3CB371 }, { "mediumslateblue", 0x7B68EE },
                { "mediumspringgreen", 0x00FA9A }, { "mediumturquoise", 0x48D1CC }, { "mediumvioletred", 0xC71585 },
                { "midnightblue", 0x191970 }, { "mintcream", 0xF5FFFA }, { "mistyrose", 0xFFE4E1 },
                { "moccasin", 0xFFE4B5 }, { "navajowhite", 0xFFDEAD }, { "navy", 0x000080 },
                { "oldlace", 0xFDF5E6 }, { "olive", 0x808000 }, { "olivedrab", 0x6B8E23 },
                { "orange", 0xFFA500 }, { "orangered", 0xFF4500 }, { "orchid", 0xDA70D6 },
                { "palegoldenrod", 0xEEE8AA }, { "palegreen", 0x98FB98 }, { "paleturquoise", 0xAFEEEE },
                { "palevioletred", 0xDB7093 }, { "papayawhip", 0xFFEFD5 }, { "peachpuff", 0xFFDAB9 },
                { "peru", 0xCD853F }, { "pink", 0xFFC0CB }, { "plum", 0xDDA0DD },
                { "powderblue", 0xB0E0E6 }, { "purple", 0x800080 }, { "rebeccapurple", 0x663399 },
                { "red", 0xFF0000 }, { "rosybrown", 0xBC8F8F }, { "royalblue", 0x4169E1 },
                { "saddlebrown", 0x8B4513 }, { "salmon", 0xFA8072 }, { "sandybrown", 0xF4A460 },
                { "seagreen", 0x2E8B57 }, { "seashell", 0xFFF5EE }, { "sienna", 0xA0522D },
                { "silver", 0xC0C0C0 }, { "skyblue", 0x87CEEB }, { "slateblue", 0x6A5ACD },
                { "slategray", 0x708090 }, { "slategrey", 0x708090 }, { "snow", 0xFFFAFA },
                { "springgreen", 0x00FF7F }, { "steelblue", 0x4682B4 }, { "tan", 0xD2B48C },
                { "teal", 0x008080 }, { "thistle", 0xD8BFD8 }, { "tomato", 0xFF6347 },
                { "turquoise", 0x40E0D0 }, { "violet", 0xEE82EE }, { "wheat", 0xF5DEB3 },
                { "white", 0xFFFFFF }, { "whitesmoke", 0xF5F5F5 }, { "yellow", 0xFFFF00 },
                { "yellowgreen", 0x9ACD32 }
            };
        }
    }
}
