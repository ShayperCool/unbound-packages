// Clean-room Unbound TMP Rich-Text, Layout, Auto-Size & SDF Mesh Engine (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace TMPro
{
    internal sealed class TMP_TextEngine
    {
        internal struct ParsedGlyph
        {
            public char Character;
            public int SourceIndex;
            public FontStyles Style;
            public FontWeight Weight;
            public Color32 Color;
            public float SizeScale;
            public float ExtraCharSpace;
            public float MonoSpace;
            public float VOffset;
            public int LinkIndex;
            public int MaterialIndex;
            public bool IsWhitespace;
            public bool IsLineBreak;
            public bool IsPageBreak;
            public bool NoBreak;
            public bool IsAlternativeTypeface;
            public bool IsSprite;
            public bool SpriteTint;
            public int SpriteIndex;
            public TMP_Character FontChar;
            public TMP_SpriteAsset SpriteAsset;
            public TMP_SpriteCharacter SpriteChar;
        }

        internal struct MeasuredLine
        {
            public int StartIndex;
            public int EndIndex; // inclusive
            public int VisibleEndIndex; // inclusive (excluding trailing spaces)
            public float Width;
            public float Ascender;
            public float Descender;
            public float CapHeight;
            public float BaselineY;
            public int PageIndex;
        }

        private ParsedGlyph[] m_Parsed = new ParsedGlyph[64];
        private int m_ParsedCount;
        internal int ParsedCount => m_ParsedCount;

        // Unity 6000.0.71f1 TMP applies a 0.0001f horizontal width epsilon on wrap, truncate,
        // and ellipsis checks (measured via Editor probe: marginWidth + 0.0001f) so float32
        // advance accumulation and rect-minus-margin subtraction drift cannot falsely clip glyphs.
        private const float k_HorizontalFitEpsilon = 0.0001f;

        private MeasuredLine[] m_Lines = new MeasuredLine[16];
        private int m_LineCount;

        private readonly Color32[] m_ColorStack = new Color32[16];
        private readonly float[] m_SizeStack = new float[16];
        private readonly float[] m_CSpaceStack = new float[16];
        private readonly float[] m_MSpaceStack = new float[16];
        private readonly float[] m_VOffsetStack = new float[16];

        private struct LinkSpan
        {
            public int IdStart;
            public int IdLen;
            public int FirstChar;
            public int CharLen;
        }

        private LinkSpan[] m_Links = new LinkSpan[8];
        private int m_LinkCount;

        private readonly TMP_Style[] m_StyleStack = new TMP_Style[8];
        private readonly char[] m_StyleScratch = new char[256];

        // Reusable char buffer for zero-alloc SetCharArray / SetText
        internal char[] CharBuffer = new char[64];
        internal int CharBufferLength;
        internal bool HasBoldGlyphs;
        internal Bounds ComputedTextBounds;
        internal bool HasComputedBounds;

        // Reusable multi-material slot scratch buffers (0 B steady-state GC)
        private TMP_FontAsset[] m_MatFonts = new TMP_FontAsset[8];
        private TMP_SpriteAsset[] m_MatSpriteAssets = new TMP_SpriteAsset[8];
        private Material[] m_MatMaterials = new Material[8];
        private int[] m_MatAtlasIndices = new int[8];
        private int[] m_MatQuadCounts = new int[8];
        private float[] m_MatAtlasW = new float[8];
        private float[] m_MatAtlasH = new float[8];
        private float[] m_MatMaxAtlasPad = new float[8];
        private float[] m_MatQuadPad = new float[8];
        private float[] m_MatNormalPad = new float[8];
        private float[] m_MatBoldPad = new float[8];
        private Material[] m_MatRatiosCacheMat = new Material[8];
        private bool[] m_MatRatiosCacheOff = new bool[8];
        private int m_MatCount;

        // Cached fallback sprite shader/materials and negative named-asset lookup misses (0 B steady-state GC).
        private static readonly Dictionary<int, Material> s_FallbackSpriteMaterials = new Dictionary<int, Material>();
        private static readonly HashSet<int> s_MissingNamedSpriteAssets = new HashSet<int>();
        private static Material s_UntexturedSpriteMaterial;
        private static Shader s_FallbackSpriteShader;
        private static bool s_FallbackSpriteShaderSearched;

        internal static void ResetStaticsForDomainReload()
        {
            foreach (var kvp in s_FallbackSpriteMaterials)
            {
                if (kvp.Value != null)
                    UnityEngine.Object.DestroyImmediate(kvp.Value);
            }
            s_FallbackSpriteMaterials.Clear();
            s_MissingNamedSpriteAssets.Clear();
            if (s_UntexturedSpriteMaterial != null)
            {
                UnityEngine.Object.DestroyImmediate(s_UntexturedSpriteMaterial);
                s_UntexturedSpriteMaterial = null;
            }
            s_FallbackSpriteShader = null;
            s_FallbackSpriteShaderSearched = false;
        }

        private static Shader GetFallbackSpriteShader()
        {
            if (s_FallbackSpriteShader == null && !s_FallbackSpriteShaderSearched)
            {
                s_FallbackSpriteShaderSearched = true;
                s_FallbackSpriteShader = Shader.Find("TextMeshPro/Sprite")
                    ?? Shader.Find("UI/Default")
                    ?? Shader.Find("Sprites/Default");
            }
            return s_FallbackSpriteShader;
        }

        private static Material GetOrCreateFallbackSpriteMaterial(Texture spriteSheet)
        {
            if (spriteSheet == null)
            {
                if (s_UntexturedSpriteMaterial != null)
                    return s_UntexturedSpriteMaterial;
                Shader untexShader = GetFallbackSpriteShader();
                if (untexShader == null)
                    return null;
                s_UntexturedSpriteMaterial = new Material(untexShader) { name = "TMP_Sprite_Fallback" };
                s_UntexturedSpriteMaterial.hideFlags = HideFlags.HideAndDontSave;
                return s_UntexturedSpriteMaterial;
            }

            int key = spriteSheet.GetInstanceID();
            if (s_FallbackSpriteMaterials.TryGetValue(key, out Material cached) && cached != null)
            {
                if (cached.HasProperty(ShaderUtilities.ID_MainTex) && !ReferenceEquals(cached.GetTexture(ShaderUtilities.ID_MainTex), spriteSheet))
                    cached.SetTexture(ShaderUtilities.ID_MainTex, spriteSheet);
                return cached;
            }

            Shader shader = GetFallbackSpriteShader();
            if (shader == null)
                return null;

            var mat = new Material(shader) { name = "TMP_Sprite_Fallback_" + spriteSheet.name };
            mat.hideFlags = HideFlags.HideAndDontSave;
            ShaderUtilities.GetShaderPropertyIDs();
            if (mat.HasProperty(ShaderUtilities.ID_MainTex))
                mat.SetTexture(ShaderUtilities.ID_MainTex, spriteSheet);
            s_FallbackSpriteMaterials[key] = mat;
            return mat;
        }

        internal void InvalidateRatiosOffCache()
        {
            Array.Clear(m_MatRatiosCacheMat, 0, m_MatRatiosCacheMat.Length);
        }

        private void EnsureMaterialSlotCapacity(int required)
        {
            if (m_MatFonts.Length >= required) return;
            int next = Mathf.NextPowerOfTwo(Mathf.Max(8, required));
            Array.Resize(ref m_MatFonts, next);
            Array.Resize(ref m_MatSpriteAssets, next);
            Array.Resize(ref m_MatMaterials, next);
            Array.Resize(ref m_MatAtlasIndices, next);
            Array.Resize(ref m_MatQuadCounts, next);
            Array.Resize(ref m_MatAtlasW, next);
            Array.Resize(ref m_MatAtlasH, next);
            Array.Resize(ref m_MatMaxAtlasPad, next);
            Array.Resize(ref m_MatQuadPad, next);
            Array.Resize(ref m_MatNormalPad, next);
            Array.Resize(ref m_MatBoldPad, next);
            Array.Resize(ref m_MatRatiosCacheMat, next);
            Array.Resize(ref m_MatRatiosCacheOff, next);
        }

        private int FindOrAddSpriteMaterialSlot(TMP_SpriteAsset spriteAsset)
        {
            if (spriteAsset == null)
                return 0;
            for (int m = 1; m < m_MatCount; m++)
            {
                if (ReferenceEquals(m_MatSpriteAssets[m], spriteAsset))
                    return m;
            }
            Material slotMat = spriteAsset.material ?? GetOrCreateFallbackSpriteMaterial(spriteAsset.spriteSheet);
            int idx = m_MatCount++;
            EnsureMaterialSlotCapacity(m_MatCount);
            m_MatFonts[idx] = null;
            m_MatSpriteAssets[idx] = spriteAsset;
            m_MatMaterials[idx] = slotMat;
            m_MatAtlasIndices[idx] = 0;
            m_MatQuadCounts[idx] = 0;
            return idx;
        }

        private static int GetGlyphAtlasIndex(in ParsedGlyph pg, TMP_FontAsset resolvedFont)
        {
            int atlasIdx = (pg.FontChar != null && pg.FontChar.glyph != null) ? pg.FontChar.glyph.atlasIndex : 0;
            if (atlasIdx <= 0)
                return 0;
            if (resolvedFont == null || resolvedFont.atlasTextures == null ||
                (uint)atlasIdx >= (uint)resolvedFont.atlasTextures.Length ||
                resolvedFont.atlasTextures[atlasIdx] == null)
                return 0;
            return atlasIdx;
        }

        private int FindOrAddMaterialSlot(TMP_FontAsset glyphFont, int atlasIndex, TMP_FontAsset primaryFont, Material primaryMat)
        {
            var resolvedFont = glyphFont ?? primaryFont;
            if (ReferenceEquals(resolvedFont, primaryFont) && atlasIndex == 0)
                return 0;
            for (int m = 1; m < m_MatCount; m++)
            {
                if (m_MatSpriteAssets[m] == null && ReferenceEquals(m_MatFonts[m], resolvedFont) && m_MatAtlasIndices[m] == atlasIndex)
                    return m;
            }
            Material baseMat = ReferenceEquals(resolvedFont, primaryFont)
                ? (primaryMat ?? (resolvedFont != null ? resolvedFont.material : null))
                : (resolvedFont != null ? (resolvedFont.material ?? primaryMat) : primaryMat);
            Material slotMat = resolvedFont != null
                ? TMP_MaterialManager.GetFallbackMaterial(resolvedFont, baseMat, atlasIndex)
                : baseMat;

            int idx = m_MatCount++;
            EnsureMaterialSlotCapacity(m_MatCount);
            m_MatFonts[idx] = resolvedFont;
            m_MatSpriteAssets[idx] = null;
            m_MatMaterials[idx] = slotMat;
            m_MatAtlasIndices[idx] = atlasIndex;
            m_MatQuadCounts[idx] = 0;
            return idx;
        }

        public void EnsureCharCapacity(int required)
        {
            if (CharBuffer.Length < required)
            {
                int next = Mathf.NextPowerOfTwo(Mathf.Max(64, required));
                Array.Resize(ref CharBuffer, next);
            }
        }

        public void SetFromString(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                CharBufferLength = 0;
                return;
            }
            EnsureCharCapacity(s.Length);
            s.CopyTo(0, CharBuffer, 0, s.Length);
            CharBufferLength = s.Length;
        }

        public void SetFromCharArray(char[] source, int start, int length)
        {
            if (source == null || length <= 0 || start < 0 || start >= source.Length)
            {
                CharBufferLength = 0;
                return;
            }
            int clamped = Math.Min(length, source.Length - start);
            EnsureCharCapacity(clamped);
            Array.Copy(source, start, CharBuffer, 0, clamped);
            CharBufferLength = clamped;
        }

        public void SetFormatted(string fmt, int argCount,
            float a0 = 0f, float a1 = 0f, float a2 = 0f, float a3 = 0f,
            float a4 = 0f, float a5 = 0f, float a6 = 0f, float a7 = 0f)
        {
            CharBufferLength = 0;
            if (string.IsNullOrEmpty(fmt)) return;

            for (int i = 0; i < fmt.Length; i++)
            {
                char c = fmt[i];
                if (c == '{' && i + 2 < fmt.Length)
                {
                    if (fmt[i + 1] == '{')
                    {
                        AppendChar('{');
                        i++;
                        continue;
                    }
                    int close = fmt.IndexOf('}', i + 1);
                    if (close > i + 1)
                    {
                        int idx = fmt[i + 1] - '0';
                        if (idx >= 0 && idx < argCount)
                        {
                            int precision = -1;
                            if (i + 2 < close && fmt[i + 2] == ':')
                            {
                                int pVal = 0;
                                for (int k = i + 3; k < close; k++)
                                {
                                    if (fmt[k] >= '0' && fmt[k] <= '9')
                                        pVal = pVal * 10 + (fmt[k] - '0');
                                }
                                precision = pVal;
                            }
                            float val = idx switch
                            {
                                0 => a0, 1 => a1, 2 => a2, 3 => a3,
                                4 => a4, 5 => a5, 6 => a6, _ => a7
                            };
                            AppendNumber(val, precision);
                            i = close;
                            continue;
                        }
                    }
                }
                else if (c == '}' && i + 1 < fmt.Length && fmt[i + 1] == '}')
                {
                    AppendChar('}');
                    i++;
                    continue;
                }
                AppendChar(c);
            }
        }

        internal void AppendChar(char c)
        {
            EnsureCharCapacity(CharBufferLength + 1);
            CharBuffer[CharBufferLength++] = c;
        }

        private void AppendNumber(float value, int precision)
        {
            if (float.IsNaN(value)) { AppendChar('N'); AppendChar('a'); AppendChar('N'); return; }
            if (float.IsInfinity(value))
            {
                if (value < 0f) AppendChar('-');
                AppendChar('I'); AppendChar('n'); AppendChar('f');
                return;
            }
            if (value < 0f)
            {
                AppendChar('-');
                value = -value;
            }
            long intPart = (long)value;
            float frac = value - intPart;
            if (precision < 0)
            {
                // Auto precision: if exact integer, emit integer only (0 B GC)
                if (frac < 1e-5f) precision = 0;
                else precision = 2;
            }
            if (precision == 0)
            {
                intPart = (long)Math.Round(value);
                AppendInt64(intPart);
                return;
            }

            long pow10 = 1;
            for (int p = 0; p < precision && p < 6; p++) pow10 *= 10;
            long scaled = (long)Math.Round(value * pow10);
            AppendInt64(scaled / pow10);
            AppendChar('.');
            long fracDigits = scaled % pow10;
            long div = pow10 / 10;
            while (div > 0)
            {
                AppendChar((char)('0' + (fracDigits / div) % 10));
                div /= 10;
            }
        }

        private void AppendInt64(long value)
        {
            if (value == 0) { AppendChar('0'); return; }
            Span<char> digits = stackalloc char[24];
            int len = 0;
            while (value > 0)
            {
                digits[len++] = (char)('0' + (value % 10));
                value /= 10;
            }
            EnsureCharCapacity(CharBufferLength + len);
            for (int i = len - 1; i >= 0; i--)
                CharBuffer[CharBufferLength++] = digits[i];
        }

        private void AddParsed(in ParsedGlyph g)
        {
            if (m_ParsedCount >= m_Parsed.Length)
                Array.Resize(ref m_Parsed, m_Parsed.Length * 2);
            m_Parsed[m_ParsedCount++] = g;
        }

        private void AddLine(in MeasuredLine line)
        {
            if (m_LineCount >= m_Lines.Length)
                Array.Resize(ref m_Lines, m_Lines.Length * 2);
            m_Lines[m_LineCount++] = line;
        }

        private int AddLink(int idStart, int idLen, int firstChar)
        {
            if (m_LinkCount >= m_Links.Length)
                Array.Resize(ref m_Links, m_Links.Length * 2);
            int idx = m_LinkCount++;
            m_Links[idx] = new LinkSpan { IdStart = idStart, IdLen = idLen, FirstChar = firstChar, CharLen = 0 };
            return idx;
        }

        public void ParseBuffer(
            char[] buf, int bufLen,
            TMP_FontAsset font,
            Color32 baseColor,
            FontStyles baseStyle,
            float baseFontSize,
            bool richText,
            bool parseEscapeChars,
            bool overrideHtmlColors,
            TMP_StyleSheet styleSheet,
            FontWeight baseFontWeight = FontWeight.Regular,
            TMP_SpriteAsset defaultSpriteAsset = null,
            bool tintAllSprites = false)
        {
            m_ParsedCount = 0;
            m_LinkCount = 0;
            HasBoldGlyphs = (baseStyle & FontStyles.Bold) != 0 || baseFontWeight >= FontWeight.Bold;
            if (buf == null || bufLen <= 0)
                return;

            float safeBaseSize = baseFontSize > 0.01f ? baseFontSize : 36f;
            int colorTop = 0; m_ColorStack[0] = baseColor;
            int sizeTop = 0; m_SizeStack[0] = 1f;
            int cspaceTop = 0; m_CSpaceStack[0] = 0f;
            int mspaceTop = 0; m_MSpaceStack[0] = 0f;
            int voffTop = 0; m_VOffsetStack[0] = 0f;
            int styleTop = 0;

            int boldDepth = (baseStyle & FontStyles.Bold) != 0 ? 1 : 0;
            int italicDepth = (baseStyle & FontStyles.Italic) != 0 ? 1 : 0;
            int underlineDepth = (baseStyle & FontStyles.Underline) != 0 ? 1 : 0;
            int strikeDepth = (baseStyle & FontStyles.Strikethrough) != 0 ? 1 : 0;
            int upperDepth = (baseStyle & FontStyles.UpperCase) != 0 ? 1 : 0;
            int lowerDepth = (baseStyle & FontStyles.LowerCase) != 0 ? 1 : 0;
            int smallCapsDepth = (baseStyle & FontStyles.SmallCaps) != 0 ? 1 : 0;
            int supDepth = (baseStyle & FontStyles.Superscript) != 0 ? 1 : 0;
            int subDepth = (baseStyle & FontStyles.Subscript) != 0 ? 1 : 0;
            int nobrDepth = 0;
            bool inNoParse = false;
            int activeLink = -1;

            TMP_FontAsset.BeginAtlasUploadBatch();
            try
            {
                for (int i = 0; i < bufLen; i++)
                {
                char ch = buf[i];

                if (richText && ch == '<')
                {
                    int closeIdx = FindTagClose(buf, i + 1, bufLen);
                    if (closeIdx > i + 1)
                    {
                        int tagStart = i + 1;
                        int tagLen = closeIdx - tagStart;

                        if (inNoParse)
                        {
                            if (MatchTagCI(buf, tagStart, tagLen, "/noparse"))
                            {
                                inNoParse = false;
                                i = closeIdx;
                                continue;
                            }
                        }
                        else if (StartsWithCI(buf, tagStart, tagLen, "style="))
                        {
                            if (styleSheet != null)
                            {
                                int sStart = tagStart + 6;
                                int sLen = tagLen - 6;
                                if (sLen >= 2 && (buf[sStart] == '"' || buf[sStart] == '\'') && buf[sStart + sLen - 1] == buf[sStart])
                                { sStart++; sLen -= 2; }
                                int hash = ComputeUpperHash(buf, sStart, sLen);
                                var st = styleSheet.GetStyle(hash);
                                if (st != null && styleTop < m_StyleStack.Length)
                                {
                                    m_StyleStack[styleTop++] = st;
                                    ApplyInlineTagSequence(st.styleOpeningDefinition, baseColor, safeBaseSize,
                                        ref colorTop, ref sizeTop, ref cspaceTop, ref mspaceTop, ref voffTop,
                                        ref boldDepth, ref italicDepth, ref underlineDepth, ref strikeDepth,
                                        ref upperDepth, ref lowerDepth, ref smallCapsDepth, ref supDepth, ref subDepth,
                                        ref nobrDepth, ref inNoParse, ref activeLink);
                                }
                            }
                            i = closeIdx;
                            continue;
                        }
                        else if (MatchTagCI(buf, tagStart, tagLen, "/style"))
                        {
                            if (styleTop > 0)
                            {
                                var st = m_StyleStack[--styleTop];
                                ApplyInlineTagSequence(st.styleClosingDefinition, baseColor, safeBaseSize,
                                    ref colorTop, ref sizeTop, ref cspaceTop, ref mspaceTop, ref voffTop,
                                    ref boldDepth, ref italicDepth, ref underlineDepth, ref strikeDepth,
                                    ref upperDepth, ref lowerDepth, ref smallCapsDepth, ref supDepth, ref subDepth,
                                    ref nobrDepth, ref inNoParse, ref activeLink);
                            }
                            i = closeIdx;
                            continue;
                        }
                        else if (StartsWithCI(buf, tagStart, tagLen, "sprite") &&
                                 (tagLen == 6 || buf[tagStart + 6] == '=' || buf[tagStart + 6] == ' '))
                        {
                            Color32 curTextColor = overrideHtmlColors ? baseColor : m_ColorStack[colorTop];
                            float spSizeScale = m_SizeStack[sizeTop];
                            if (supDepth > 0 || subDepth > 0)
                                spSizeScale *= 0.5f;
                            if (TryParseSpriteTag(
                                buf, tagStart, tagLen, defaultSpriteAsset, curTextColor,
                                overrideHtmlColors, tintAllSprites,
                                out TMP_SpriteAsset resolvedSpriteAsset, out TMP_SpriteCharacter resolvedSpriteChar,
                                out int resolvedSpriteIndex, out Color32 resolvedSpriteColor,
                                out bool resolvedSpriteTint))
                            {
                                AddParsed(new ParsedGlyph
                                {
                                    Character = '\uE000',
                                    SourceIndex = i,
                                    Style = ComposeStyle(boldDepth, italicDepth, underlineDepth, strikeDepth, upperDepth, lowerDepth, smallCapsDepth, supDepth, subDepth),
                                    Weight = baseFontWeight,
                                    Color = resolvedSpriteColor,
                                    SizeScale = spSizeScale,
                                    ExtraCharSpace = m_CSpaceStack[cspaceTop],
                                    MonoSpace = m_MSpaceStack[mspaceTop],
                                    VOffset = m_VOffsetStack[voffTop] + (supDepth > 0 ? 0.35f : (subDepth > 0 ? -0.2f : 0f)),
                                    LinkIndex = activeLink,
                                    IsWhitespace = false,
                                    NoBreak = nobrDepth > 0,
                                    IsSprite = true,
                                    SpriteTint = resolvedSpriteTint,
                                    SpriteIndex = resolvedSpriteIndex,
                                    SpriteAsset = resolvedSpriteAsset,
                                    SpriteChar = resolvedSpriteChar
                                });
                                if (activeLink >= 0)
                                    m_Links[activeLink].CharLen++;
                            }
                            i = closeIdx;
                            continue;
                        }
                        else if (TryApplyTag(
                            buf, tagStart, tagLen, baseColor, safeBaseSize,
                            ref colorTop, ref sizeTop, ref cspaceTop, ref mspaceTop, ref voffTop,
                            ref boldDepth, ref italicDepth, ref underlineDepth, ref strikeDepth,
                            ref upperDepth, ref lowerDepth, ref smallCapsDepth, ref supDepth, ref subDepth,
                            ref nobrDepth, ref inNoParse, ref activeLink,
                            out bool emitLineBreak, out bool emitPageBreak))
                        {
                            if (emitLineBreak)
                            {
                                AddParsed(new ParsedGlyph
                                {
                                    Character = '\n',
                                    SourceIndex = i,
                                    Style = ComposeStyle(boldDepth, italicDepth, underlineDepth, strikeDepth, upperDepth, lowerDepth, smallCapsDepth, supDepth, subDepth),
                                    Color = overrideHtmlColors ? baseColor : m_ColorStack[colorTop],
                                    SizeScale = m_SizeStack[sizeTop],
                                    IsWhitespace = true,
                                    IsLineBreak = true,
                                    LinkIndex = activeLink
                                });
                            }
                            else if (emitPageBreak)
                            {
                                AddParsed(new ParsedGlyph
                                {
                                    Character = '\f',
                                    SourceIndex = i,
                                    Style = ComposeStyle(boldDepth, italicDepth, underlineDepth, strikeDepth, upperDepth, lowerDepth, smallCapsDepth, supDepth, subDepth),
                                    Color = overrideHtmlColors ? baseColor : m_ColorStack[colorTop],
                                    SizeScale = m_SizeStack[sizeTop],
                                    IsWhitespace = true,
                                    IsPageBreak = true,
                                    LinkIndex = activeLink
                                });
                            }
                            i = closeIdx;
                            continue;
                        }
                    }
                }

                if (parseEscapeChars && !inNoParse && ch == '\\' && i + 1 < bufLen)
                {
                    char next = buf[i + 1];
                    if (next == 'n') { ch = '\n'; i++; }
                    else if (next == 'r') { ch = '\r'; i++; }
                    else if (next == 't') { ch = '\t'; i++; }
                    else if (next == '\\') { ch = '\\'; i++; }
                }

                if (ch == '\r')
                    continue;

                FontStyles curStyle = ComposeStyle(boldDepth, italicDepth, underlineDepth, strikeDepth, upperDepth, lowerDepth, smallCapsDepth, supDepth, subDepth);
                FontWeight curWeight = (curStyle & FontStyles.Bold) != 0 ? FontWeight.Bold : baseFontWeight;
                if ((curStyle & FontStyles.Bold) != 0 || curWeight >= FontWeight.Bold)
                    HasBoldGlyphs = true;
                float curScale = m_SizeStack[sizeTop];
                char displayChar = ch;
                if (upperDepth > 0) displayChar = TMP_TextUtilities.ToUpperFast(displayChar);
                else if (lowerDepth > 0) displayChar = TMP_TextUtilities.ToLowerFast(displayChar);
                else if (smallCapsDepth > 0 && displayChar >= 'a' && displayChar <= 'z')
                {
                    displayChar = (char)(displayChar - 32);
                    curScale *= 0.8f;
                }
                if (supDepth > 0 || subDepth > 0)
                    curScale *= 0.5f;

                TMP_Character fontChar = null;
                bool isAltTypeface = false;
                if (font != null && displayChar != '\n' && displayChar != '\f')
                    fontChar = TMP_FontAssetUtilities.GetCharacterFromFontAsset(displayChar, font, true, curStyle, curWeight, out isAltTypeface);

                bool isWs = displayChar == ' ' || displayChar == '\t' || displayChar == '\n' || displayChar == '\f';
                AddParsed(new ParsedGlyph
                {
                    Character = displayChar,
                    SourceIndex = i,
                    Style = curStyle,
                    Weight = curWeight,
                    Color = overrideHtmlColors ? baseColor : m_ColorStack[colorTop],
                    SizeScale = curScale,
                    ExtraCharSpace = m_CSpaceStack[cspaceTop],
                    MonoSpace = m_MSpaceStack[mspaceTop],
                    VOffset = m_VOffsetStack[voffTop] + (supDepth > 0 ? 0.35f : (subDepth > 0 ? -0.2f : 0f)),
                    LinkIndex = activeLink,
                    IsWhitespace = isWs,
                    IsLineBreak = displayChar == '\n',
                    IsPageBreak = displayChar == '\f',
                    NoBreak = nobrDepth > 0,
                    IsAlternativeTypeface = isAltTypeface,
                    FontChar = fontChar
                });

                    if (activeLink >= 0)
                        m_Links[activeLink].CharLen++;
                }
            }
            finally
            {
                TMP_FontAsset.EndAtlasUploadBatch();
            }
        }

        private static int ComputeSimpleHash(char[] buf, int start, int len)
        {
            int h = 0;
            for (int i = 0; i < len; i++)
                h = ((h << 5) + h) ^ buf[start + i];
            return h;
        }

        private static bool TryParseInt(char[] buf, int start, int len, out int value)
        {
            value = 0;
            if (len <= 0) return false;
            int i = start;
            int end = start + len;
            bool neg = false;
            if (buf[i] == '-' || buf[i] == '+')
            {
                neg = buf[i] == '-';
                i++;
            }
            if (i >= end) return false;
            int accum = 0;
            for (; i < end; i++)
            {
                char c = buf[i];
                if (c < '0' || c > '9') return false;
                int digit = c - '0';
                if (accum > (int.MaxValue - digit) / 10) return false;
                accum = accum * 10 + digit;
            }
            value = neg ? -accum : accum;
            return true;
        }

        private static void ReadTagTokenValue(char[] buf, int start, int end, out int valStart, out int valLen, out int nextPos)
        {
            int p = start;
            if (p < end && (buf[p] == '"' || buf[p] == '\''))
            {
                char quote = buf[p++];
                valStart = p;
                while (p < end && buf[p] != quote) p++;
                valLen = p - valStart;
                nextPos = p < end ? p + 1 : p;
                return;
            }
            valStart = p;
            while (p < end && buf[p] != ' ' && buf[p] != '\t') p++;
            valLen = p - valStart;
            nextPos = p;
        }

        private static TMP_SpriteAsset ResolveNamedSpriteAsset(char[] buf, int nameStart, int nameLen)
        {
            if (nameLen <= 0) return null;
            int hash = ComputeSimpleHash(buf, nameStart, nameLen);
            if (MaterialReferenceManager.TryGetSpriteAsset(hash, out var cached) && cached != null)
            {
                s_MissingNamedSpriteAssets.Remove(hash);
                return cached;
            }
            if (s_MissingNamedSpriteAssets.Contains(hash))
                return null;

            string assetName = new string(buf, nameStart, nameLen);
            TMP_SpriteAsset loaded = Resources.Load<TMP_SpriteAsset>(TMP_Settings.defaultSpriteAssetPath + assetName)
                ?? Resources.Load<TMP_SpriteAsset>(assetName)
                ?? TMP_Text.InvokeSpriteAssetRequest(hash, assetName);
            if (loaded != null)
                MaterialReferenceManager.AddSpriteAsset(hash, loaded);
            else
                s_MissingNamedSpriteAssets.Add(hash);
            return loaded;
        }

        private static bool TryParseSpriteTag(
            char[] buf,
            int tagStart,
            int tagLen,
            TMP_SpriteAsset defaultSpriteAsset,
            Color32 currentTextColor,
            bool overrideHtmlColors,
            bool tintAllSprites,
            out TMP_SpriteAsset resolvedAsset,
            out TMP_SpriteCharacter resolvedChar,
            out int resolvedIndex,
            out Color32 resolvedColor,
            out bool resolvedSpriteTint)
        {
            resolvedAsset = null;
            resolvedChar = null;
            resolvedIndex = -1;
            resolvedColor = new Color32(255, 255, 255, currentTextColor.a);
            resolvedSpriteTint = false;

            int end = tagStart + tagLen;
            int pos = tagStart + 6; // right after "sprite"

            TMP_SpriteAsset targetAsset = defaultSpriteAsset ?? TMP_Settings.defaultSpriteAsset;
            bool hasName = false;
            int nameHash = 0;
            bool hasIndex = false;
            int requestedIndex = -1;
            bool hasTintAttr = false;
            bool tintValue = false;
            bool hasExplicitColor = false;
            Color32 explicitColor = default;

            if (pos < end && buf[pos] == '=')
            {
                pos++;
                ReadTagTokenValue(buf, pos, end, out int vStart, out int vLen, out pos);
                if (vLen > 0)
                {
                    if (TryParseInt(buf, vStart, vLen, out int directIdx))
                    {
                        hasIndex = true;
                        requestedIndex = directIdx;
                    }
                    else
                    {
                        targetAsset = ResolveNamedSpriteAsset(buf, vStart, vLen);
                    }
                }
            }

            while (pos < end)
            {
                while (pos < end && (buf[pos] == ' ' || buf[pos] == '\t')) pos++;
                if (pos >= end) break;

                int attrStart = pos;
                while (pos < end && buf[pos] != '=' && buf[pos] != ' ' && buf[pos] != '\t') pos++;
                int attrLen = pos - attrStart;

                int valStart = 0;
                int valLen = 0;
                bool hasVal = false;
                if (pos < end && buf[pos] == '=')
                {
                    pos++;
                    ReadTagTokenValue(buf, pos, end, out valStart, out valLen, out pos);
                    hasVal = true;
                }

                if (MatchTagCI(buf, attrStart, attrLen, "name") && hasVal && valLen > 0)
                {
                    hasName = true;
                    nameHash = ComputeSimpleHash(buf, valStart, valLen);
                }
                else if (MatchTagCI(buf, attrStart, attrLen, "index") && hasVal && TryParseInt(buf, valStart, valLen, out int idxVal))
                {
                    hasIndex = true;
                    requestedIndex = idxVal;
                }
                else if (MatchTagCI(buf, attrStart, attrLen, "tint"))
                {
                    hasTintAttr = true;
                    if (!hasVal)
                        tintValue = true;
                    else if (TryParseInt(buf, valStart, valLen, out int tv))
                        tintValue = tv != 0;
                    else
                        tintValue = MatchTagCI(buf, valStart, valLen, "true");
                }
                else if (MatchTagCI(buf, attrStart, attrLen, "color") && hasVal && valLen > 0)
                {
                    if (TryParseColor(buf, valStart, valLen, currentTextColor.a, out Color32 parsedCol))
                    {
                        hasExplicitColor = true;
                        explicitColor = parsedCol;
                    }
                }
                else if (MatchTagCI(buf, attrStart, attrLen, "anim") && hasVal && valLen > 0 && !hasIndex && !hasName)
                {
                    int comma = valStart;
                    int valEnd = valStart + valLen;
                    while (comma < valEnd && buf[comma] != ',') comma++;
                    if (TryParseInt(buf, valStart, comma - valStart, out int animStart))
                    {
                        hasIndex = true;
                        requestedIndex = animStart;
                    }
                }
            }

            if (targetAsset == null)
                return false;

            if (hasName)
            {
                resolvedAsset = TMP_SpriteAsset.SearchForSpriteByHashCode(targetAsset, nameHash, true, out resolvedIndex);
                if (resolvedAsset == null && TMP_Settings.defaultSpriteAsset != null && !ReferenceEquals(targetAsset, TMP_Settings.defaultSpriteAsset))
                    resolvedAsset = TMP_SpriteAsset.SearchForSpriteByHashCode(TMP_Settings.defaultSpriteAsset, nameHash, true, out resolvedIndex);
            }
            else if (hasIndex && requestedIndex >= 0)
            {
                resolvedAsset = targetAsset;
                resolvedIndex = requestedIndex;
            }
            else
            {
                return false;
            }

            if (resolvedAsset == null || resolvedIndex < 0)
                return false;

            resolvedChar = resolvedAsset.GetSpriteCharacterByIndex(resolvedIndex);
            if (resolvedChar == null || resolvedChar.glyph == null)
                return false;

            if (hasExplicitColor && !overrideHtmlColors)
            {
                resolvedColor = explicitColor;
                resolvedSpriteTint = false;
            }
            else if (hasTintAttr ? tintValue : tintAllSprites)
            {
                resolvedColor = currentTextColor;
                resolvedSpriteTint = true;
            }
            else
            {
                resolvedColor = new Color32(255, 255, 255, currentTextColor.a);
                resolvedSpriteTint = false;
            }

            return true;
        }

        private static int ComputeUpperHash(char[] buf, int start, int len)
        {
            int h = 0;
            for (int i = 0; i < len; i++)
                h = ((h << 5) + h) ^ TMP_TextParsingUtilities.ToUpperASCIIFast(buf[start + i]);
            return h;
        }

        private void ApplyInlineTagSequence(
            string tagSeq, Color32 baseColor, float baseFontSize,
            ref int colorTop, ref int sizeTop, ref int cspaceTop, ref int mspaceTop, ref int voffTop,
            ref int boldDepth, ref int italicDepth, ref int underlineDepth, ref int strikeDepth,
            ref int upperDepth, ref int lowerDepth, ref int smallCapsDepth, ref int supDepth, ref int subDepth,
            ref int nobrDepth, ref bool inNoParse, ref int activeLink)
        {
            if (string.IsNullOrEmpty(tagSeq)) return;
            int len = Math.Min(tagSeq.Length, m_StyleScratch.Length);
            tagSeq.CopyTo(0, m_StyleScratch, 0, len);
            for (int k = 0; k < len; k++)
            {
                if (m_StyleScratch[k] == '<')
                {
                    int close = FindTagClose(m_StyleScratch, k + 1, len);
                    if (close > k + 1)
                    {
                        TryApplyTag(m_StyleScratch, k + 1, close - (k + 1), baseColor, baseFontSize,
                            ref colorTop, ref sizeTop, ref cspaceTop, ref mspaceTop, ref voffTop,
                            ref boldDepth, ref italicDepth, ref underlineDepth, ref strikeDepth,
                            ref upperDepth, ref lowerDepth, ref smallCapsDepth, ref supDepth, ref subDepth,
                            ref nobrDepth, ref inNoParse, ref activeLink, out _, out _);
                        k = close;
                    }
                }
            }
        }

        private static int FindTagClose(char[] buf, int start, int len)
        {
            for (int i = start; i < len; i++)
            {
                if (buf[i] == '>') return i;
                if (buf[i] == '<') return -1;
            }
            return -1;
        }

        private static bool MatchTagCI(char[] buf, int start, int len, string target)
        {
            if (len != target.Length) return false;
            for (int i = 0; i < len; i++)
                if (TMP_TextUtilities.ToLowerFast(buf[start + i]) != target[i])
                    return false;
            return true;
        }

        private static bool StartsWithCI(char[] buf, int start, int len, string prefix)
        {
            if (len < prefix.Length) return false;
            for (int i = 0; i < prefix.Length; i++)
                if (TMP_TextUtilities.ToLowerFast(buf[start + i]) != prefix[i])
                    return false;
            return true;
        }

        private bool TryApplyTag(
            char[] buf, int start, int len, Color32 baseColor, float baseFontSize,
            ref int colorTop, ref int sizeTop, ref int cspaceTop, ref int mspaceTop, ref int voffTop,
            ref int boldDepth, ref int italicDepth, ref int underlineDepth, ref int strikeDepth,
            ref int upperDepth, ref int lowerDepth, ref int smallCapsDepth, ref int supDepth, ref int subDepth,
            ref int nobrDepth, ref bool inNoParse, ref int activeLink,
            out bool emitLineBreak, out bool emitPageBreak)
        {
            emitLineBreak = false;
            emitPageBreak = false;
            if (len <= 0) return false;

            if (MatchTagCI(buf, start, len, "b")) { boldDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/b")) { if (boldDepth > 0) boldDepth--; return true; }
            if (MatchTagCI(buf, start, len, "i")) { italicDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/i")) { if (italicDepth > 0) italicDepth--; return true; }
            if (MatchTagCI(buf, start, len, "u")) { underlineDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/u")) { if (underlineDepth > 0) underlineDepth--; return true; }
            if (MatchTagCI(buf, start, len, "s")) { strikeDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/s")) { if (strikeDepth > 0) strikeDepth--; return true; }
            if (MatchTagCI(buf, start, len, "sup")) { supDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/sup")) { if (supDepth > 0) supDepth--; return true; }
            if (MatchTagCI(buf, start, len, "sub")) { subDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/sub")) { if (subDepth > 0) subDepth--; return true; }
            if (MatchTagCI(buf, start, len, "allcaps") || MatchTagCI(buf, start, len, "uppercase")) { upperDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/allcaps") || MatchTagCI(buf, start, len, "/uppercase")) { if (upperDepth > 0) upperDepth--; return true; }
            if (MatchTagCI(buf, start, len, "lowercase")) { lowerDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/lowercase")) { if (lowerDepth > 0) lowerDepth--; return true; }
            if (MatchTagCI(buf, start, len, "smallcaps")) { smallCapsDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/smallcaps")) { if (smallCapsDepth > 0) smallCapsDepth--; return true; }
            if (MatchTagCI(buf, start, len, "nobr")) { nobrDepth++; return true; }
            if (MatchTagCI(buf, start, len, "/nobr")) { if (nobrDepth > 0) nobrDepth--; return true; }
            if (MatchTagCI(buf, start, len, "noparse")) { inNoParse = true; return true; }
            if (MatchTagCI(buf, start, len, "br")) { emitLineBreak = true; return true; }
            if (MatchTagCI(buf, start, len, "page")) { emitPageBreak = true; return true; }

            if (MatchTagCI(buf, start, len, "/color")) { if (colorTop > 0) colorTop--; return true; }
            if (StartsWithCI(buf, start, len, "color="))
            {
                if (TryParseColor(buf, start + 6, len - 6, baseColor.a, out Color32 col))
                {
                    if (colorTop + 1 < m_ColorStack.Length) colorTop++;
                    m_ColorStack[colorTop] = col;
                    return true;
                }
                return false;
            }
            if (buf[start] == '#' && TryParseHexColor(buf, start, len, baseColor.a, out Color32 shortHex))
            {
                if (colorTop + 1 < m_ColorStack.Length) colorTop++;
                m_ColorStack[colorTop] = shortHex;
                return true;
            }

            if (StartsWithCI(buf, start, len, "alpha=#") && len >= 9)
            {
                byte a = (byte)((TMP_TextUtilities.HexToInt(buf[start + 7]) << 4) | TMP_TextUtilities.HexToInt(buf[start + 8]));
                Color32 cur = m_ColorStack[colorTop];
                cur.a = a;
                m_ColorStack[colorTop] = cur;
                return true;
            }

            if (MatchTagCI(buf, start, len, "/size")) { if (sizeTop > 0) sizeTop--; return true; }
            if (StartsWithCI(buf, start, len, "size="))
            {
                if (TryParseNumber(buf, start + 5, len - 5, out float val, out bool isPercent))
                {
                    if (sizeTop + 1 < m_SizeStack.Length) sizeTop++;
                    m_SizeStack[sizeTop] = isPercent ? val * 0.01f : Mathf.Max(0.05f, val / baseFontSize);
                    return true;
                }
                return false;
            }

            if (MatchTagCI(buf, start, len, "/link")) { activeLink = -1; return true; }
            if (StartsWithCI(buf, start, len, "link="))
            {
                int idStart = start + 5;
                int idLen = len - 5;
                if (idLen >= 2 && (buf[idStart] == '"' || buf[idStart] == '\'') && buf[idStart + idLen - 1] == buf[idStart])
                {
                    idStart++;
                    idLen -= 2;
                }
                activeLink = AddLink(idStart, idLen, m_ParsedCount);
                return true;
            }

            if (MatchTagCI(buf, start, len, "/cspace")) { if (cspaceTop > 0) cspaceTop--; return true; }
            if (StartsWithCI(buf, start, len, "cspace=") && TryParseNumber(buf, start + 7, len - 7, out float cs, out _))
            {
                if (cspaceTop + 1 < m_CSpaceStack.Length) cspaceTop++;
                m_CSpaceStack[cspaceTop] = cs;
                return true;
            }

            if (MatchTagCI(buf, start, len, "/mspace")) { if (mspaceTop > 0) mspaceTop--; return true; }
            if (StartsWithCI(buf, start, len, "mspace=") && TryParseNumber(buf, start + 7, len - 7, out float ms, out _))
            {
                if (mspaceTop + 1 < m_MSpaceStack.Length) mspaceTop++;
                m_MSpaceStack[mspaceTop] = ms;
                return true;
            }

            if (MatchTagCI(buf, start, len, "/voffset")) { if (voffTop > 0) voffTop--; return true; }
            if (StartsWithCI(buf, start, len, "voffset=") && TryParseNumber(buf, start + 8, len - 8, out float vo, out _))
            {
                if (voffTop + 1 < m_VOffsetStack.Length) voffTop++;
                m_VOffsetStack[voffTop] = vo;
                return true;
            }

            // Recognized formatting/layout tags accepted cleanly without emitting literal tag text
            if (StartsWithCI(buf, start, len, "align=") || MatchTagCI(buf, start, len, "/align") ||
                StartsWithCI(buf, start, len, "font=") || MatchTagCI(buf, start, len, "/font") ||
                StartsWithCI(buf, start, len, "material=") || MatchTagCI(buf, start, len, "/material") ||
                StartsWithCI(buf, start, len, "style=") || MatchTagCI(buf, start, len, "/style") ||
                StartsWithCI(buf, start, len, "mark=") || MatchTagCI(buf, start, len, "/mark") ||
                StartsWithCI(buf, start, len, "indent=") || MatchTagCI(buf, start, len, "/indent") ||
                StartsWithCI(buf, start, len, "line-height=") || MatchTagCI(buf, start, len, "/line-height") ||
                StartsWithCI(buf, start, len, "line-indent=") ||
                StartsWithCI(buf, start, len, "margin=") || MatchTagCI(buf, start, len, "/margin") ||
                StartsWithCI(buf, start, len, "pos=") || StartsWithCI(buf, start, len, "space=") ||
                StartsWithCI(buf, start, len, "rotate=") || MatchTagCI(buf, start, len, "/rotate") ||
                StartsWithCI(buf, start, len, "scale=") || MatchTagCI(buf, start, len, "/scale") ||
                StartsWithCI(buf, start, len, "width=") || MatchTagCI(buf, start, len, "/width") ||
                StartsWithCI(buf, start, len, "gradient=") || MatchTagCI(buf, start, len, "/gradient") ||
                StartsWithCI(buf, start, len, "sprite"))
            {
                return true;
            }

            return false;
        }

        private static FontStyles ComposeStyle(int b, int i, int u, int s, int up, int lo, int sc, int sup, int sub)
        {
            FontStyles st = FontStyles.Normal;
            if (b > 0) st |= FontStyles.Bold;
            if (i > 0) st |= FontStyles.Italic;
            if (u > 0) st |= FontStyles.Underline;
            if (s > 0) st |= FontStyles.Strikethrough;
            if (up > 0) st |= FontStyles.UpperCase;
            if (lo > 0) st |= FontStyles.LowerCase;
            if (sc > 0) st |= FontStyles.SmallCaps;
            if (sup > 0) st |= FontStyles.Superscript;
            if (sub > 0) st |= FontStyles.Subscript;
            return st;
        }

        private static bool TryParseColor(char[] buf, int start, int len, byte defaultAlpha, out Color32 col)
        {
            if (len >= 2 && (buf[start] == '"' || buf[start] == '\'') && buf[start + len - 1] == buf[start])
            {
                start++;
                len -= 2;
            }
            if (len <= 0) { col = default; return false; }
            if (buf[start] == '#')
                return TryParseHexColor(buf, start, len, defaultAlpha, out col);

            if (MatchTagCI(buf, start, len, "red")) { col = new Color32(255, 0, 0, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "green")) { col = new Color32(0, 255, 0, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "blue")) { col = new Color32(0, 0, 255, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "white")) { col = new Color32(255, 255, 255, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "black")) { col = new Color32(0, 0, 0, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "yellow")) { col = new Color32(255, 255, 0, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "orange")) { col = new Color32(255, 165, 0, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "purple")) { col = new Color32(128, 0, 128, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "cyan")) { col = new Color32(0, 255, 255, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "magenta")) { col = new Color32(255, 0, 255, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "grey") || MatchTagCI(buf, start, len, "gray")) { col = new Color32(128, 128, 128, defaultAlpha); return true; }
            if (MatchTagCI(buf, start, len, "clear")) { col = new Color32(0, 0, 0, 0); return true; }
            col = default;
            return false;
        }

        private static bool TryParseHexColor(char[] buf, int start, int len, byte defaultAlpha, out Color32 col)
        {
            col = default;
            int hexLen = len - 1;
            int s = start + 1;
            if (hexLen == 6 || hexLen == 8)
            {
                byte r = (byte)((TMP_TextUtilities.HexToInt(buf[s]) << 4) | TMP_TextUtilities.HexToInt(buf[s + 1]));
                byte g = (byte)((TMP_TextUtilities.HexToInt(buf[s + 2]) << 4) | TMP_TextUtilities.HexToInt(buf[s + 3]));
                byte b = (byte)((TMP_TextUtilities.HexToInt(buf[s + 4]) << 4) | TMP_TextUtilities.HexToInt(buf[s + 5]));
                byte a = hexLen == 8 ? (byte)((TMP_TextUtilities.HexToInt(buf[s + 6]) << 4) | TMP_TextUtilities.HexToInt(buf[s + 7])) : defaultAlpha;
                col = new Color32(r, g, b, a);
                return true;
            }
            if (hexLen == 3 || hexLen == 4)
            {
                int r = TMP_TextUtilities.HexToInt(buf[s]); r |= r << 4;
                int g = TMP_TextUtilities.HexToInt(buf[s + 1]); g |= g << 4;
                int b = TMP_TextUtilities.HexToInt(buf[s + 2]); b |= b << 4;
                int a = hexLen == 4 ? (TMP_TextUtilities.HexToInt(buf[s + 3]) * 17) : defaultAlpha;
                col = new Color32((byte)r, (byte)g, (byte)b, (byte)a);
                return true;
            }
            return false;
        }

        private static bool TryParseNumber(char[] buf, int start, int len, out float value, out bool isPercent)
        {
            value = 0f;
            isPercent = false;
            if (len <= 0) return false;
            if (buf[start + len - 1] == '%') { isPercent = true; len--; }
            else if (len >= 2 && TMP_TextUtilities.ToLowerFast(buf[start + len - 2]) == 'p' && TMP_TextUtilities.ToLowerFast(buf[start + len - 1]) == 'x') len -= 2;
            else if (len >= 2 && TMP_TextUtilities.ToLowerFast(buf[start + len - 2]) == 'e' && TMP_TextUtilities.ToLowerFast(buf[start + len - 1]) == 'm') len -= 2;

            bool neg = false;
            int i = start;
            int end = start + len;
            if (i < end && (buf[i] == '-' || buf[i] == '+')) { neg = buf[i] == '-'; i++; }

            bool any = false;
            float accum = 0f;
            float fracScale = 0f;
            for (; i < end; i++)
            {
                char c = buf[i];
                if (c >= '0' && c <= '9')
                {
                    any = true;
                    if (fracScale == 0f) accum = accum * 10f + (c - '0');
                    else { fracScale *= 0.1f; accum += (c - '0') * fracScale; }
                }
                else if (c == '.' && fracScale == 0f)
                {
                    fracScale = 1f;
                }
                else
                {
                    return false;
                }
            }
            if (!any) return false;
            value = neg ? -accum : accum;
            return true;
        }

        private static TMP_FontAsset GetGlyphFont(in ParsedGlyph pg, TMP_FontAsset defaultFont)
        {
            return (pg.FontChar != null ? pg.FontChar.textAsset as TMP_FontAsset : null) ?? defaultFont;
        }

        private static bool IsSyntheticBold(in ParsedGlyph pg)
        {
            return !pg.IsAlternativeTypeface && ((pg.Style & FontStyles.Bold) != 0 || pg.Weight >= FontWeight.Bold);
        }

        private static float PackFaceUV(float x, float y)
        {
            double x0 = Math.Floor(Mathf.Clamp01(x) * 511.0);
            double y0 = Math.Floor(Mathf.Clamp01(y) * 511.0);
            return (float)(x0 * 4096.0 + y0);
        }

        private static float GetGlyphBaseScale(in ParsedGlyph pg, TMP_FontAsset defaultFont, float effectiveFontSize, float defaultBaseScale)
        {
            var glyphFont = GetGlyphFont(pg, defaultFont);
            if (glyphFont == null || ReferenceEquals(glyphFont, defaultFont))
                return defaultBaseScale;
            float ps = glyphFont.faceInfo.pointSize > 0 ? glyphFont.faceInfo.pointSize : 36f;
            float fs = glyphFont.faceInfo.scale > 0f ? glyphFont.faceInfo.scale : 1f;
            return (effectiveFontSize / ps) * fs;
        }

        private static float GetCharTrailingSpacing(
            in ParsedGlyph pg,
            TMP_FontAsset font,
            float effectiveFontSize,
            float charSpacing)
        {
            if (pg.IsLineBreak || pg.IsPageBreak || pg.MonoSpace > 0f) return 0f;
            float styleSpacing = 0f;
            if (!pg.IsSprite)
            {
                var glyphFont = GetGlyphFont(pg, font);
                bool isSynthBold = IsSyntheticBold(pg);
                if (glyphFont != null)
                    styleSpacing = glyphFont.normalSpacingOffset + (isSynthBold ? glyphFont.boldSpacing : 0f);
                else if (isSynthBold)
                    styleSpacing = 7f;
            }
            float emUnit = effectiveFontSize * pg.SizeScale * 0.01f;
            return (styleSpacing + charSpacing + pg.ExtraCharSpace) * emUnit;
        }

        private static float GetSpriteScale(in ParsedGlyph pg, TMP_FontAsset font, float baseScale)
        {
            if (pg.SpriteChar == null || pg.SpriteChar.glyph == null)
                return baseScale * pg.SizeScale;
            float fontAscent = (font != null && font.faceInfo.ascentLine > 0f)
                ? font.faceInfo.ascentLine
                : ((font != null && font.faceInfo.pointSize > 0f ? font.faceInfo.pointSize : 36f) * 0.85f);
            float spriteH = pg.SpriteChar.glyph.metrics.height;
            float heightRatio = spriteH > 0f ? (fontAscent / spriteH) : 1f;
            float spriteAssetScale = (pg.SpriteAsset != null && pg.SpriteAsset.faceInfo.scale > 0f)
                ? pg.SpriteAsset.faceInfo.scale
                : 1f;
            float charScale = pg.SpriteChar.scale > 0f ? pg.SpriteChar.scale : 1f;
            float glyphScale = pg.SpriteChar.glyph.scale > 0f ? pg.SpriteChar.glyph.scale : 1f;
            return baseScale * pg.SizeScale * heightRatio * spriteAssetScale * charScale * glyphScale;
        }

        private static float GetCharAdvance(
            in ParsedGlyph pg,
            TMP_FontAsset font,
            float effectiveFontSize,
            float baseScale,
            float charSpacing,
            float wordSpacing,
            float fallbackAdvance)
        {
            if (pg.IsLineBreak || pg.IsPageBreak) return 0f;
            if (pg.MonoSpace > 0f) return pg.MonoSpace * baseScale;
            if (pg.IsSprite)
            {
                float spScale = GetSpriteScale(pg, font, baseScale);
                float spAdv = (pg.SpriteChar != null && pg.SpriteChar.glyph != null)
                    ? pg.SpriteChar.glyph.metrics.horizontalAdvance * spScale
                    : fallbackAdvance * baseScale * pg.SizeScale;
                spAdv += GetCharTrailingSpacing(pg, font, effectiveFontSize, charSpacing);
                return spAdv;
            }
            float glyphBaseScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale);
            float scale = glyphBaseScale * pg.SizeScale;
            float adv;
            if (pg.FontChar != null && pg.FontChar.glyph != null)
                adv = pg.FontChar.glyph.metrics.horizontalAdvance * scale * pg.FontChar.scale;
            else
                adv = fallbackAdvance * scale;
            float emUnit = effectiveFontSize * pg.SizeScale * 0.01f;
            if (pg.Character == ' ')
                adv += wordSpacing * emUnit;
            adv += GetCharTrailingSpacing(pg, font, effectiveFontSize, charSpacing);
            return adv;
        }

        private static bool TryLookupPairAdjustment(
            TMP_FontAsset defaultFont,
            in ParsedGlyph first,
            in ParsedGlyph second,
            out GlyphPairAdjustmentRecord record)
        {
            if (first.IsLineBreak || first.IsPageBreak || second.IsLineBreak || second.IsPageBreak ||
                first.IsSprite || second.IsSprite ||
                first.MonoSpace > 0f || first.FontChar == null || second.FontChar == null)
            {
                record = default;
                return false;
            }

            var firstFont = (first.FontChar.textAsset as TMP_FontAsset) ?? defaultFont;
            var secondFont = (second.FontChar.textAsset as TMP_FontAsset) ?? defaultFont;
            if (firstFont == null || !ReferenceEquals(firstFont, secondFont))
            {
                record = default;
                return false;
            }

            var featureTable = firstFont.fontFeatureTable;
            if (featureTable == null)
            {
                record = default;
                return false;
            }

            return featureTable.TryGetGlyphPairAdjustmentRecord(
                first.FontChar.glyphIndex,
                second.FontChar.glyphIndex,
                out record);
        }

        public Vector2 LayoutLines(
            TMP_FontAsset font,
            float fontSize,
            float maxWidth,
            float maxHeight,
            TextWrappingModes wrapMode,
            TextOverflowModes overflowMode,
            float characterSpacing,
            float wordSpacing,
            float lineSpacing,
            bool enableKerning,
            out int pageCount,
            out bool truncated,
            out int fittedCharCount,
            float unitScale = 1f)
        {
            return LayoutLines(
                font, fontSize, maxWidth, maxHeight, wrapMode, overflowMode,
                characterSpacing, wordSpacing, lineSpacing, enableKerning,
                out pageCount, out truncated, out fittedCharCount, out _, unitScale);
        }

        internal Vector2 LayoutLines(
            TMP_FontAsset font,
            float fontSize,
            float maxWidth,
            float maxHeight,
            TextWrappingModes wrapMode,
            TextOverflowModes overflowMode,
            float characterSpacing,
            float wordSpacing,
            float lineSpacing,
            bool enableKerning,
            out int pageCount,
            out bool truncated,
            out int fittedCharCount,
            out bool hadForcedWordBreak,
            float unitScale = 1f)
        {
            m_LineCount = 0;
            pageCount = 1;
            truncated = false;
            fittedCharCount = m_ParsedCount;
            hadForcedWordBreak = false;

            if (m_ParsedCount == 0)
                return Vector2.zero;

            float effectiveFontSize = fontSize * unitScale;
            float pointSize = (font != null && font.faceInfo.pointSize > 0) ? font.faceInfo.pointSize : 36f;
            float faceScale = (font != null && font.faceInfo.scale > 0f) ? font.faceInfo.scale : 1f;
            float baseScale = (effectiveFontSize / pointSize) * faceScale;
            float rawAsc = font != null && font.faceInfo.ascentLine > 0f ? font.faceInfo.ascentLine : pointSize * 0.85f;
            float rawDesc = font != null && font.faceInfo.descentLine < 0f ? font.faceInfo.descentLine : -pointSize * 0.25f;
            float rawLineH = font != null && font.faceInfo.lineHeight > 0f ? font.faceInfo.lineHeight : pointSize * 1.2f;
            float asc = rawAsc * baseScale;
            float desc = rawDesc * baseScale;
            float cap = (font != null ? font.faceInfo.capLine : 0f) * baseScale;
            float lineGap = (rawLineH - (rawAsc - rawDesc)) * baseScale;
            float lineSpacingDelta = lineSpacing * 0.01f * effectiveFontSize;
            float fallbackAdv = pointSize * 0.55f;

            bool hasFiniteMaxWidth = maxWidth > 0f && !float.IsInfinity(maxWidth);
            float effectiveMaxWidth = hasFiniteMaxWidth ? maxWidth + k_HorizontalFitEpsilon : maxWidth;
            bool doWrap = (wrapMode == TextWrappingModes.Normal || wrapMode == TextWrappingModes.PreserveWhitespace) && hasFiniteMaxWidth;

            int lineStart = 0;
            float curX = 0f;
            float lastVisWidth = 0f;
            int lastBreakIdx = -1;
            float widthAtLastBreak = 0f;
            float maxLineW = 0f;

            int i = 0;
            while (i < m_ParsedCount)
            {
                ref readonly var pg = ref m_Parsed[i];
                if (pg.IsLineBreak || pg.IsPageBreak)
                {
                    float lineW = i > lineStart ? lastVisWidth : 0f;
                    AddLine(new MeasuredLine
                    {
                        StartIndex = lineStart,
                        EndIndex = i,
                        VisibleEndIndex = i - 1,
                        Width = lineW,
                        Ascender = asc,
                        Descender = desc,
                        PageIndex = pageCount - 1
                    });
                    if (lineW > maxLineW) maxLineW = lineW;
                    if (pg.IsPageBreak) pageCount++;
                    lineStart = i + 1;
                    curX = 0f;
                    lastVisWidth = 0f;
                    lastBreakIdx = -1;
                    i++;
                    continue;
                }

                float kernFirstAdv = 0f;
                float kernSecondAdv = 0f;
                if (enableKerning && i > lineStart && TryLookupPairAdjustment(font, m_Parsed[i - 1], pg, out var pairRec))
                {
                    ref readonly var prevPg = ref m_Parsed[i - 1];
                    float prevScale = GetGlyphBaseScale(prevPg, font, effectiveFontSize, baseScale) * prevPg.SizeScale * (prevPg.FontChar != null ? prevPg.FontChar.scale : 1f);
                    float curScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * (pg.FontChar != null ? pg.FontChar.scale : 1f);
                    kernFirstAdv = pairRec.firstAdjustmentRecord.glyphValueRecord.xAdvance * prevScale;
                    kernSecondAdv = pairRec.secondAdjustmentRecord.glyphValueRecord.xAdvance * curScale;
                }

                float effectiveCurX = curX + kernFirstAdv;
                float adv = GetCharAdvance(pg, font, effectiveFontSize, baseScale, characterSpacing, wordSpacing, fallbackAdv) + kernSecondAdv;
                float trailing = GetCharTrailingSpacing(pg, font, effectiveFontSize, characterSpacing);
                float charEndWidth = effectiveCurX + adv - trailing;

                if (pg.IsWhitespace && !pg.NoBreak)
                {
                    lastBreakIdx = i;
                    widthAtLastBreak = lastVisWidth;
                }

                if (doWrap && charEndWidth > effectiveMaxWidth && i > lineStart)
                {
                    if (lastBreakIdx >= lineStart)
                    {
                        AddLine(new MeasuredLine
                        {
                            StartIndex = lineStart,
                            EndIndex = lastBreakIdx,
                            VisibleEndIndex = lastBreakIdx - 1,
                            Width = widthAtLastBreak,
                            Ascender = asc,
                            Descender = desc,
                            PageIndex = pageCount - 1
                        });
                        if (widthAtLastBreak > maxLineW) maxLineW = widthAtLastBreak;
                        i = lastBreakIdx + 1;
                        lineStart = i;
                        curX = 0f;
                        lastVisWidth = 0f;
                        lastBreakIdx = -1;
                        continue;
                    }
                    else
                    {
                        hadForcedWordBreak = true;
                        float lineW = lastVisWidth;
                        AddLine(new MeasuredLine
                        {
                            StartIndex = lineStart,
                            EndIndex = i - 1,
                            VisibleEndIndex = i - 1,
                            Width = lineW,
                            Ascender = asc,
                            Descender = desc,
                            PageIndex = pageCount - 1
                        });
                        if (lineW > maxLineW) maxLineW = lineW;
                        lineStart = i;
                        curX = 0f;
                        lastVisWidth = 0f;
                        lastBreakIdx = -1;
                        continue;
                    }
                }

                if (!doWrap && (overflowMode == TextOverflowModes.Truncate || overflowMode == TextOverflowModes.Ellipsis) &&
                    hasFiniteMaxWidth && charEndWidth > effectiveMaxWidth)
                {
                    truncated = true;
                    float lineW = lastVisWidth;
                    AddLine(new MeasuredLine
                    {
                        StartIndex = lineStart,
                        EndIndex = Math.Max(lineStart, i - 1),
                        VisibleEndIndex = Math.Max(lineStart, i - 1),
                        Width = lineW,
                        Ascender = asc,
                        Descender = desc,
                        PageIndex = pageCount - 1
                    });
                    if (lineW > maxLineW) maxLineW = lineW;
                    fittedCharCount = i;
                    lineStart = m_ParsedCount;
                    break;
                }

                curX = effectiveCurX + adv;
                if (!pg.IsWhitespace)
                    lastVisWidth = charEndWidth;
                i++;
            }

            if (lineStart < m_ParsedCount)
            {
                float lineW = lastVisWidth;
                AddLine(new MeasuredLine
                {
                    StartIndex = lineStart,
                    EndIndex = m_ParsedCount - 1,
                    VisibleEndIndex = m_ParsedCount - 1,
                    Width = lineW,
                    Ascender = asc,
                    Descender = desc,
                    PageIndex = pageCount - 1
                });
                if (lineW > maxLineW) maxLineW = lineW;
            }

            // Compute per-line font metrics (accounting for rich-text <size> scaling)
            for (int l = 0; l < m_LineCount; l++)
            {
                float lineMaxScale = 1f;
                bool hasLineChar = false;
                int ls = m_Lines[l].StartIndex;
                int le = Math.Min(m_Lines[l].EndIndex, m_ParsedCount - 1);
                for (int idx = ls; idx <= le; idx++)
                {
                    if (m_Parsed[idx].IsLineBreak || m_Parsed[idx].IsPageBreak)
                        continue;
                    float sc = m_Parsed[idx].SizeScale;
                    if (!hasLineChar || sc > lineMaxScale)
                    {
                        lineMaxScale = sc;
                        hasLineChar = true;
                    }
                }
                if (!hasLineChar && ls >= 0 && ls <= le)
                    lineMaxScale = m_Parsed[ls].SizeScale;
                m_Lines[l].Ascender = asc * lineMaxScale;
                m_Lines[l].Descender = desc * lineMaxScale;
                m_Lines[l].CapHeight = cap * lineMaxScale;
            }

            // Compute vertical layout, truncation, and pagination.
            // Inter-line baseline advance follows Unity TextCore/TMP:
            //   lineDelta = -prevLine.Descender + curLine.Ascender + lineGap + lineSpacingDelta
            // so lines scaled by <size=...> rich-text tags advance by their actual ascender/descender
            // instead of collapsing onto the base fontSize's constant lineHeight.
            float totalHeight = 0f;
            if (overflowMode == TextOverflowModes.Page && maxHeight > 0f && !float.IsInfinity(maxHeight))
            {
                int currentPage = 0;
                int prevExplicitPage = 0;
                bool firstOnPage = true;
                float pageFirstTop = 0f;
                float prevBaselineY = 0f;
                for (int l = 0; l < m_LineCount; l++)
                {
                    if (m_Lines[l].PageIndex > prevExplicitPage)
                    {
                        currentPage += (m_Lines[l].PageIndex - prevExplicitPage);
                        prevExplicitPage = m_Lines[l].PageIndex;
                        firstOnPage = true;
                    }
                    else if (!firstOnPage)
                    {
                        float step = -m_Lines[l - 1].Descender + m_Lines[l].Ascender + lineGap + lineSpacingDelta;
                        float candBaselineY = prevBaselineY - step;
                        float candPageH = pageFirstTop - (candBaselineY + m_Lines[l].Descender);
                        if (candPageH > maxHeight + 0.01f)
                        {
                            currentPage++;
                            firstOnPage = true;
                        }
                    }

                    m_Lines[l].PageIndex = currentPage;
                    if (firstOnPage)
                    {
                        m_Lines[l].BaselineY = -m_Lines[l].Ascender;
                        pageFirstTop = m_Lines[l].BaselineY + m_Lines[l].Ascender;
                        firstOnPage = false;
                    }
                    else
                    {
                        float step = -m_Lines[l - 1].Descender + m_Lines[l].Ascender + lineGap + lineSpacingDelta;
                        m_Lines[l].BaselineY = prevBaselineY - step;
                    }
                    prevBaselineY = m_Lines[l].BaselineY;
                    float curPageH = pageFirstTop - (prevBaselineY + m_Lines[l].Descender);
                    if (curPageH > totalHeight) totalHeight = curPageH;
                }
                pageCount = currentPage + 1;
            }
            else
            {
                for (int l = 0; l < m_LineCount; l++)
                {
                    if (l == 0)
                    {
                        m_Lines[l].BaselineY = -m_Lines[0].Ascender;
                    }
                    else
                    {
                        float step = -m_Lines[l - 1].Descender + m_Lines[l].Ascender + lineGap + lineSpacingDelta;
                        m_Lines[l].BaselineY = m_Lines[l - 1].BaselineY - step;
                    }
                }

                if (m_LineCount > 0)
                    totalHeight = (m_Lines[0].BaselineY + m_Lines[0].Ascender) - (m_Lines[m_LineCount - 1].BaselineY + m_Lines[m_LineCount - 1].Descender);

                int allowedLines = m_LineCount;
                if ((overflowMode == TextOverflowModes.Truncate || overflowMode == TextOverflowModes.Ellipsis) && maxHeight > 0f && !float.IsInfinity(maxHeight))
                {
                    int maxFitLines = 0;
                    for (int l = 0; l < m_LineCount; l++)
                    {
                        float hUpToL = (m_Lines[0].BaselineY + m_Lines[0].Ascender) - (m_Lines[l].BaselineY + m_Lines[l].Descender);
                        if (hUpToL <= maxHeight + 0.01f)
                            maxFitLines = l + 1;
                        else
                            break;
                    }
                    if (maxFitLines < m_LineCount)
                    {
                        allowedLines = maxFitLines;
                        truncated = true;
                    }
                }

                if (truncated)
                {
                    m_LineCount = allowedLines;
                    fittedCharCount = allowedLines > 0 ? Math.Min(fittedCharCount, m_Lines[allowedLines - 1].EndIndex + 1) : 0;
                    if (overflowMode == TextOverflowModes.Ellipsis && fittedCharCount > 0 && font != null)
                    {
                        int replaceIdx = fittedCharCount - 1;
                        ref var rep = ref m_Parsed[replaceIdx];
                        bool ellAlt;
                        TMP_Character ellChar = TMP_FontAssetUtilities.GetCharacterFromFontAsset(0x2026u, font, true, rep.Style, rep.Weight, out ellAlt)
                                                ?? TMP_FontAssetUtilities.GetCharacterFromFontAsset('.', font, true, rep.Style, rep.Weight, out ellAlt);
                        if (ellChar != null)
                        {
                            rep.Character = (char)ellChar.unicode;
                            rep.FontChar = ellChar;
                            rep.IsAlternativeTypeface = ellAlt;
                            rep.IsWhitespace = false;
                            rep.IsSprite = false;
                            rep.SpriteTint = false;
                            rep.SpriteAsset = null;
                            rep.SpriteChar = null;
                            rep.SpriteIndex = -1;
                        }
                    }
                }
            }

            return new Vector2(maxLineW, totalHeight);
        }

        public float SolveAutoSize(
            TMP_FontAsset font,
            float minSize,
            float maxSize,
            float boxWidth,
            float boxHeight,
            TextWrappingModes wrapMode,
            float characterSpacing,
            float wordSpacing,
            float lineSpacing,
            bool enableKerning,
            float unitScale = 1f)
        {
            float lo = Mathf.Max(0.05f, minSize);
            float hi = Mathf.Max(lo, maxSize);
            if (m_ParsedCount == 0)
                return hi;
            if (boxWidth <= 0f || boxHeight <= 0f)
                return lo;

            Vector2 maxSz = LayoutLines(font, hi, boxWidth, boxHeight, wrapMode, TextOverflowModes.Overflow, characterSpacing, wordSpacing, lineSpacing, enableKerning, out _, out _, out _, out bool maxForcedBreak, unitScale);
            if (!maxForcedBreak && maxSz.x <= boxWidth + 0.001f && maxSz.y <= boxHeight + 0.001f)
                return hi;

            // Unity 6000.0 TMP AutoSize converges at 0.05 pt resolution and shrinks the font
            // rather than splitting a single token mid-word (unless even minSize cannot fit it).
            int stepLo = Mathf.CeilToInt(lo * 20f - 1e-4f);
            int stepHi = Mathf.FloorToInt(hi * 20f + 1e-4f);
            float best = lo;

            if (stepLo <= stepHi)
            {
                int sLo = stepLo;
                int sHi = stepHi;
                while (sLo <= sHi)
                {
                    int sMid = sLo + ((sHi - sLo) >> 1);
                    float mid = sMid * 0.05f;
                    Vector2 sz = LayoutLines(font, mid, boxWidth, boxHeight, wrapMode, TextOverflowModes.Overflow, characterSpacing, wordSpacing, lineSpacing, enableKerning, out _, out _, out _, out bool forcedBreak, unitScale);
                    if (!forcedBreak && sz.x <= boxWidth + 0.001f && sz.y <= boxHeight + 0.001f)
                    {
                        best = mid;
                        sLo = sMid + 1;
                    }
                    else
                    {
                        sHi = sMid - 1;
                    }
                }
            }
            return best;
        }

        public void PopulateTextInfoAndMesh(
            TMP_Text owner,
            TMP_FontAsset font,
            Material material,
            Mesh mesh,
            Rect rect,
            Vector4 margin,
            float fontSize,
            float lossyScaleY,
            TextAlignmentOptions alignment,
            TextOverflowModes overflowMode,
            int pageToDisplay,
            float characterSpacing,
            float wordSpacing,
            float lineSpacing,
            bool enableKerning,
            int fittedCharCount,
            int pageCount,
            TMP_TextInfo textInfo,
            float unitScale = 1f)
        {
            textInfo.textComponent = owner;
            textInfo.Clear();
            textInfo.pageCount = pageCount;
            textInfo.lineCount = m_LineCount;

            if (textInfo.characterInfo == null || textInfo.characterInfo.Length < fittedCharCount)
                TMP_TextInfo.Resize(ref textInfo.characterInfo, Mathf.Max(8, fittedCharCount));
            if (textInfo.lineInfo == null || textInfo.lineInfo.Length < m_LineCount)
                TMP_TextInfo.Resize(ref textInfo.lineInfo, Mathf.Max(2, m_LineCount));
            if (textInfo.pageInfo == null || textInfo.pageInfo.Length < pageCount)
                TMP_TextInfo.Resize(ref textInfo.pageInfo, Mathf.Max(4, pageCount));
            if (textInfo.linkInfo == null || textInfo.linkInfo.Length < m_LinkCount)
                TMP_TextInfo.Resize(ref textInfo.linkInfo, Mathf.Max(1, m_LinkCount));

            // Copy links
            textInfo.linkCount = m_LinkCount;
            for (int li = 0; li < m_LinkCount; li++)
            {
                textInfo.linkInfo[li].textComponent = owner;
                textInfo.linkInfo[li].linkIdFirstCharacterIndex = m_Links[li].IdStart;
                textInfo.linkInfo[li].linkIdLength = m_Links[li].IdLen;
                textInfo.linkInfo[li].linkTextfirstCharacterIndex = m_Links[li].FirstChar;
                textInfo.linkInfo[li].linkTextLength = m_Links[li].CharLen;
                textInfo.linkInfo[li].SetLinkID(CharBuffer, m_Links[li].IdStart, m_Links[li].IdLen);
            }

            // Discover active material slots (0 = primary font/atlas 0; 1..N = multi-atlas/fallback/weight-table/sprite slots)
            m_MatCount = 1;
            m_MatFonts[0] = font;
            m_MatSpriteAssets[0] = null;
            m_MatMaterials[0] = material ?? (font != null ? font.material : null);
            m_MatAtlasIndices[0] = 0;
            m_MatQuadCounts[0] = 0;

            for (int idx = 0; idx < fittedCharCount; idx++)
            {
                if (m_Parsed[idx].IsSprite && m_Parsed[idx].SpriteAsset != null)
                {
                    m_Parsed[idx].MaterialIndex = FindOrAddSpriteMaterialSlot(m_Parsed[idx].SpriteAsset);
                    continue;
                }
                if (m_Parsed[idx].IsLineBreak || m_Parsed[idx].IsPageBreak || m_Parsed[idx].IsWhitespace || m_Parsed[idx].FontChar == null)
                {
                    m_Parsed[idx].MaterialIndex = 0;
                    continue;
                }
                var gFont = GetGlyphFont(m_Parsed[idx], font);
                int gAtlasIdx = GetGlyphAtlasIndex(m_Parsed[idx], gFont);
                m_Parsed[idx].MaterialIndex = FindOrAddMaterialSlot(gFont, gAtlasIdx, font, m_MatMaterials[0]);
            }

            int targetPage = Mathf.Clamp(pageToDisplay - 1, 0, Math.Max(0, pageCount - 1));
            for (int l = 0; l < m_LineCount; l++)
            {
                if (overflowMode == TextOverflowModes.Page && m_Lines[l].PageIndex != targetPage)
                    continue;
                int s = m_Lines[l].StartIndex;
                int e = Math.Min(m_Lines[l].EndIndex, fittedCharCount - 1);
                for (int idx = s; idx <= e; idx++)
                {
                    if (!m_Parsed[idx].IsWhitespace)
                        m_MatQuadCounts[m_Parsed[idx].MaterialIndex]++;
                }
            }

            owner.SyncSubMeshes(m_MatCount, m_MatFonts, m_MatSpriteAssets, m_MatMaterials, m_MatAtlasIndices);

            if (textInfo.meshInfo == null || textInfo.meshInfo.Length < m_MatCount)
                Array.Resize(ref textInfo.meshInfo, Math.Max(1, m_MatCount));
            textInfo.materialCount = m_MatCount;

            for (int m = 0; m < m_MatCount; m++)
            {
                Mesh slotMesh = m == 0 ? mesh : owner.GetSubMesh(m);
                int reqQuads = m_MatQuadCounts[m];
                if (textInfo.meshInfo[m].mesh != slotMesh || textInfo.meshInfo[m].vertices == null)
                    textInfo.meshInfo[m] = new TMP_MeshInfo(slotMesh, Mathf.Max(m == 0 ? 8 : 4, reqQuads));
                else if (textInfo.meshInfo[m].vertices.Length < reqQuads * 4)
                    textInfo.meshInfo[m].ResizeMeshInfo(Mathf.NextPowerOfTwo(Mathf.Max(8, reqQuads)));

                textInfo.meshInfo[m].material = m_MatMaterials[m];
                textInfo.meshInfo[m].vertexCount = 0;

                TMP_SpriteAsset slotSprite = m_MatSpriteAssets[m];
                if (slotSprite != null)
                {
                    Texture sheet = slotSprite.spriteSheet
                        ?? (m_MatMaterials[m] != null && m_MatMaterials[m].HasProperty(ShaderUtilities.ID_MainTex)
                            ? m_MatMaterials[m].GetTexture(ShaderUtilities.ID_MainTex)
                            : null);
                    m_MatAtlasW[m] = sheet != null && sheet.width > 0 ? sheet.width : 1f;
                    m_MatAtlasH[m] = sheet != null && sheet.height > 0 ? sheet.height : 1f;
                    m_MatMaxAtlasPad[m] = 0f;
                    m_MatQuadPad[m] = 0f;
                    m_MatNormalPad[m] = 0f;
                    m_MatBoldPad[m] = 0f;
                    continue;
                }

                TMP_FontAsset slotFont = m_MatFonts[m] ?? font;
                Material slotMat = m_MatMaterials[m];
                int slotAtlasIdx = m_MatAtlasIndices[m];
                Texture slotAtlasTex = (slotFont != null ? (Texture)slotFont.GetAtlasTexture(slotAtlasIdx) : null)
                    ?? (slotMat != null && slotMat.HasProperty(ShaderUtilities.ID_MainTex)
                        ? slotMat.GetTexture(ShaderUtilities.ID_MainTex)
                        : null);
                m_MatAtlasW[m] = (slotFont != null && slotFont.atlasWidth > 0)
                    ? slotFont.atlasWidth
                    : (slotAtlasTex != null && slotAtlasTex.width > 0 ? slotAtlasTex.width : 512f);
                m_MatAtlasH[m] = (slotFont != null && slotFont.atlasHeight > 0)
                    ? slotFont.atlasHeight
                    : (slotAtlasTex != null && slotAtlasTex.height > 0 ? slotAtlasTex.height : 512f);
                float slotNormPad = 0f;
                float slotBoldPad = 0f;
                if (slotMat != null && slotMat.HasProperty(ShaderUtilities.ID_GradientScale))
                {
                    // uGUI 2.0 ShaderUtilities.GetPadding includes the 1.25 texel sampling border
                    // plus active outline/glow/underlay extents and updates _ScaleRatioA/B/C.
                    float gradScale = Mathf.Max(0f, slotMat.GetFloat(ShaderUtilities.ID_GradientScale));
                    m_MatMaxAtlasPad[m] = gradScale;
                    bool ratiosOff;
                    if (!ReferenceEquals(m_MatRatiosCacheMat[m], slotMat))
                    {
                        ratiosOff = ShaderUtilities.HasRatiosOff(slotMat);
                        m_MatRatiosCacheMat[m] = slotMat;
                        m_MatRatiosCacheOff[m] = ratiosOff;
                    }
                    else
                    {
                        ratiosOff = m_MatRatiosCacheOff[m] || slotMat.IsKeywordEnabled(ShaderUtilities.Keyword_Ratios);
                    }
                    m_MatQuadPad[m] = Mathf.Min(gradScale, ShaderUtilities.GetPaddingCore(slotMat, owner.extraPadding, ratiosOff));

                    float scaleRatioA = slotMat.HasProperty(ShaderUtilities.ID_ScaleRatio_A)
                        ? slotMat.GetFloat(ShaderUtilities.ID_ScaleRatio_A)
                        : 1f;
                    float matWeightNormal = slotMat.HasProperty(ShaderUtilities.ID_WeightNormal)
                        ? slotMat.GetFloat(ShaderUtilities.ID_WeightNormal)
                        : (slotFont != null ? slotFont.normalStyle : 0f);
                    float matWeightBold = slotMat.HasProperty(ShaderUtilities.ID_WeightBold)
                        ? slotMat.GetFloat(ShaderUtilities.ID_WeightBold)
                        : (slotFont != null ? slotFont.boldStyle : 0.75f);
                    slotNormPad = Mathf.Max(0f, matWeightNormal * 0.25f * scaleRatioA * gradScale);
                    slotBoldPad = Mathf.Max(0f, matWeightBold * 0.25f * scaleRatioA * gradScale);
                }
                else
                {
                    float atlasPad = slotFont != null ? Mathf.Max(0f, slotFont.atlasPadding) : 4f;
                    m_MatMaxAtlasPad[m] = atlasPad;
                    m_MatQuadPad[m] = Mathf.Min(1f, atlasPad);
                }
                m_MatNormalPad[m] = slotNormPad;
                m_MatBoldPad[m] = slotBoldPad;
            }

            // Clear any previously used extra meshInfo slots no longer active
            for (int m = m_MatCount; m < textInfo.meshInfo.Length; m++)
            {
                textInfo.meshInfo[m].vertexCount = 0;
                textInfo.meshInfo[m].ClearUnusedVertices();
                if (textInfo.meshInfo[m].mesh != null && textInfo.meshInfo[m].vertices != null)
                {
                    textInfo.meshInfo[m].mesh.vertices = textInfo.meshInfo[m].vertices;
                    textInfo.meshInfo[m].mesh.RecalculateBounds();
                }
            }

            float innerLeft = rect.xMin + margin.x;
            float innerRight = rect.xMax - margin.z;
            float innerTop = rect.yMax - margin.y;
            float innerBottom = rect.yMin + margin.w;
            float innerWidth = Mathf.Max(0f, innerRight - innerLeft);
            float innerMidX = (innerLeft + innerRight) * 0.5f;
            float innerMidY = (innerTop + innerBottom) * 0.5f;
            float rectMidY = (rect.yMin + rect.yMax) * 0.5f;

            float effectiveFontSize = fontSize * unitScale;
            float pointSize = (font != null && font.faceInfo.pointSize > 0) ? font.faceInfo.pointSize : 36f;
            float faceScale = (font != null && font.faceInfo.scale > 0f) ? font.faceInfo.scale : 1f;
            float baseScale = (effectiveFontSize / pointSize) * faceScale;
            float fallbackAdv = pointSize * 0.55f;

            int firstVis = Math.Max(0, owner.firstVisibleCharacter);
            int maxVisChars = owner.maxVisibleCharacters;
            int maxVisLines = owner.maxVisibleLines;
            int maxVisWords = owner.maxVisibleWords;

            // Compute vertical alignment anchor offset (added to each line's relative BaselineY).
            // Each line's relative BaselineY places the first line's Ascender at 0 (BaselineY = -Ascender).
            int firstActiveLine = -1;
            int lastActiveLine = -1;
            for (int l = 0; l < m_LineCount; l++)
            {
                bool active = (l < maxVisLines) && ((overflowMode != TextOverflowModes.Page) || (m_Lines[l].PageIndex == targetPage));
                if (!active) continue;
                if (firstActiveLine < 0) firstActiveLine = l;
                lastActiveLine = l;
            }
            if (firstActiveLine < 0 && m_LineCount > 0)
            {
                if (overflowMode == TextOverflowModes.Page)
                {
                    for (int l = 0; l < m_LineCount; l++)
                    {
                        if (m_Lines[l].PageIndex != targetPage) continue;
                        if (firstActiveLine < 0) firstActiveLine = l;
                        lastActiveLine = l;
                    }
                }
                if (firstActiveLine < 0)
                {
                    firstActiveLine = 0;
                    lastActiveLine = m_LineCount - 1;
                }
            }

            int vAlign = (int)alignment & 0xFF00;
            float blockOffsetY = innerTop;
            if (firstActiveLine >= 0)
            {
                ref readonly var firstLine = ref m_Lines[firstActiveLine];
                ref readonly var lastLine = ref m_Lines[lastActiveLine];
                float firstTopRel = firstLine.BaselineY + firstLine.Ascender;
                float lastBottomRel = lastLine.BaselineY + lastLine.Descender;

                if (vAlign == (int)VerticalAlignmentOptions.Top)
                {
                    blockOffsetY = innerTop - firstTopRel;
                }
                else if (vAlign == (int)VerticalAlignmentOptions.Middle)
                {
                    blockOffsetY = innerMidY - (firstTopRel + lastBottomRel) * 0.5f;
                }
                else if (vAlign == (int)VerticalAlignmentOptions.Bottom)
                {
                    blockOffsetY = innerBottom - lastBottomRel;
                }
                else if (vAlign == (int)VerticalAlignmentOptions.Baseline)
                {
                    // Observed Unity 6000.0.71f1 contract: Baseline anchors line 0's baseline to rectMidY,
                    // independent of vertical margins and line count.
                    blockOffsetY = rectMidY - firstLine.BaselineY;
                }
                else if (vAlign == (int)VerticalAlignmentOptions.Capline)
                {
                    // Observed Unity 6000.0.71f1 contract (verified across symmetric & asymmetric margins):
                    // Capline anchors line 0's cap midpoint to rectMidY + (margin.y + margin.w) * 0.5f,
                    // independent of line count.
                    blockOffsetY = rectMidY + (margin.y + margin.w) * 0.5f - firstLine.CapHeight * 0.5f - firstLine.BaselineY;
                }
                else if (vAlign == (int)VerticalAlignmentOptions.Geometry)
                {
                    float minRelY = float.MaxValue;
                    float maxRelY = float.MinValue;
                    for (int l = firstActiveLine; l <= lastActiveLine; l++)
                    {
                        ref readonly var gl = ref m_Lines[l];
                        if (overflowMode == TextOverflowModes.Page && gl.PageIndex != targetPage)
                            continue;
                        int gs = gl.StartIndex;
                        int ge = Math.Min(gl.EndIndex, fittedCharCount - 1);
                        float pendingGeoYPlace = 0f;
                        for (int idx = gs; idx <= ge; idx++)
                        {
                            ref readonly var pg = ref m_Parsed[idx];
                            float yPlace = pendingGeoYPlace;
                            pendingGeoYPlace = 0f;
                            if (enableKerning && idx + 1 <= ge && TryLookupPairAdjustment(font, pg, m_Parsed[idx + 1], out var geoPair))
                            {
                                float curScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * (pg.FontChar != null ? pg.FontChar.scale : 1f);
                                float nextScale = GetGlyphBaseScale(m_Parsed[idx + 1], font, effectiveFontSize, baseScale) * m_Parsed[idx + 1].SizeScale * (m_Parsed[idx + 1].FontChar != null ? m_Parsed[idx + 1].FontChar.scale : 1f);
                                yPlace += geoPair.firstAdjustmentRecord.glyphValueRecord.yPlacement * curScale;
                                pendingGeoYPlace = geoPair.secondAdjustmentRecord.glyphValueRecord.yPlacement * nextScale;
                            }
                            if (pg.IsWhitespace) continue;
                            float gTop;
                            float gBot;
                            if (pg.IsSprite && pg.SpriteChar != null && pg.SpriteChar.glyph != null)
                            {
                                var sm = pg.SpriteChar.glyph.metrics;
                                float spScale = GetSpriteScale(pg, font, baseScale);
                                gTop = gl.BaselineY + sm.horizontalBearingY * spScale + yPlace + pg.VOffset * effectiveFontSize;
                                gBot = gTop - sm.height * spScale;
                            }
                            else if (pg.FontChar != null && pg.FontChar.glyph != null)
                            {
                                var gm = pg.FontChar.glyph.metrics;
                                float s2 = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * pg.FontChar.scale;
                                int gMat = pg.MaterialIndex;
                                float gMaxPad = m_MatMaxAtlasPad[gMat];
                                float gQuadPad = m_MatQuadPad[gMat];
                                float stylePad = IsSyntheticBold(pg) ? m_MatBoldPad[gMat] : m_MatNormalPad[gMat];
                                float totalPad = gMaxPad > 0f ? Mathf.Min(gMaxPad, gQuadPad + stylePad) : 0f;
                                float gPadY = Mathf.Max(0f, totalPad - stylePad);
                                gTop = gl.BaselineY + (gm.horizontalBearingY + gPadY) * s2 + yPlace + pg.VOffset * effectiveFontSize;
                                gBot = gTop - (gm.height + gPadY * 2f) * s2;
                            }
                            else
                            {
                                gTop = gl.BaselineY + gl.Ascender + yPlace;
                                gBot = gl.BaselineY + gl.Descender + yPlace;
                            }
                            if (gBot < minRelY) minRelY = gBot;
                            if (gTop > maxRelY) maxRelY = gTop;
                        }
                    }
                    blockOffsetY = (minRelY <= maxRelY)
                        ? innerMidY - (minRelY + maxRelY) * 0.5f
                        : innerMidY - (firstTopRel + lastBottomRel) * 0.5f;
                }
                else
                {
                    blockOffsetY = innerTop - firstTopRel;
                }
            }

            int hAlign = (int)alignment & 0x00FF;
            int charOut = 0;
            int wordCount = 0;
            bool inWord = false;
            int wordStart = 0;

            bool useGradient = owner.enableVertexGradient;
            VertexGradient grad = owner.colorGradient;
            if (useGradient && owner.colorGradientPreset != null)
            {
                var p = owner.colorGradientPreset;
                grad = new VertexGradient(p.topLeft, p.topRight, p.bottomLeft, p.bottomRight);
            }

            for (int p = 0; p < pageCount && p < textInfo.pageInfo.Length; p++)
            {
                textInfo.pageInfo[p] = new TMP_PageInfo
                {
                    firstCharacterIndex = -1,
                    lastCharacterIndex = -1,
                    ascender = float.MinValue,
                    descender = float.MaxValue,
                    baseLine = 0f
                };
            }

            float boundsMinX = float.MaxValue;
            float boundsMinY = float.MaxValue;
            float boundsMaxX = float.MinValue;
            float boundsMaxY = float.MinValue;

            for (int l = 0; l < m_LineCount; l++)
            {
                ref readonly var line = ref m_Lines[l];
                bool drawLine = (l < maxVisLines) && ((overflowMode != TextOverflowModes.Page) || (line.PageIndex == targetPage));

                int s = line.StartIndex;
                int e = Math.Min(line.EndIndex, fittedCharCount - 1);

                float lineStartX = innerLeft;
                if (hAlign == (int)HorizontalAlignmentOptions.Center)
                {
                    lineStartX = innerLeft + (innerWidth - line.Width) * 0.5f;
                }
                else if (hAlign == (int)HorizontalAlignmentOptions.Geometry)
                {
                    float relCursorX = 0f;
                    float minRelX = float.MaxValue;
                    float maxRelX = float.MinValue;
                    float geoPendingXPlace = 0f;
                    float geoPendingXAdv = 0f;
                    for (int idx = s; idx <= e; idx++)
                    {
                        ref readonly var pg = ref m_Parsed[idx];
                        float xPlace = geoPendingXPlace;
                        float xAdvAdj = geoPendingXAdv;
                        geoPendingXPlace = 0f;
                        geoPendingXAdv = 0f;
                        if (enableKerning && idx + 1 <= e && TryLookupPairAdjustment(font, pg, m_Parsed[idx + 1], out var hPair))
                        {
                            float curScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * (pg.FontChar != null ? pg.FontChar.scale : 1f);
                            float nextScale = GetGlyphBaseScale(m_Parsed[idx + 1], font, effectiveFontSize, baseScale) * m_Parsed[idx + 1].SizeScale * (m_Parsed[idx + 1].FontChar != null ? m_Parsed[idx + 1].FontChar.scale : 1f);
                            var fv = hPair.firstAdjustmentRecord.glyphValueRecord;
                            var sv = hPair.secondAdjustmentRecord.glyphValueRecord;
                            xPlace += fv.xPlacement * curScale;
                            xAdvAdj += fv.xAdvance * curScale;
                            geoPendingXPlace = sv.xPlacement * nextScale;
                            geoPendingXAdv = sv.xAdvance * nextScale;
                        }
                        float adv = GetCharAdvance(pg, font, effectiveFontSize, baseScale, characterSpacing, wordSpacing, fallbackAdv) + xAdvAdj;
                        if (!pg.IsWhitespace)
                        {
                            float glyphOrigX = relCursorX + xPlace;
                            float gx0 = glyphOrigX;
                            float gx1 = glyphOrigX + adv;
                            if (pg.IsSprite && pg.SpriteChar != null && pg.SpriteChar.glyph != null)
                            {
                                var sm = pg.SpriteChar.glyph.metrics;
                                float spScale = GetSpriteScale(pg, font, baseScale);
                                gx0 = glyphOrigX + sm.horizontalBearingX * spScale;
                                gx1 = gx0 + sm.width * spScale;
                            }
                            else if (pg.FontChar != null && pg.FontChar.glyph != null)
                            {
                                var gm = pg.FontChar.glyph.metrics;
                                float s2 = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * pg.FontChar.scale;
                                int gMat = pg.MaterialIndex;
                                float gMaxPad = m_MatMaxAtlasPad[gMat];
                                float gQuadPad = m_MatQuadPad[gMat];
                                float stylePad = IsSyntheticBold(pg) ? m_MatBoldPad[gMat] : m_MatNormalPad[gMat];
                                float padX = gMaxPad > 0f ? Mathf.Min(gMaxPad, gQuadPad + stylePad) : 0f;
                                gx0 = glyphOrigX + (gm.horizontalBearingX - padX) * s2;
                                gx1 = gx0 + (gm.width + padX * 2f) * s2;
                            }
                            if (gx0 < minRelX) minRelX = gx0;
                            if (gx1 > maxRelX) maxRelX = gx1;
                        }
                        relCursorX += adv;
                    }
                    lineStartX = (minRelX <= maxRelX)
                        ? innerMidX - (minRelX + maxRelX) * 0.5f
                        : innerLeft + (innerWidth - line.Width) * 0.5f;
                }
                else if (hAlign == (int)HorizontalAlignmentOptions.Right)
                {
                    lineStartX = innerRight - line.Width;
                }

                float baselineY = blockOffsetY + line.BaselineY;
                // Finish advances and quad edges in line space before translating them.
                // Including the rect origin in the running sum changes fractional advances.
                float cursorX = 0f;

                int lineFirstChar = charOut;
                int lineFirstVisChar = -1;
                int lineLastVisChar = -1;
                int lineVisCharCount = 0;
                float lineMinX = float.MaxValue;
                float lineMaxX = float.MinValue;

                float pendingSecondXPlace = 0f;
                float pendingSecondYPlace = 0f;
                float pendingSecondXAdv = 0f;

                for (int idx = s; idx <= e; idx++)
                {
                    ref readonly var pg = ref m_Parsed[idx];
                    float xPlace = pendingSecondXPlace;
                    float yPlace = pendingSecondYPlace;
                    float xAdvAdj = pendingSecondXAdv;
                    pendingSecondXPlace = 0f;
                    pendingSecondYPlace = 0f;
                    pendingSecondXAdv = 0f;

                    if (enableKerning && idx + 1 <= e && TryLookupPairAdjustment(font, pg, m_Parsed[idx + 1], out var pairRec))
                    {
                        float curScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale) * pg.SizeScale * (pg.FontChar != null ? pg.FontChar.scale : 1f);
                        float nextScale = GetGlyphBaseScale(m_Parsed[idx + 1], font, effectiveFontSize, baseScale) * m_Parsed[idx + 1].SizeScale * (m_Parsed[idx + 1].FontChar != null ? m_Parsed[idx + 1].FontChar.scale : 1f);
                        var fv = pairRec.firstAdjustmentRecord.glyphValueRecord;
                        var sv = pairRec.secondAdjustmentRecord.glyphValueRecord;
                        xPlace += fv.xPlacement * curScale;
                        yPlace += fv.yPlacement * curScale;
                        xAdvAdj += fv.xAdvance * curScale;
                        pendingSecondXPlace = sv.xPlacement * nextScale;
                        pendingSecondYPlace = sv.yPlacement * nextScale;
                        pendingSecondXAdv = sv.xAdvance * nextScale;
                    }

                    float adv = GetCharAdvance(pg, font, effectiveFontSize, baseScale, characterSpacing, wordSpacing, fallbackAdv) + xAdvAdj;

                    // Word tracking
                    bool isWordChar = char.IsLetterOrDigit(pg.Character) || pg.Character == '_' || pg.Character == '\'';
                    if (isWordChar)
                    {
                        if (!inWord) { inWord = true; wordStart = charOut; }
                    }
                    else if (inWord)
                    {
                        AddWordInfo(owner, textInfo, ref wordCount, wordStart, charOut - 1);
                        inWord = false;
                    }

                    bool withinVisWindow = charOut >= firstVis && charOut < maxVisChars && wordCount < maxVisWords;
                    bool visible = drawLine && withinVisWindow && !pg.IsWhitespace;

                    int matIdx = pg.MaterialIndex;
                    float glyphBaseScale = GetGlyphBaseScale(pg, font, effectiveFontSize, baseScale);
                    float scale = glyphBaseScale * pg.SizeScale;
                    float glyphOriginX = cursorX + xPlace;
                    float x0 = glyphOriginX;
                    float x1 = glyphOriginX + adv;
                    float y0 = baselineY + line.Descender + yPlace;
                    float y1 = baselineY + line.Ascender + yPlace;

                    bool isSynthBold = !pg.IsSprite && IsSyntheticBold(pg);
                    float uvX0 = 0f, uvY0 = 0f, uvX1 = 1f, uvY1 = 1f;
                    if (pg.IsSprite && pg.SpriteChar != null && pg.SpriteChar.glyph != null)
                    {
                        var sm = pg.SpriteChar.glyph.metrics;
                        var sr = pg.SpriteChar.glyph.glyphRect;
                        scale = GetSpriteScale(pg, font, baseScale);
                        x0 = glyphOriginX + sm.horizontalBearingX * scale;
                        x1 = x0 + sm.width * scale;
                        float top = sm.horizontalBearingY * scale + yPlace + pg.VOffset * effectiveFontSize;
                        y0 = (top - sm.height * scale) + baselineY;
                        y1 = top + baselineY;

                        float sheetW = m_MatAtlasW[matIdx];
                        float sheetH = m_MatAtlasH[matIdx];
                        uvX0 = sr.x / sheetW;
                        uvY0 = sr.y / sheetH;
                        uvX1 = (sr.x + sr.width) / sheetW;
                        uvY1 = (sr.y + sr.height) / sheetH;
                    }
                    else if (pg.FontChar != null && pg.FontChar.glyph != null)
                    {
                        var gm = pg.FontChar.glyph.metrics;
                        var gr = pg.FontChar.glyph.glyphRect;
                        float s2 = scale * pg.FontChar.scale;
                        float slotMaxPad = m_MatMaxAtlasPad[matIdx];
                        float slotQuadPad = m_MatQuadPad[matIdx];
                        float stylePad = isSynthBold ? m_MatBoldPad[matIdx] : m_MatNormalPad[matIdx];
                        float totalPad = slotMaxPad > 0f ? Mathf.Min(slotMaxPad, slotQuadPad + stylePad) : 0f;
                        float padX = totalPad;
                        float padY = Mathf.Max(0f, totalPad - stylePad);
                        float uvPadY = totalPad;

                        x0 = glyphOriginX + (gm.horizontalBearingX - padX) * s2;
                        x1 = x0 + (gm.width + padX * 2f) * s2;
                        float top = (gm.horizontalBearingY + padY) * s2 + yPlace + pg.VOffset * effectiveFontSize;
                        y0 = (top - (gm.height + padY * 2f) * s2) + baselineY;
                        y1 = top + baselineY;

                        float gAtlasW = m_MatAtlasW[matIdx];
                        float gAtlasH = m_MatAtlasH[matIdx];
                        uvX0 = (gr.x - padX) / gAtlasW;
                        uvY0 = (gr.y - uvPadY) / gAtlasH;
                        uvX1 = (gr.x + gr.width + padX) / gAtlasW;
                        uvY1 = (gr.y + gr.height + uvPadY) / gAtlasH;
                    }

                    x0 += lineStartX;
                    x1 += lineStartX;
                    ref var ci = ref textInfo.characterInfo[charOut];
                    ci.character = pg.Character;
                    ci.index = pg.SourceIndex;
                    ci.stringLength = 1;
                    ci.elementType = pg.IsSprite ? TMP_TextElementType.Sprite : TMP_TextElementType.Character;
                    ci.textElement = pg.IsSprite ? (TMP_TextElement)pg.SpriteChar : pg.FontChar;
                    ci.fontAsset = m_MatFonts[matIdx] ?? font;
                    ci.material = m_MatMaterials[matIdx];
                    ci.materialReferenceIndex = matIdx;
                    ci.isVisible = visible;
                    ci.pointSize = fontSize * pg.SizeScale;
                    ci.scale = scale;
                    ci.lineNumber = l;
                    ci.pageNumber = line.PageIndex;
                    ci.origin = glyphOriginX + lineStartX;
                    ci.xAdvance = (cursorX + adv) + lineStartX;
                    ci.ascender = baselineY + line.Ascender;
                    ci.descender = baselineY + line.Descender;
                    ci.baseLine = baselineY;
                    ci.topLeft = new Vector3(x0, y1, 0f);
                    ci.bottomLeft = new Vector3(x0, y0, 0f);
                    ci.topRight = new Vector3(x1, y1, 0f);
                    ci.bottomRight = new Vector3(x1, y0, 0f);
                    ci.color = pg.Color;
                    ci.style = pg.Style;

                    if (visible)
                    {
                        ref var mi = ref textInfo.meshInfo[matIdx];
                        float uvScale;
                        if (pg.IsSprite)
                        {
                            uvScale = 1f;
                        }
                        else
                        {
                            float charScale = pg.FontChar != null ? pg.FontChar.scale : 1f;
                            float sdfScale = scale * charScale * lossyScaleY;
                            uvScale = isSynthBold ? -sdfScale : sdfScale;
                        }

                        int vIdx = mi.vertexCount;
                        ci.vertexIndex = vIdx;
                        mi.vertices[vIdx] = ci.bottomLeft;
                        mi.vertices[vIdx + 1] = ci.topLeft;
                        mi.vertices[vIdx + 2] = ci.topRight;
                        mi.vertices[vIdx + 3] = ci.bottomRight;

                        mi.uvs0[vIdx] = new Vector4(uvX0, uvY0, 0f, uvScale);
                        mi.uvs0[vIdx + 1] = new Vector4(uvX0, uvY1, 0f, uvScale);
                        mi.uvs0[vIdx + 2] = new Vector4(uvX1, uvY1, 0f, uvScale);
                        mi.uvs0[vIdx + 3] = new Vector4(uvX1, uvY0, 0f, uvScale);

                        // Mirror signed SDF scale into uv2.y (TEXCOORD1.y) for TMP 3.x Mobile/Desktop SDF shaders,
                        // with packed normalized per-glyph face UVs in uv2.x.
                        if (mi.uvs2 != null && vIdx + 3 < mi.uvs2.Length)
                        {
                            mi.uvs2[vIdx] = new Vector2(PackFaceUV(0f, 0f), uvScale);
                            mi.uvs2[vIdx + 1] = new Vector2(PackFaceUV(0f, 1f), uvScale);
                            mi.uvs2[vIdx + 2] = new Vector2(PackFaceUV(1f, 1f), uvScale);
                            mi.uvs2[vIdx + 3] = new Vector2(PackFaceUV(1f, 0f), uvScale);
                        }

                        if (useGradient && (!pg.IsSprite || pg.SpriteTint))
                        {
                            mi.colors32[vIdx] = MultiplyColor32(pg.Color, grad.bottomLeft);
                            mi.colors32[vIdx + 1] = MultiplyColor32(pg.Color, grad.topLeft);
                            mi.colors32[vIdx + 2] = MultiplyColor32(pg.Color, grad.topRight);
                            mi.colors32[vIdx + 3] = MultiplyColor32(pg.Color, grad.bottomRight);
                        }
                        else
                        {
                            mi.colors32[vIdx] = pg.Color;
                            mi.colors32[vIdx + 1] = pg.Color;
                            mi.colors32[vIdx + 2] = pg.Color;
                            mi.colors32[vIdx + 3] = pg.Color;
                        }

                        mi.vertexCount += 4;
                        if (lineFirstVisChar < 0) lineFirstVisChar = charOut;
                        lineLastVisChar = charOut;
                        lineVisCharCount++;
                        if (x0 < lineMinX) lineMinX = x0;
                        if (x1 > lineMaxX) lineMaxX = x1;
                        if (ci.origin < boundsMinX) boundsMinX = ci.origin;
                        if (ci.xAdvance > boundsMaxX) boundsMaxX = ci.xAdvance;
                        if (ci.descender < boundsMinY) boundsMinY = ci.descender;
                        if (ci.ascender > boundsMaxY) boundsMaxY = ci.ascender;
                    }
                    else
                    {
                        textInfo.spaceCount++;
                    }

                    cursorX += adv;
                    charOut++;
                }

                if (inWord)
                {
                    AddWordInfo(owner, textInfo, ref wordCount, wordStart, charOut - 1);
                    inWord = false;
                }

                if (line.PageIndex >= 0 && line.PageIndex < textInfo.pageInfo.Length)
                {
                    ref var pi = ref textInfo.pageInfo[line.PageIndex];
                    if (pi.firstCharacterIndex < 0) pi.firstCharacterIndex = lineFirstChar;
                    pi.lastCharacterIndex = Math.Max(lineFirstChar, charOut - 1);
                    if (baselineY + line.Ascender > pi.ascender) pi.ascender = baselineY + line.Ascender;
                    if (baselineY + line.Descender < pi.descender) pi.descender = baselineY + line.Descender;
                    pi.baseLine = baselineY;
                }

                textInfo.lineInfo[l] = new TMP_LineInfo
                {
                    characterCount = charOut - lineFirstChar,
                    visibleCharacterCount = lineVisCharCount,
                    firstCharacterIndex = lineFirstChar,
                    firstVisibleCharacterIndex = lineFirstVisChar >= 0 ? lineFirstVisChar : lineFirstChar,
                    lastCharacterIndex = Math.Max(lineFirstChar, charOut - 1),
                    lastVisibleCharacterIndex = lineLastVisChar >= 0 ? lineLastVisChar : Math.Max(lineFirstChar, charOut - 1),
                    length = line.Width,
                    width = line.Width,
                    lineHeight = line.Ascender - line.Descender,
                    ascender = baselineY + line.Ascender,
                    descender = baselineY + line.Descender,
                    baseline = baselineY,
                    lineExtents = lineVisCharCount > 0
                        ? new Extents(new Vector2(lineMinX, baselineY + line.Descender), new Vector2(lineMaxX, baselineY + line.Ascender))
                        : new Extents(new Vector2(lineStartX, baselineY + line.Descender), new Vector2(lineStartX + line.Width, baselineY + line.Ascender)),
                    alignment = (HorizontalAlignmentOptions)hAlign
                };
            }

            textInfo.characterCount = charOut;
            textInfo.wordCount = wordCount;

            if (boundsMinX <= boundsMaxX && boundsMinY <= boundsMaxY)
            {
                Vector3 minV = new Vector3(boundsMinX, boundsMinY, 0f);
                Vector3 maxV = new Vector3(boundsMaxX, boundsMaxY, 0f);
                ComputedTextBounds = new Bounds((minV + maxV) * 0.5f, maxV - minV);
                HasComputedBounds = true;
            }
            else
            {
                ComputedTextBounds = default;
                HasComputedBounds = false;
            }

            for (int m = 0; m < m_MatCount; m++)
            {
                ref var slotMi = ref textInfo.meshInfo[m];
                slotMi.ClearUnusedVertices();
                Mesh slotMesh = slotMi.mesh;
                if (slotMesh != null)
                {
                    slotMesh.vertices = slotMi.vertices;
                    slotMesh.SetUVs(0, slotMi.uvs0);
                    if (slotMi.uvs2 != null)
                        slotMesh.uv2 = slotMi.uvs2;
                    slotMesh.colors32 = slotMi.colors32;
                    slotMesh.RecalculateBounds();
                }
            }
        }

        private static Color32 MultiplyColor32(Color32 a, Color b)
        {
            Color32 bc = b;
            return new Color32(
                (byte)((a.r * bc.r) / 255),
                (byte)((a.g * bc.g) / 255),
                (byte)((a.b * bc.b) / 255),
                (byte)((a.a * bc.a) / 255));
        }

        private static void AddWordInfo(TMP_Text owner, TMP_TextInfo textInfo, ref int wordCount, int first, int last)
        {
            if (textInfo.wordInfo == null || wordCount >= textInfo.wordInfo.Length)
                TMP_TextInfo.Resize(ref textInfo.wordInfo, Math.Max(16, wordCount + 1));
            textInfo.wordInfo[wordCount++] = new TMP_WordInfo
            {
                textComponent = owner,
                firstCharacterIndex = first,
                lastCharacterIndex = last,
                characterCount = last - first + 1
            };
        }
    }
}
