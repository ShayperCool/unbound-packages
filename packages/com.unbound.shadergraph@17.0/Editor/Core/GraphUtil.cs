using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Graphing;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    public static class GraphUtil
    {
        public static void CreateNewGraph()
        {
            CreateNewGraphWithOutputs(Array.Empty<Target>(), Array.Empty<BlockFieldDescriptor>());
        }

        public static void CreateNewGraphWithOutputs(Target[] targets, BlockFieldDescriptor[] blockDescriptors)
        {
            var graph = new GraphData();
            if (targets != null)
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i] != null)
                        graph.SetTargetActive(targets[i], true);
                }
            }
        }

        public static List<NodeType> FindDownStreamNodesOfType<NodeType>(AbstractMaterialNode node) where NodeType : AbstractMaterialNode
        {
            var result = new List<NodeType>();
            if (node == null)
                return result;
            if (node is NodeType typed)
                result.Add(typed);
            return result;
        }

        public static Dictionary<SerializationHelper.TypeSerializationInfo, SerializationHelper.TypeSerializationInfo> GetLegacyTypeRemapping()
        {
            return new Dictionary<SerializationHelper.TypeSerializationInfo, SerializationHelper.TypeSerializationInfo>();
        }

        public static bool IsShaderGraphAsset(this Shader shader)
        {
            if (shader == null)
                return false;

            if (TryGetMetadataOfType<ShaderGraphMetadata>(shader, out _))
                return true;

            string path = AssetDatabase.GetAssetPath(shader);
            return !string.IsNullOrEmpty(path) && path.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase);
        }

        [Obsolete("Use IsShaderGraphAsset instead", false)]
        public static bool IsShaderGraph(this Shader shader)
        {
            return IsShaderGraphAsset(shader);
        }

        public static bool IsShaderGraph(this Material material)
        {
            // Matches Unity 6000.0.71f1 contract: dereferencing null material throws NullReferenceException.
            Shader shader = material.shader;
            return IsShaderGraphAsset(shader);
        }

        public static bool TryGetMetadataOfType<T>(this Shader shader, out T obj) where T : ScriptableObject
        {
            obj = null;
            if (shader == null)
                return false;

            string path = AssetDatabase.GetAssetPath(shader);
            if (string.IsNullOrEmpty(path))
                return false;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets == null)
                return false;

            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is T match)
                {
                    obj = match;
                    return true;
                }
            }
            return false;
        }

        public static void OpenFile(string path)
        {
        }

        public static bool WriteToFile(string path, string content)
        {
            if (string.IsNullOrEmpty(path))
                return false;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, content ?? string.Empty);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Clean-room inline HLSL helper generator for Shader Graph 17.0 node math contracts
    /// (noise, blend modes, color spaces, UV transforms, normals, fresnel, dither, posterize, gradients).
    /// </summary>
    public static class ShaderGraphNodeHlslEmitter
    {
        public static void EmitCommonNodeFunctions(ShaderStringBuilder sb)
        {
            if (sb == null)
                return;

            // Procedural noise: Simple Noise (3-octave value FBM), Gradient Noise, Voronoi
            sb.AppendLines(@"
inline float Unity_SimpleNoise_RandomValue_float(float2 uv)
{
    return frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453);
}

inline float Unity_SimpleNoise_Interpolate_float(float a, float b, float t)
{
    return (1.0 - t) * a + t * b;
}

inline float Unity_SimpleNoise_ValueNoise_float(float2 uv)
{
    float2 i = floor(uv);
    float2 f = frac(uv);
    f = f * f * (3.0 - 2.0 * f);
    float r0 = Unity_SimpleNoise_Interpolate_float(
        Unity_SimpleNoise_RandomValue_float(i + float2(0.0, 0.0)),
        Unity_SimpleNoise_RandomValue_float(i + float2(1.0, 0.0)), f.x);
    float r1 = Unity_SimpleNoise_Interpolate_float(
        Unity_SimpleNoise_RandomValue_float(i + float2(0.0, 1.0)),
        Unity_SimpleNoise_RandomValue_float(i + float2(1.0, 1.0)), f.x);
    return Unity_SimpleNoise_Interpolate_float(r0, r1, f.y);
}

void Unity_SimpleNoise_float(float2 UV, float Scale, out float Out)
{
    float t = 0.0;
    float freq = pow(2.0, 0.0);
    float amp = pow(0.5, 3.0);
    t += Unity_SimpleNoise_ValueNoise_float(UV * Scale / freq) * amp;
    freq = pow(2.0, 1.0);
    amp = pow(0.5, 2.0);
    t += Unity_SimpleNoise_ValueNoise_float(UV * Scale / freq) * amp;
    freq = pow(2.0, 2.0);
    amp = pow(0.5, 1.0);
    t += Unity_SimpleNoise_ValueNoise_float(UV * Scale / freq) * amp;
    Out = t;
}

inline float2 Unity_GradientNoise_Dir_float(float2 p)
{
    p = p % 289.0;
    float x = (34.0 * p.x + 1.0) * p.x % 289.0 + p.y;
    x = (34.0 * x + 1.0) * x % 289.0;
    x = frac(x / 41.0) * 2.0 - 1.0;
    return normalize(float2(x - floor(x + 0.5), abs(x) - 0.5));
}

void Unity_GradientNoise_float(float2 UV, float Scale, out float Out)
{
    float2 p = UV * Scale;
    float2 ip = floor(p);
    float2 fp = frac(p);
    float d00 = dot(Unity_GradientNoise_Dir_float(ip), fp);
    float d01 = dot(Unity_GradientNoise_Dir_float(ip + float2(0.0, 1.0)), fp - float2(0.0, 1.0));
    float d10 = dot(Unity_GradientNoise_Dir_float(ip + float2(1.0, 0.0)), fp - float2(1.0, 0.0));
    float d11 = dot(Unity_GradientNoise_Dir_float(ip + float2(1.0, 1.0)), fp - float2(1.0, 1.0));
    fp = fp * fp * fp * (fp * (fp * 6.0 - 15.0) + 10.0);
    Out = lerp(lerp(d00, d01, fp.y), lerp(d10, d11, fp.y), fp.x) + 0.5;
}

inline float2 Unity_Voronoi_RandomVector_float(float2 UV, float offset)
{
    float2x2 m = float2x2(15.27, 47.63, 99.41, 89.98);
    UV = frac(sin(mul(UV, m)) * 46839.32);
    return float2(sin(UV.y * offset) * 0.5 + 0.5, cos(UV.x * offset) * 0.5 + 0.5);
}

void Unity_Voronoi_float(float2 UV, float AngleOffset, float CellDensity, out float Out, out float Cells)
{
    float2 g = floor(UV * CellDensity);
    float2 f = frac(UV * CellDensity);
    float minDist = 8.0;
    float cellVal = 0.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 lattice = float2(x, y);
            float2 offset = Unity_Voronoi_RandomVector_float(lattice + g, AngleOffset);
            float d = distance(lattice + offset, f);
            if (d < minDist)
            {
                minDist = d;
                cellVal = offset.x;
            }
        }
    }
    Out = minDist;
    Cells = cellVal;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Rotate_Radians_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    UV -= Center;
    float s = sin(Rotation);
    float c = cos(Rotation);
    float2x2 rMat = float2x2(c, -s, s, c);
    Out = mul(UV, rMat) + Center;
}

void Unity_PolarCoordinates_float(float2 UV, float2 Center, float RadialScale, float LengthScale, out float2 Out)
{
    float2 delta = UV - Center;
    float radius = length(delta) * 2.0 * RadialScale;
    float angle = atan2(delta.y, delta.x) * (1.0 / 6.28318530718) * LengthScale;
    Out = float2(radius, angle);
}

void Unity_Twirl_float(float2 UV, float2 Center, float Strength, float2 Offset, out float2 Out)
{
    float2 delta = UV - Center;
    float angle = Strength * length(delta);
    float x = cos(angle) * delta.x - sin(angle) * delta.y;
    float y = sin(angle) * delta.x + cos(angle) * delta.y;
    Out = float2(x + Center.x + Offset.x, y + Center.y + Offset.y);
}

void Unity_Spherize_float(float2 UV, float2 Center, float Strength, float2 Offset, out float2 Out)
{
    float2 delta = UV - Center;
    float delta2 = dot(delta, delta);
    float delta4 = delta2 * delta2;
    float2 deltaOffset = delta4 * Strength;
    Out = UV + delta * deltaOffset + Offset;
}

void Unity_FresnelEffect_float(float3 Normal, float3 ViewDir, float Power, out float Out)
{
    Out = pow(1.0 - saturate(dot(normalize(Normal), normalize(ViewDir))), Power);
}

void Unity_NormalStrength_float(float3 In, float Strength, out float3 Out)
{
    Out = float3(In.rg * Strength, lerp(1.0, In.b, saturate(Strength)));
}

void Unity_NormalBlend_float(float3 A, float3 B, out float3 Out)
{
    Out = normalize(float3(A.rg + B.rg, A.b * B.b));
}

void Unity_NormalBlend_Reoriented_float(float3 A, float3 B, out float3 Out)
{
    float3 t = A.xyz + float3(0.0, 0.0, 1.0);
    float3 u = B.xyz * float3(-1.0, -1.0, 1.0);
    Out = normalize((t / t.z) * dot(t, u) - u);
}

void Unity_Posterize_float(float4 In, float4 Steps, out float4 Out)
{
    Out = floor(In / (1.0 / Steps)) * (1.0 / Steps);
}

void Unity_Dither_float(float In, float4 ScreenPosition, out float Out)
{
    float2 uv = ScreenPosition.xy * _ScreenParams.xy;
    float DITHER_THRESHOLDS[16] =
    {
        1.0 / 17.0,  9.0 / 17.0,  3.0 / 17.0, 11.0 / 17.0,
        13.0 / 17.0, 5.0 / 17.0, 15.0 / 17.0,  7.0 / 17.0,
        4.0 / 17.0, 12.0 / 17.0,  2.0 / 17.0, 10.0 / 17.0,
        16.0 / 17.0, 8.0 / 17.0, 14.0 / 17.0,  6.0 / 17.0
    };
    uint index = (uint(uv.x) % 4) * 4 + uint(uv.y) % 4;
    Out = In - DITHER_THRESHOLDS[index];
}

void Unity_ColorspaceConversion_RGB_Linear_float(float3 In, out float3 Out)
{
    float3 low = In / 12.92;
    float3 high = pow(max((In + 0.055) / 1.055, 0.0), 2.4);
    Out = lerp(high, low, step(In, 0.04045));
}

void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
{
    float3 low = In * 12.92;
    float3 high = 1.055 * pow(max(In, 0.0), 1.0 / 2.4) - 0.055;
    Out = lerp(high, low, step(In, 0.0031308));
}

void Unity_ColorspaceConversion_RGB_HSV_float(float3 In, out float3 Out)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 P = lerp(float4(In.bg, K.wz), float4(In.gb, K.xy), step(In.b, In.g));
    float4 Q = lerp(float4(P.xyw, In.r), float4(In.r, P.yzx), step(P.x, In.r));
    float D = Q.x - min(Q.w, Q.y);
    float E = 1e-10;
    Out = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), Q.x);
}

void Unity_ColorspaceConversion_HSV_RGB_float(float3 In, out float3 Out)
{
    float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 P = abs(frac(In.xxx + K.xyz) * 6.0 - K.www);
    Out = In.z * lerp(K.xxx, saturate(P - K.xxx), In.y);
}

void Unity_Blend_Multiply_float4(float4 Base, float4 Blend, float Opacity, out float4 Out)
{
    Out = lerp(Base, Base * Blend, Opacity);
}

void Unity_Blend_Screen_float4(float4 Base, float4 Blend, float Opacity, out float4 Out)
{
    Out = lerp(Base, 1.0 - (1.0 - Blend) * (1.0 - Base), Opacity);
}

void Unity_Blend_Overlay_float4(float4 Base, float4 Blend, float Opacity, out float4 Out)
{
    float4 r1 = 1.0 - 2.0 * (1.0 - Base) * (1.0 - Blend);
    float4 r2 = 2.0 * Base * Blend;
    float4 result = lerp(r1, r2, step(Base, 0.5));
    Out = lerp(Base, result, Opacity);
}

void Unity_SampleGradient_float(Gradient Gradient, float Time, out float4 Out)
{
    float3 color = Gradient.colors[0].rgb;
    for (int c = 1; c < 8; c++)
    {
        float colorPos = saturate((Time - Gradient.colors[c - 1].w) / max(Gradient.colors[c].w - Gradient.colors[c - 1].w, 1e-5)) * step(c, Gradient.colorsLength - 1);
        if (Gradient.type == 1)
        {
            color = lerp(color, Gradient.colors[c].rgb, step(0.01, colorPos));
        }
        else if (Gradient.type == 2)
        {
            color = OklabToLinear(lerp(LinearToOklab(color), LinearToOklab(Gradient.colors[c].rgb), colorPos));
        }
        else
        {
            color = lerp(color, Gradient.colors[c].rgb, colorPos);
        }
    }
    float alpha = Gradient.alphas[0].x;
    for (int a = 1; a < 8; a++)
    {
        float alphaPos = saturate((Time - Gradient.alphas[a - 1].y) / max(Gradient.alphas[a].y - Gradient.alphas[a - 1].y, 1e-5)) * step(a, Gradient.alphasLength - 1);
        alpha = lerp(alpha, Gradient.alphas[a].x, Gradient.type == 1 ? step(0.01, alphaPos) : alphaPos);
    }
    Out = float4(color, alpha);
}
");
        }
    }
}
