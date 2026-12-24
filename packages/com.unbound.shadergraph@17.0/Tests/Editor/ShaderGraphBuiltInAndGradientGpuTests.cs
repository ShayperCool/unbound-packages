using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ShaderGraph;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.ShaderGraph.Tests
{
    public class ShaderGraphBuiltInAndGradientGpuTests
    {
        private readonly List<UnityEngine.Object> m_Owned = new List<UnityEngine.Object>();
        private string m_PrevPipeline;

        private static readonly (float r, float g, float b, float t)[] s_MultiStopColors =
        {
            (0.0f, 0.2f, 1.0f, 0.0f), // Blue at 0.0
            (0.0f, 0.9f, 0.9f, 0.3f), // Cyan at 0.3
            (0.9f, 0.1f, 0.8f, 0.7f), // Magenta at 0.7
            (1.0f, 0.8f, 0.0f, 1.0f), // Gold at 1.0
        };

        private static readonly (float a, float t)[] s_MultiStopAlphas =
        {
            (0.2f, 0.0f),
            (0.8f, 0.5f),
            (1.0f, 1.0f),
        };

        [SetUp]
        public void SetUp()
        {
            m_PrevPipeline = Shader.globalRenderPipeline;
            Shader.globalRenderPipeline = string.Empty;
        }

        [TearDown]
        public void TearDown()
        {
            Shader.globalRenderPipeline = m_PrevPipeline;
            for (int i = m_Owned.Count - 1; i >= 0; i--)
            {
                if (m_Owned[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Owned[i]);
            }
            m_Owned.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) m_Owned.Add(obj);
            return obj;
        }

        private Mesh CreateFullViewportQuadMesh()
        {
            var mesh = Track(new Mesh());
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
            };
            mesh.normals = new[]
            {
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 0f, 1f),
            };
            mesh.tangents = new[]
            {
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
            };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private Color[] RenderMaterialToPixels(
            Material mat,
            int width = 128,
            int height = 64,
            Vector4? lightPos = null,
            Color? lightColor = null,
            Color? ambientSky = null)
        {
            var rt = Track(new RenderTexture(width, height, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();

            var mesh = CreateFullViewportQuadMesh();
            Matrix4x4 view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            Matrix4x4 proj = Matrix4x4.Ortho(-0.5f, 0.5f, -0.5f, 0.5f, 0.1f, 10f);

            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                cmd.SetGlobalVector("_WorldSpaceLightPos0", lightPos ?? new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_LightColor0", (Vector4)(lightColor ?? Color.black));
                cmd.SetGlobalVector("unity_AmbientSky", (Vector4)(ambientSky ?? Color.black));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            var prev = RenderTexture.active;
            Texture2D readTex = null;
            try
            {
                RenderTexture.active = rt;
                readTex = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true);
                readTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                readTex.Apply(false, false);
                return readTex.GetPixels();
            }
            finally
            {
                if (readTex != null)
                    UnityEngine.Object.DestroyImmediate(readTex);
                RenderTexture.active = prev;
                rt.Release();
            }
        }

        private static Color SampleRow(Color[] pixels, int width, int height, float u)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (width - 1)), 0, width - 1);
            int y = height / 2;
            return pixels[y * width + x];
        }

        private static bool IsMagentaError(Color c)
        {
            return c.r > 0.9f && c.g < 0.05f && c.b > 0.9f;
        }

        private static float SrgbToLinear(float c)
        {
            return c <= 0.04045f ? (c / 12.92f) : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        }

        private static Color EvaluateExpectedGradient(float t, int mode, bool linearSpace)
        {
            // Matches Unity 6000.0.71f1 SampleGradient reference (interpolates in sRGB, then SRGBToLinear in Linear space; alpha stays linear)
            Vector3 col = new Vector3(s_MultiStopColors[0].r, s_MultiStopColors[0].g, s_MultiStopColors[0].b);
            for (int c = 1; c < s_MultiStopColors.Length; c++)
            {
                float t0 = s_MultiStopColors[c - 1].t;
                float t1 = s_MultiStopColors[c].t;
                float pos = Mathf.Clamp01((t - t0) / Mathf.Max(t1 - t0, 1e-5f));
                float w = mode == 1 ? (pos >= 0.01f ? 1f : 0f) : pos;
                var next = new Vector3(s_MultiStopColors[c].r, s_MultiStopColors[c].g, s_MultiStopColors[c].b);
                col = Vector3.Lerp(col, next, w);
            }
            if (linearSpace)
                col = new Vector3(SrgbToLinear(col.x), SrgbToLinear(col.y), SrgbToLinear(col.z));

            float alp = s_MultiStopAlphas[0].a;
            for (int a = 1; a < s_MultiStopAlphas.Length; a++)
            {
                float t0 = s_MultiStopAlphas[a - 1].t;
                float t1 = s_MultiStopAlphas[a].t;
                float pos = Mathf.Clamp01((t - t0) / Mathf.Max(t1 - t0, 1e-5f));
                float w = mode == 1 ? (pos >= 0.01f ? 1f : 0f) : pos;
                alp = Mathf.Lerp(alp, s_MultiStopAlphas[a].a, w);
            }
            return new Color(col.x, col.y, col.z, alp);
        }

        private static string BuildGradientValueJson(int mode)
        {
            var sb = new StringBuilder();
            sb.Append("{ \"serializedVersion\": 2");
            for (int i = 0; i < 8; i++)
            {
                var ck = i < s_MultiStopColors.Length ? s_MultiStopColors[i] : (0f, 0f, 0f, 0f);
                var ak = i < s_MultiStopAlphas.Length ? s_MultiStopAlphas[i] : (0f, 0f);
                sb.Append(string.Format(CultureInfo.InvariantCulture,
                    ", \"key{0}\": {{ \"r\": {1:0.####}, \"g\": {2:0.####}, \"b\": {3:0.####}, \"a\": {4:0.####} }}",
                    i, ck.Item1, ck.Item2, ck.Item3, ak.Item1));
            }
            for (int i = 0; i < 8; i++)
            {
                int ct = i < s_MultiStopColors.Length ? Mathf.RoundToInt(s_MultiStopColors[i].t * 65535f) : 0;
                sb.Append($", \"ctime{i}\": {ct}");
            }
            for (int i = 0; i < 8; i++)
            {
                int at = i < s_MultiStopAlphas.Length ? Mathf.RoundToInt(s_MultiStopAlphas[i].t * 65535f) : 0;
                sb.Append($", \"atime{i}\": {at}");
            }
            sb.Append($", \"m_Mode\": {mode}, \"m_ColorSpace\": -1, \"m_NumColorKeys\": {s_MultiStopColors.Length}, \"m_NumAlphaKeys\": {s_MultiStopAlphas.Length} }}");
            return sb.ToString();
        }

        private static string BuildBuiltInGradientGraphJson(
            string graphId,
            bool isLit,
            bool useProperty,
            int gradMode,
            bool outputAlphaToColor = false,
            bool routeThroughRedirect = false,
            bool useEmission = false,
            bool useFresnel = false,
            bool missingPropertyRef = false,
            bool unconnectedInlineGradient = false)
        {
            string gradValJson = BuildGradientValueJson(gradMode);
            string subTargetType = isLit
                ? "UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInLitSubTarget"
                : "UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget";

            var nodes = new List<string> { "{ \"m_Id\": \"n_uv\" }", "{ \"m_Id\": \"n_split_uv\" }", "{ \"m_Id\": \"n_sgrad\" }", "{ \"m_Id\": \"b_bc\" }" };
            var edges = new List<string>();
            var extraObjs = new StringBuilder();

            if (!unconnectedInlineGradient)
            {
                nodes.Add("{ \"m_Id\": \"n_gsrc\" }");
                if (routeThroughRedirect)
                {
                    nodes.Add("{ \"m_Id\": \"n_redir\" }");
                    edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_gsrc\" }, \"m_SlotId\": 0 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_redir\" }, \"m_SlotId\": 1 } }");
                    edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_redir\" }, \"m_SlotId\": 0 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 0 } }");
                    extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.RedirectNodeData\", \"m_ObjectId\": \"n_redir\", \"m_Slots\": [ { \"m_Id\": \"s_rd_out\" }, { \"m_Id\": \"s_rd_in\" } ] }");
                    extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.GradientMaterialSlot\", \"m_ObjectId\": \"s_rd_out\", \"m_Id\": 0, \"m_SlotType\": 1, \"m_ShaderOutputName\": \"Out\" }");
                    extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.GradientInputMaterialSlot\", \"m_ObjectId\": \"s_rd_in\", \"m_Id\": 1, \"m_SlotType\": 0, \"m_ShaderOutputName\": \"In\" }");
                }
                else
                {
                    edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_gsrc\" }, \"m_SlotId\": 0 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 0 } }");
                }
            }

            if (useFresnel)
            {
                nodes.Add("{ \"m_Id\": \"n_fres\" }");
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_fres\" }, \"m_SlotId\": 3 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 1 } }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.FresnelNode\", \"m_ObjectId\": \"n_fres\", \"m_Slots\": [ { \"m_Id\": \"s_f0\" }, { \"m_Id\": \"s_f1\" }, { \"m_Id\": \"s_f2\" }, { \"m_Id\": \"s_f3\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.NormalMaterialSlot\", \"m_ObjectId\": \"s_f0\", \"m_Id\": 0, \"m_SlotType\": 0, \"m_Space\": 2 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.ViewDirectionMaterialSlot\", \"m_ObjectId\": \"s_f1\", \"m_Id\": 1, \"m_SlotType\": 0, \"m_Space\": 2 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_f2\", \"m_Id\": 2, \"m_SlotType\": 0, \"m_Value\": 2.0, \"m_DefaultValue\": 1.0 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_f3\", \"m_Id\": 3, \"m_SlotType\": 1 }");
            }
            else
            {
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_uv\" }, \"m_SlotId\": 0 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_split_uv\" }, \"m_SlotId\": 0 } }");
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_split_uv\" }, \"m_SlotId\": 1 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 1 } }");
            }

            var fragBlocks = new List<string> { "{ \"m_Id\": \"b_bc\" }" };
            if (isLit)
            {
                nodes.Add("{ \"m_Id\": \"b_emi\" }");
                nodes.Add("{ \"m_Id\": \"b_met\" }");
                nodes.Add("{ \"m_Id\": \"b_smo\" }");
                nodes.Add("{ \"m_Id\": \"b_occ\" }");
                fragBlocks.Add("{ \"m_Id\": \"b_emi\" }");
                fragBlocks.Add("{ \"m_Id\": \"b_met\" }");
                fragBlocks.Add("{ \"m_Id\": \"b_smo\" }");
                fragBlocks.Add("{ \"m_Id\": \"b_occ\" }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.BlockNode\", \"m_ObjectId\": \"b_emi\", \"m_SerializedDescriptor\": \"SurfaceDescription.Emission\", \"m_Slots\": [ { \"m_Id\": \"sb_emi\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.ColorRGBMaterialSlot\", \"m_ObjectId\": \"sb_emi\", \"m_Id\": 0, \"m_SlotType\": 0, \"m_Value\": { \"x\": 0.0, \"y\": 0.0, \"z\": 0.0 } }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.BlockNode\", \"m_ObjectId\": \"b_met\", \"m_SerializedDescriptor\": \"SurfaceDescription.Metallic\", \"m_Slots\": [ { \"m_Id\": \"sb_met\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"sb_met\", \"m_Id\": 0, \"m_SlotType\": 0, \"m_Value\": 0.0 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.BlockNode\", \"m_ObjectId\": \"b_smo\", \"m_SerializedDescriptor\": \"SurfaceDescription.Smoothness\", \"m_Slots\": [ { \"m_Id\": \"sb_smo\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"sb_smo\", \"m_Id\": 0, \"m_SlotType\": 0, \"m_Value\": 0.5 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.BlockNode\", \"m_ObjectId\": \"b_occ\", \"m_SerializedDescriptor\": \"SurfaceDescription.Occlusion\", \"m_Slots\": [ { \"m_Id\": \"sb_occ\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"sb_occ\", \"m_Id\": 0, \"m_SlotType\": 0, \"m_Value\": 1.0 }");
            }

            if (outputAlphaToColor)
            {
                nodes.Add("{ \"m_Id\": \"n_split_g\" }");
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 2 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"n_split_g\" }, \"m_SlotId\": 0 } }");
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_split_g\" }, \"m_SlotId\": 4 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"b_bc\" }, \"m_SlotId\": 0 } }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.SplitNode\", \"m_ObjectId\": \"n_split_g\", \"m_Slots\": [ { \"m_Id\": \"s_sg_in\" }, { \"m_Id\": \"s_sg_r\" }, { \"m_Id\": \"s_sg_g\" }, { \"m_Id\": \"s_sg_b\" }, { \"m_Id\": \"s_sg_a\" } ] }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\", \"m_ObjectId\": \"s_sg_in\", \"m_Id\": 0, \"m_SlotType\": 0 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_sg_r\", \"m_Id\": 1, \"m_SlotType\": 1 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_sg_g\", \"m_Id\": 2, \"m_SlotType\": 1 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_sg_b\", \"m_Id\": 3, \"m_SlotType\": 1 }");
                extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.Vector1MaterialSlot\", \"m_ObjectId\": \"s_sg_a\", \"m_Id\": 4, \"m_SlotType\": 1 }");
            }
            else if (useEmission && isLit)
            {
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 2 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"b_emi\" }, \"m_SlotId\": 0 } }");
            }
            else
            {
                edges.Add("{ \"m_OutputSlot\": { \"m_Node\": { \"m_Id\": \"n_sgrad\" }, \"m_SlotId\": 2 }, \"m_InputSlot\": { \"m_Node\": { \"m_Id\": \"b_bc\" }, \"m_SlotId\": 0 } }");
            }

            string propsJson = (useProperty && !missingPropertyRef && !unconnectedInlineGradient)
                ? "[ { \"m_Id\": \"p_grad\" } ]"
                : "[]";

            if (!unconnectedInlineGradient)
            {
                if (useProperty)
                {
                    if (!missingPropertyRef)
                    {
                        extraObjs.AppendLine($"{{ \"m_SGVersion\": 3, \"m_Type\": \"UnityEditor.ShaderGraph.GradientShaderProperty\", \"m_ObjectId\": \"p_grad\", \"m_Name\": \"MyGradient\", \"m_DefaultReferenceName\": \"_MyGradient\", \"m_Value\": {gradValJson} }}");
                    }
                    string refId = missingPropertyRef ? "p_nonexistent" : "p_grad";
                    extraObjs.AppendLine($"{{ \"m_Type\": \"UnityEditor.ShaderGraph.PropertyNode\", \"m_ObjectId\": \"n_gsrc\", \"m_Property\": {{ \"m_Id\": \"{refId}\" }}, \"m_Slots\": [ {{ \"m_Id\": \"s_gsrc_out\" }} ] }}");
                    extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.GradientMaterialSlot\", \"m_ObjectId\": \"s_gsrc_out\", \"m_Id\": 0, \"m_SlotType\": 1, \"m_ShaderOutputName\": \"Out\" }");
                }
                else
                {
                    var ckSb = new StringBuilder("[");
                    for (int i = 0; i < s_MultiStopColors.Length; i++)
                    {
                        if (i > 0) ckSb.Append(", ");
                        var ck = s_MultiStopColors[i];
                        ckSb.Append(string.Format(CultureInfo.InvariantCulture,
                            "{{ \"x\": {0:0.####}, \"y\": {1:0.####}, \"z\": {2:0.####}, \"w\": {3:0.####} }}",
                            ck.r, ck.g, ck.b, ck.t));
                    }
                    ckSb.Append("]");
                    var akSb = new StringBuilder("[");
                    for (int i = 0; i < s_MultiStopAlphas.Length; i++)
                    {
                        if (i > 0) akSb.Append(", ");
                        var ak = s_MultiStopAlphas[i];
                        akSb.Append(string.Format(CultureInfo.InvariantCulture,
                            "{{ \"x\": {0:0.####}, \"y\": {1:0.####} }}", ak.a, ak.t));
                    }
                    akSb.Append("]");
                    extraObjs.AppendLine($"{{ \"m_Type\": \"UnityEditor.ShaderGraph.GradientNode\", \"m_ObjectId\": \"n_gsrc\", \"m_SerializableMode\": {gradMode}, \"m_SerializableColorKeys\": {ckSb}, \"m_SerializableAlphaKeys\": {akSb}, \"m_Slots\": [ {{ \"m_Id\": \"s_gsrc_out\" }} ] }}");
                    extraObjs.AppendLine("{ \"m_Type\": \"UnityEditor.ShaderGraph.GradientMaterialSlot\", \"m_ObjectId\": \"s_gsrc_out\", \"m_Id\": 0, \"m_SlotType\": 1, \"m_ShaderOutputName\": \"Out\" }");
                }
            }

            string inlineSlotExtra = unconnectedInlineGradient ? $", \"m_Value\": {gradValJson}" : string.Empty;

            return $@"
{{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""{graphId}"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": {propsJson},
    ""m_Nodes"": [ {string.Join(", ", nodes)} ],
    ""m_VertexContext"": {{ ""m_Blocks"": [] }},
    ""m_FragmentContext"": {{ ""m_Blocks"": [ {string.Join(", ", fragBlocks)} ] }},
    ""m_Edges"": [ {string.Join(", ", edges)} ],
    ""m_ActiveTargets"": [ {{ ""m_Id"": ""t_builtin"" }} ]
}}
{{ ""m_SGVersion"": 2, ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_builtin"", ""m_ActiveSubTarget"": {{ ""m_Id"": ""st_sub"" }}, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_AlphaClip"": false }}
{{ ""m_SGVersion"": 2, ""m_Type"": ""{subTargetType}"", ""m_ObjectId"": ""st_sub"" }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ {{ ""m_Id"": ""s_uv_0"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_uv_0"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_split_uv"", ""m_Slots"": [ {{ ""m_Id"": ""s_su0"" }}, {{ ""m_Id"": ""s_su1"" }}, {{ ""m_Id"": ""s_su2"" }}, {{ ""m_Id"": ""s_su3"" }}, {{ ""m_Id"": ""s_su4"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_su0"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_su1"", ""m_Id"": 1, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_su2"", ""m_Id"": 2, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_su3"", ""m_Id"": 3, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_su4"", ""m_Id"": 4, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sgrad"", ""m_Slots"": [ {{ ""m_Id"": ""s_sg0"" }}, {{ ""m_Id"": ""s_sg1"" }}, {{ ""m_Id"": ""s_sg2"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""s_sg0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Gradient""{inlineSlotExtra} }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_sg1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Time"" }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_sg2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""Out"" }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ {{ ""m_Id"": ""sb_bc"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sb_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": {{ ""x"": 0.0, ""y"": 0.0, ""z"": 0.0 }} }}
{extraObjs}
";
        }

        [Test]
        public void BuiltInUnlit_CompilesWithZeroErrors_AndRendersNonMagentaPixels()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_unlit_solid"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_col"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_col"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_col"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_SGVersion"": 2, ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_SGVersion"": 0, ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"", ""m_ObjectId"": ""p_col"", ""m_Name"": ""Tint"", ""m_DefaultReferenceName"": ""_Tint"", ""m_Value"": { ""r"": 0.2, ""g"": 0.75, ""b"": 0.4, ""a"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_col"", ""m_Property"": { ""m_Id"": ""p_col"" }, ""m_Slots"": [ { ""m_Id"": ""s_c0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_c0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sb_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sb_bc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInUnlit_Solid", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("unity_MatrixPreviousM", src, "EmitBuiltInOrGenericSubShader must declare unity_MatrixPreviousM before SpaceTransforms.hlsl.");
            StringAssert.Contains("unity_MatrixPreviousMI", src, "EmitBuiltInOrGenericSubShader must declare unity_MatrixPreviousMI before SpaceTransforms.hlsl.");

            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsNotNull(shader, "BuiltInUnlit ShaderGraph must produce a valid Shader asset.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "BuiltInUnlit ShaderGraph must compile with 0 HLSL errors.");

            var mat = Track(new Material(shader));
            mat.SetColor("_Tint", new Color(0.2f, 0.75f, 0.4f, 1.0f));
            Color[] pixels = RenderMaterialToPixels(mat, 64, 64);
            Color center = SampleRow(pixels, 64, 64, 0.5f);

            Color expectedSolid = new Color(0.2f, 0.75f, 0.4f, 1.0f);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                expectedSolid = expectedSolid.linear;
            Assert.IsFalse(IsMagentaError(center), $"BuiltInUnlit must not fall back to magenta error shader, got {center}");
            Assert.That(center.r, Is.EqualTo(expectedSolid.r).Within(0.03f), $"Expected green-tinted R~{expectedSolid.r:F3}, got {center}");
            Assert.That(center.g, Is.EqualTo(expectedSolid.g).Within(0.03f), $"Expected green-tinted G~{expectedSolid.g:F3}, got {center}");
            Assert.That(center.b, Is.EqualTo(expectedSolid.b).Within(0.03f), $"Expected green-tinted B~{expectedSolid.b:F3}, got {center}");
        }

        [Test]
        public void BuiltInLit_CompilesWithZeroErrors_AndRespondsToDirectionalLightAndEmission()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_lit_basic"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nrm"" }, { ""m_Id"": ""b_met"" }, { ""m_Id"": ""b_smo"" }, { ""m_Id"": ""b_emi"" }, { ""m_Id"": ""b_occ"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nrm"" }, { ""m_Id"": ""b_met"" }, { ""m_Id"": ""b_smo"" }, { ""m_Id"": ""b_emi"" }, { ""m_Id"": ""b_occ"" } ] },
    ""m_Edges"": [],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_SGVersion"": 2, ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_SGVersion"": 2, ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInLitSubTarget"", ""m_ObjectId"": ""st_lit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sb_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sb_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.2, ""y"": 0.6, ""z"": 0.3 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nrm"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalTS"", ""m_Slots"": [ { ""m_Id"": ""sb_nrm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""sb_nrm"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Space"": 3, ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_met"", ""m_SerializedDescriptor"": ""SurfaceDescription.Metallic"", ""m_Slots"": [ { ""m_Id"": ""sb_met"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sb_met"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_smo"", ""m_SerializedDescriptor"": ""SurfaceDescription.Smoothness"", ""m_Slots"": [ { ""m_Id"": ""sb_smo"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sb_smo"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.25 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_emi"", ""m_SerializedDescriptor"": ""SurfaceDescription.Emission"", ""m_Slots"": [ { ""m_Id"": ""sb_emi"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sb_emi"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.1, ""y"": 0.0, ""z"": 0.2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_occ"", ""m_SerializedDescriptor"": ""SurfaceDescription.Occlusion"", ""m_Slots"": [ { ""m_Id"": ""sb_occ"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sb_occ"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInLit_Basic", graphJson);
            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "BuiltInLit ShaderGraph must compile with 0 HLSL errors.");

            var mat = Track(new Material(shader));
            // Lit from front (normal is (0,0,+1), lightDir (0,0,+1) => ndl = 1)
            Color frontLit = SampleRow(RenderMaterialToPixels(mat, 64, 64,
                lightPos: new Vector4(0f, 0f, 1f, 0f), lightColor: Color.white, ambientSky: Color.black), 64, 64, 0.5f);
            // Lit from back (ndl = 0 => only emission (0.1, 0.0, 0.2))
            Color backLit = SampleRow(RenderMaterialToPixels(mat, 64, 64,
                lightPos: new Vector4(0f, 0f, -1f, 0f), lightColor: Color.white, ambientSky: Color.black), 64, 64, 0.5f);

            Assert.IsFalse(IsMagentaError(frontLit), $"BuiltInLit must not render magenta error shader, got {frontLit}");
            Assert.Greater(frontLit.g, backLit.g + 0.4f, $"Front-lit BuiltInLit quad must receive directional lighting (front={frontLit}, back={backLit})");
            Assert.That(backLit.r, Is.EqualTo(0.1f).Within(0.03f), $"Unlit back face should show emission R~0.1, got {backLit}");
            Assert.That(backLit.b, Is.EqualTo(0.2f).Within(0.03f), $"Unlit back face should show emission B~0.2, got {backLit}");
        }

        [Test]
        public void BuiltInUnlit_GradientShaderProperty_BlendMode_MultiStopColorAndAlpha_MatchesUnityReference()
        {
            string rgbJson = BuildBuiltInGradientGraphJson("g_bi_gp_blend", isLit: false, useProperty: true, gradMode: 0);
            string alpJson = BuildBuiltInGradientGraphJson("g_bi_gp_blend_a", isLit: false, useProperty: true, gradMode: 0, outputAlphaToColor: true);

            string rgbSrc = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInUnlit_GradProp_Blend", rgbJson);
            string alpSrc = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInUnlit_GradProp_Blend_Alpha", alpJson);

            var rgbShader = Track(ShaderUtil.CreateShaderAsset(rgbSrc));
            var alpShader = Track(ShaderUtil.CreateShaderAsset(alpSrc));
            Assert.IsFalse(ShaderUtil.ShaderHasError(rgbShader), "BuiltInUnlit GradientShaderProperty (Blend) must compile with 0 errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(alpShader), "BuiltInUnlit GradientShaderProperty (Blend Alpha) must compile with 0 errors.");

            var rgbMat = Track(new Material(rgbShader));
            var alpMat = Track(new Material(alpShader));

            int w = 256, h = 64;
            Color[] rgbPixels = RenderMaterialToPixels(rgbMat, w, h);
            Color[] alpPixels = RenderMaterialToPixels(alpMat, w, h);

            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float[] sampleUs = { 0.01f, 0.15f, 0.30f, 0.50f, 0.70f, 0.85f, 0.99f };
            for (int i = 0; i < sampleUs.Length; i++)
            {
                float u = sampleUs[i];
                // Sample pixel center UV matching quad layout
                int x = Mathf.Clamp(Mathf.RoundToInt(u * (w - 1)), 0, w - 1);
                float pixelU = (x + 0.5f) / w;
                Color gotRgb = rgbPixels[(h / 2) * w + x];
                Color gotAlp = alpPixels[(h / 2) * w + x];
                Color exp = EvaluateExpectedGradient(pixelU, mode: 0, linearSpace: isLinear);

                Assert.IsFalse(IsMagentaError(gotRgb), $"Stop u={u} rendered magenta error shader: {gotRgb}");
                Assert.That(gotRgb.r, Is.EqualTo(exp.r).Within(0.025f), $"Blend RGB.r mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotRgb.g, Is.EqualTo(exp.g).Within(0.025f), $"Blend RGB.g mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotRgb.b, Is.EqualTo(exp.b).Within(0.025f), $"Blend RGB.b mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotAlp.r, Is.EqualTo(exp.a).Within(0.025f), $"Blend Alpha mismatch at u={u}: got {gotAlp.r}, expected {exp.a}");
            }

            // Explicitly assert NOT grayscale fallback (blue stop has B >> R, gold stop has R >> B)
            Color startStop = SampleRow(rgbPixels, w, h, 0.02f);
            Color endStop = SampleRow(rgbPixels, w, h, 0.98f);
            Assert.Greater(startStop.b - startStop.r, 0.7f, $"Start stop must be blue, not black/grayscale fallback: {startStop}");
            Assert.Greater(endStop.r - endStop.b, 0.7f, $"End stop must be gold, not white/grayscale fallback: {endStop}");

            // Hardcoded Unity 6000.0.71f1 Editor probe spot-checks (independent of local formula helper)
            Color u30Rgb = SampleRow(rgbPixels, w, h, 0.30f);
            Color u30Alp = SampleRow(alpPixels, w, h, 0.30f);
            Color u50Rgb = SampleRow(rgbPixels, w, h, 0.50f);
            Color u50Alp = SampleRow(alpPixels, w, h, 0.50f);
            if (isLinear)
            {
                // Unity 6000.0.71f1 Linear probe: u=0.30 -> (0, 0.7820, 0.7882), a=0.5586; u=0.50 -> (0.1742, 0.2104, 0.6912), a=0.8008
                Assert.That(u30Rgb.r, Is.EqualTo(0.0000f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.30 R: {u30Rgb}");
                Assert.That(u30Rgb.g, Is.EqualTo(0.7820f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.30 G: {u30Rgb}");
                Assert.That(u30Rgb.b, Is.EqualTo(0.7882f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.30 B: {u30Rgb}");
                Assert.That(u50Rgb.r, Is.EqualTo(0.1742f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.50 R: {u50Rgb}");
                Assert.That(u50Rgb.g, Is.EqualTo(0.2104f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.50 G: {u50Rgb}");
                Assert.That(u50Rgb.b, Is.EqualTo(0.6912f).Within(0.025f), $"Unity 6000.0.71f1 Linear u=0.50 B: {u50Rgb}");
            }
            else
            {
                // Unity 6000.0.71f1 Gamma probe: u=0.30 -> (0, 0.8973, 0.9004), a=0.5586; u=0.50 -> (0.4544, 0.4961, 0.8495), a=0.8008
                Assert.That(u30Rgb.r, Is.EqualTo(0.0000f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.30 R: {u30Rgb}");
                Assert.That(u30Rgb.g, Is.EqualTo(0.8973f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.30 G: {u30Rgb}");
                Assert.That(u30Rgb.b, Is.EqualTo(0.9004f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.30 B: {u30Rgb}");
                Assert.That(u50Rgb.r, Is.EqualTo(0.4544f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.50 R: {u50Rgb}");
                Assert.That(u50Rgb.g, Is.EqualTo(0.4961f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.50 G: {u50Rgb}");
                Assert.That(u50Rgb.b, Is.EqualTo(0.8495f).Within(0.025f), $"Unity 6000.0.71f1 Gamma u=0.50 B: {u50Rgb}");
            }
            Assert.That(u30Alp.r, Is.EqualTo(0.5586f).Within(0.025f), $"Unity 6000.0.71f1 u=0.30 Alpha: {u30Alp.r}");
            Assert.That(u50Alp.r, Is.EqualTo(0.8008f).Within(0.025f), $"Unity 6000.0.71f1 u=0.50 Alpha: {u50Alp.r}");
        }

        [Test]
        public void BuiltInUnlit_GradientShaderProperty_FixedMode_DiscreteSteps_MatchesUnityReference()
        {
            string rgbJson = BuildBuiltInGradientGraphJson("g_bi_gp_fixed", isLit: false, useProperty: true, gradMode: 1);
            string alpJson = BuildBuiltInGradientGraphJson("g_bi_gp_fixed_a", isLit: false, useProperty: true, gradMode: 1, outputAlphaToColor: true);

            string rgbSrc = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInUnlit_GradProp_Fixed", rgbJson);
            string alpSrc = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInUnlit_GradProp_Fixed_Alpha", alpJson);

            var rgbShader = Track(ShaderUtil.CreateShaderAsset(rgbSrc));
            var alpShader = Track(ShaderUtil.CreateShaderAsset(alpSrc));
            Assert.IsFalse(ShaderUtil.ShaderHasError(rgbShader), "BuiltInUnlit GradientShaderProperty (Fixed) must compile with 0 errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(alpShader), "BuiltInUnlit GradientShaderProperty (Fixed Alpha) must compile with 0 errors.");

            int w = 256, h = 64;
            Color[] rgbPixels = RenderMaterialToPixels(Track(new Material(rgbShader)), w, h);
            Color[] alpPixels = RenderMaterialToPixels(Track(new Material(alpShader)), w, h);

            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float[] sampleUs = { 0.10f, 0.25f, 0.45f, 0.65f, 0.85f, 0.95f };
            for (int i = 0; i < sampleUs.Length; i++)
            {
                float u = sampleUs[i];
                int x = Mathf.Clamp(Mathf.RoundToInt(u * (w - 1)), 0, w - 1);
                float pixelU = (x + 0.5f) / w;
                Color gotRgb = rgbPixels[(h / 2) * w + x];
                Color gotAlp = alpPixels[(h / 2) * w + x];
                Color exp = EvaluateExpectedGradient(pixelU, mode: 1, linearSpace: isLinear);

                Assert.IsFalse(IsMagentaError(gotRgb), $"Fixed stop u={u} rendered magenta error shader: {gotRgb}");
                Assert.That(gotRgb.r, Is.EqualTo(exp.r).Within(0.025f), $"Fixed RGB.r mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotRgb.g, Is.EqualTo(exp.g).Within(0.025f), $"Fixed RGB.g mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotRgb.b, Is.EqualTo(exp.b).Within(0.025f), $"Fixed RGB.b mismatch at u={u}: got {gotRgb}, expected {exp}");
                Assert.That(gotAlp.r, Is.EqualTo(exp.a).Within(0.025f), $"Fixed Alpha mismatch at u={u}: got {gotAlp.r}, expected {exp.a}");
            }
        }

        [Test]
        public void BuiltInLit_GradientShaderProperty_EmissionAndFresnel_MatchesMultiStopColors()
        {
            string uvEmisJson = BuildBuiltInGradientGraphJson("g_bi_lit_em", isLit: true, useProperty: true, gradMode: 0, useEmission: true);
            string fresEmisJson = BuildBuiltInGradientGraphJson("g_bi_lit_fres_em", isLit: true, useProperty: true, gradMode: 0, useEmission: true, useFresnel: true);

            var uvShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInLit_GradProp_Emission", uvEmisJson)));
            var fresShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInLit_GradProp_FresnelEmission", fresEmisJson)));

            Assert.IsFalse(ShaderUtil.ShaderHasError(uvShader), "BuiltInLit GradientShaderProperty->Emission must compile with 0 errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(fresShader), "BuiltInLit GradientShaderProperty+Fresnel->Emission must compile with 0 errors.");

            int w = 256, h = 64;
            Color[] uvPixels = RenderMaterialToPixels(Track(new Material(uvShader)), w, h);
            Color[] fresPixels = RenderMaterialToPixels(Track(new Material(fresShader)), w, h);

            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float[] sampleUs = { 0.05f, 0.30f, 0.50f, 0.70f, 0.95f };
            for (int i = 0; i < sampleUs.Length; i++)
            {
                float u = sampleUs[i];
                int x = Mathf.Clamp(Mathf.RoundToInt(u * (w - 1)), 0, w - 1);
                float pixelU = (x + 0.5f) / w;
                Color got = uvPixels[(h / 2) * w + x];
                Color exp = EvaluateExpectedGradient(pixelU, mode: 0, linearSpace: isLinear);
                Assert.IsFalse(IsMagentaError(got), $"BuiltInLit Emission at u={u} must not be magenta: {got}");
                Assert.That(got.r, Is.EqualTo(exp.r).Within(0.025f), $"BuiltInLit Emission R mismatch at u={u}: got {got}, exp {exp}");
                Assert.That(got.g, Is.EqualTo(exp.g).Within(0.025f), $"BuiltInLit Emission G mismatch at u={u}: got {got}, exp {exp}");
                Assert.That(got.b, Is.EqualTo(exp.b).Within(0.025f), $"BuiltInLit Emission B mismatch at u={u}: got {got}, exp {exp}");
            }

            // Head-on quad has Fresnel ~ 0 => blue start key of gradient
            Color fresCenter = SampleRow(fresPixels, w, h, 0.5f);
            Color expZero = EvaluateExpectedGradient(0.0f, mode: 0, linearSpace: isLinear);
            Assert.IsFalse(IsMagentaError(fresCenter), $"BuiltInLit Fresnel Emission must not be magenta: {fresCenter}");
            Assert.That(fresCenter.b, Is.EqualTo(expZero.b).Within(0.05f), $"Head-on Fresnel must sample gradient near t=0 (blue), got {fresCenter}");
            Assert.Less(fresCenter.r, 0.08f, $"Head-on Fresnel must sample blue start stop, not grayscale/magenta, got {fresCenter}");
        }

        [Test]
        public void BuiltInUnlit_InlineGradientNode_Control_MatchesGradientShaderProperty()
        {
            string propJson = BuildBuiltInGradientGraphJson("g_bi_ctrl_prop", isLit: false, useProperty: true, gradMode: 0);
            string inlineJson = BuildBuiltInGradientGraphJson("g_bi_ctrl_inline", isLit: false, useProperty: false, gradMode: 0);

            var propShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_Ctrl_GradProp", propJson)));
            var inlineShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_Ctrl_InlineGrad", inlineJson)));

            Assert.IsFalse(ShaderUtil.ShaderHasError(propShader));
            Assert.IsFalse(ShaderUtil.ShaderHasError(inlineShader));

            int w = 128, h = 64;
            Color[] propPx = RenderMaterialToPixels(Track(new Material(propShader)), w, h);
            Color[] inlinePx = RenderMaterialToPixels(Track(new Material(inlineShader)), w, h);

            Color propStart = SampleRow(propPx, w, h, 0.02f);
            Color inlineStart = SampleRow(inlinePx, w, h, 0.02f);
            Assert.IsFalse(IsMagentaError(propStart), $"GradientShaderProperty control must not render magenta error shader: {propStart}");
            Assert.IsFalse(IsMagentaError(inlineStart), $"Inline GradientNode control must not render magenta error shader: {inlineStart}");
            Assert.Greater(propStart.b - propStart.r, 0.7f, $"GradientShaderProperty start stop must be blue: {propStart}");
            Assert.Greater(inlineStart.b - inlineStart.r, 0.7f, $"Inline GradientNode start stop must be blue: {inlineStart}");

            double sumDiff = 0.0;
            float maxDiff = 0f;
            for (int i = 0; i < propPx.Length; i++)
            {
                float d = Mathf.Max(
                    Mathf.Abs(propPx[i].r - inlinePx[i].r),
                    Mathf.Max(Mathf.Abs(propPx[i].g - inlinePx[i].g), Mathf.Abs(propPx[i].b - inlinePx[i].b)));
                sumDiff += Mathf.Abs(propPx[i].r - inlinePx[i].r)
                         + Mathf.Abs(propPx[i].g - inlinePx[i].g)
                         + Mathf.Abs(propPx[i].b - inlinePx[i].b);
                if (d > maxDiff) maxDiff = d;
            }
            float mae = (float)(sumDiff / (propPx.Length * 3.0));
            Assert.Less(mae, 0.005f, $"GradientShaderProperty must match inline GradientNode (MAE={mae}, maxDiff={maxDiff})");
            Assert.Less(maxDiff, 0.01f, $"GradientShaderProperty max per-pixel diff vs inline GradientNode must be < 0.01 (got {maxDiff})");
        }

        [Test]
        public void GradientShaderProperty_RedirectNode_MissingPropertyFallback_AndUnconnectedSlot_AllCompileAndEvaluate()
        {
            // 1. PropertyNode -> RedirectNodeData -> SampleGradient
            string redirJson = BuildBuiltInGradientGraphJson("g_bi_redir", isLit: false, useProperty: true, gradMode: 0, routeThroughRedirect: true);
            var redirShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_GradProp_Redirect", redirJson)));
            Assert.IsFalse(ShaderUtil.ShaderHasError(redirShader), "GradientShaderProperty through RedirectNodeData must compile cleanly.");
            int w = 128, h = 64;
            Color[] redirPx = RenderMaterialToPixels(Track(new Material(redirShader)), w, h);
            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color expMid = EvaluateExpectedGradient(0.5f, mode: 0, linearSpace: isLinear);
            Color gotMid = SampleRow(redirPx, w, h, 0.5f);
            Assert.That(gotMid.r, Is.EqualTo(expMid.r).Within(0.03f), $"Redirected GradientShaderProperty mismatch: got {gotMid}, exp {expMid}");
            Assert.That(gotMid.b, Is.EqualTo(expMid.b).Within(0.03f), $"Redirected GradientShaderProperty mismatch: got {gotMid}, exp {expMid}");

            // 2. Missing property ref fallback -> compiles cleanly and renders black-to-white fallback
            string missingJson = BuildBuiltInGradientGraphJson("g_bi_missing", isLit: false, useProperty: true, gradMode: 0, missingPropertyRef: true);
            var missingShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_GradProp_Missing", missingJson)));
            Assert.IsFalse(ShaderUtil.ShaderHasError(missingShader), "Missing GradientShaderProperty reference must fall back gracefully with 0 compile errors.");
            Color[] missingPx = RenderMaterialToPixels(Track(new Material(missingShader)), w, h);
            Color mStart = SampleRow(missingPx, w, h, 0.02f);
            Color mEnd = SampleRow(missingPx, w, h, 0.98f);
            Assert.IsFalse(IsMagentaError(mStart));
            Assert.Less(mStart.r + mStart.g + mStart.b, 0.15f, $"Missing property fallback should start near black, got {mStart}");
            Assert.Greater(mEnd.r, 0.9f, $"Missing property fallback should end near white, got {mEnd}");

            // 3. Unconnected inline Gradient slot m_Value -> evaluates multi-stop gradient
            string inlineSlotJson = BuildBuiltInGradientGraphJson("g_bi_inlineslot", isLit: false, useProperty: false, gradMode: 0, unconnectedInlineGradient: true);
            var inlineSlotShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_Grad_InlineSlot", inlineSlotJson)));
            Assert.IsFalse(ShaderUtil.ShaderHasError(inlineSlotShader), "Unconnected inline Gradient slot must compile with 0 errors.");
            Color[] slotPx = RenderMaterialToPixels(Track(new Material(inlineSlotShader)), w, h);
            Color slotMid = SampleRow(slotPx, w, h, 0.5f);
            Assert.That(slotMid.r, Is.EqualTo(expMid.r).Within(0.03f), $"Unconnected inline Gradient slot mismatch: got {slotMid}, exp {expMid}");
            Assert.That(slotMid.b, Is.EqualTo(expMid.b).Within(0.03f), $"Unconnected inline Gradient slot mismatch: got {slotMid}, exp {expMid}");
        }

        [Test]
        public void GradientShaderProperty_ThroughKeywordNode_SwitchesBetweenGradients()
        {
            // Verify first-class ValueKind.Gradient flows through a Boolean KeywordNode
            // switching between a red-yellow GradientShaderProperty (ON) and a blue-cyan GradientShaderProperty (OFF).
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_kw_grad"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_grad_on"" }, { ""m_Id"": ""p_grad_off"" } ],
    ""m_Keywords"": [ { ""m_Id"": ""kw_use_warm"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_sp"" },
        { ""m_Id"": ""n_pon"" }, { ""m_Id"": ""n_poff"" },
        { ""m_Id"": ""n_kw"" }, { ""m_Id"": ""n_sg"" },
        { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pon"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_kw"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_poff"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_kw"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_kw"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_use_warm"", ""m_Name"": ""UseWarm"", ""m_DefaultReferenceName"": ""_USE_WARM_GRAD"", ""m_KeywordType"": 0, ""m_KeywordDefinition"": 1, ""m_KeywordScope"": 0, ""m_KeywordStages"": 3 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientShaderProperty"", ""m_ObjectId"": ""p_grad_on"", ""m_Name"": ""WarmGrad"", ""m_DefaultReferenceName"": ""_WarmGrad"", ""m_Value"": { ""key0"": { ""r"": 1.0, ""g"": 0.1, ""b"": 0.0, ""a"": 1.0 }, ""key1"": { ""r"": 1.0, ""g"": 0.9, ""b"": 0.0, ""a"": 1.0 }, ""ctime0"": 0, ""ctime1"": 65535, ""atime0"": 0, ""atime1"": 65535, ""m_Mode"": 0, ""m_NumColorKeys"": 2, ""m_NumAlphaKeys"": 2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientShaderProperty"", ""m_ObjectId"": ""p_grad_off"", ""m_Name"": ""CoolGrad"", ""m_DefaultReferenceName"": ""_CoolGrad"", ""m_Value"": { ""key0"": { ""r"": 0.0, ""g"": 0.1, ""b"": 1.0, ""a"": 1.0 }, ""key1"": { ""r"": 0.0, ""g"": 0.9, ""b"": 1.0, ""a"": 1.0 }, ""ctime0"": 0, ""ctime1"": 65535, ""atime0"": 0, ""atime1"": 65535, ""m_Mode"": 0, ""m_NumColorKeys"": 2, ""m_NumAlphaKeys"": 2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_sp"", ""m_Slots"": [ { ""m_Id"": ""ssp0"" }, { ""m_Id"": ""ssp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssp1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pon"", ""m_Property"": { ""m_Id"": ""p_grad_on"" }, ""m_Slots"": [ { ""m_Id"": ""spon0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""spon0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_poff"", ""m_Property"": { ""m_Id"": ""p_grad_off"" }, ""m_Slots"": [ { ""m_Id"": ""spoff0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""spoff0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.KeywordNode"", ""m_ObjectId"": ""n_kw"", ""m_Keyword"": { ""m_Id"": ""kw_use_warm"" }, ""m_Slots"": [ { ""m_Id"": ""skw0"" }, { ""m_Id"": ""skw1"" }, { ""m_Id"": ""skw2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""skw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""skw1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""skw2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltIn_KeywordGrad", graphJson);
            StringAssert.Contains("Gradient ", src, "KeywordNode over GradientShaderProperty must declare a Gradient temp.");
            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "KeywordNode over GradientShaderProperty must compile with 0 errors.");

            const int w = 64, h = 16;
            var matOff = Track(new Material(shader));
            matOff.DisableKeyword("_USE_WARM_GRAD");
            Color coolMid = SampleRow(RenderMaterialToPixels(matOff, w, h), w, h, 0.5f);
            Assert.Greater(coolMid.b, 0.85f, $"OFF branch should sample cool blue-cyan gradient, got {coolMid}");
            Assert.Less(coolMid.r, 0.10f, $"OFF branch should have low red, got {coolMid}");

            var matOn = Track(new Material(shader));
            matOn.EnableKeyword("_USE_WARM_GRAD");
            Color warmMid = SampleRow(RenderMaterialToPixels(matOn, w, h), w, h, 0.5f);
            Assert.Greater(warmMid.r, 0.85f, $"ON branch should sample warm red-yellow gradient, got {warmMid}");
            Assert.Less(warmMid.b, 0.10f, $"ON branch should have low blue, got {warmMid}");
        }

        [Test]
        public void BuiltInLit_CustomInterpolator_AndWorldNormal_CompileAndRender()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_ci_nws"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_nws"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""b_ci"" }, { ""m_Id"": ""n_ci"" }, { ""m_Id"": ""n_pnws"" },
        { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nws"" }, { ""m_Id"": ""b_smo"" }, { ""m_Id"": ""b_em"" }, { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_ci"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nws"" }, { ""m_Id"": ""b_smo"" }, { ""m_Id"": ""b_em"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ci"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_em"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pnws"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_nws"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInLitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector3ShaderProperty"", ""m_ObjectId"": ""p_nws"", ""m_Name"": ""WorldNormalOverride"", ""m_DefaultReferenceName"": ""_WorldNormalOverride"", ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 1.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pnws"", ""m_Property"": { ""m_Id"": ""p_nws"" }, ""m_Slots"": [ { ""m_Id"": ""spnws"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""spnws"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_ci"", ""m_SerializedDescriptor"": ""VertexDescription.CustomTint#3"", ""m_Slots"": [ { ""m_Id"": ""sbci"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbci"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.25, ""y"": 0.75, ""z"": 0.5 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomInterpolatorNode"", ""m_ObjectId"": ""n_ci"", ""customBlockNodeName"": ""CustomTint"", ""m_Slots"": [ { ""m_Id"": ""snci"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""snci"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.0, ""y"": 0.5, ""z"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nws"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalWS"", ""m_Slots"": [ { ""m_Id"": ""sbnws"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""sbnws"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_smo"", ""m_SerializedDescriptor"": ""SurfaceDescription.Smoothness"", ""m_Slots"": [ { ""m_Id"": ""sbsmo"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbsmo"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.5 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_em"", ""m_SerializedDescriptor"": ""SurfaceDescription.Emission"", ""m_Slots"": [ { ""m_Id"": ""sbem"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbem"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltInLit_CI", graphJson);
            StringAssert.Contains("sg_ci_CustomTint", src, "BuiltIn SubShader must emit custom interpolator varyings.");
            StringAssert.Contains("\"LightMode\" = \"ForwardBase\"", src, "BuiltInLit pass must declare LightMode=ForwardBase.");
            StringAssert.Contains("SafeNormalize(_WorldNormalOverride", src, "Connected SurfaceDescription.NormalWS must emit SafeNormalize on the world-space normal expression.");
            StringAssert.Contains("PositivePow(ndh, specPow)", src, "BuiltInLit specular highlight must use PositivePow to avoid NaN when ndh == 0.");
            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "BuiltInLit with CustomInterpolator + connected NormalWS must compile with 0 errors.");

            var mat = Track(new Material(shader));
            // 1. Normal facing light (+Z) => receives diffuse + specular on top of CustomInterpolator emission
            mat.SetVector("_WorldNormalOverride", new Vector4(0f, 0f, 1f, 0f));
            Color litPx = SampleRow(RenderMaterialToPixels(mat, 32, 32, lightPos: new Vector4(0, 0, 1, 0), lightColor: Color.white, ambientSky: Color.black), 32, 32, 0.5f);

            // 2. Normal facing away from light (-Z, ndl == 0 and ndh == 0) => zero direct lighting, zero NaN, pure CustomInterpolator emission (0.25, 0.75, 0.50)
            mat.SetVector("_WorldNormalOverride", new Vector4(0f, 0f, -1f, 0f));
            Color unlitPx = SampleRow(RenderMaterialToPixels(mat, 32, 32, lightPos: new Vector4(0, 0, 1, 0), lightColor: Color.white, ambientSky: Color.black), 32, 32, 0.5f);

            Assert.IsFalse(float.IsNaN(unlitPx.r) || float.IsNaN(unlitPx.g) || float.IsNaN(unlitPx.b), $"Back-lit NormalWS must not produce NaN: {unlitPx}");
            Assert.IsFalse(float.IsInfinity(unlitPx.r) || float.IsInfinity(unlitPx.g) || float.IsInfinity(unlitPx.b), $"Back-lit NormalWS must not produce Infinity: {unlitPx}");
            Assert.Greater(litPx.g, unlitPx.g + 0.4f, $"Front-facing NormalWS must receive directional lighting vs back-facing NormalWS (lit={litPx}, unlit={unlitPx})");
            Assert.That(unlitPx.r, Is.EqualTo(0.25f).Within(0.03f), $"CustomInterpolator R mismatch: {unlitPx}");
            Assert.That(unlitPx.g, Is.EqualTo(0.75f).Within(0.03f), $"CustomInterpolator G mismatch: {unlitPx}");
            Assert.That(unlitPx.b, Is.EqualTo(0.50f).Within(0.03f), $"CustomInterpolator B mismatch: {unlitPx}");
        }

        [Test]
        public void SampleGradient_NonGradientUpstreamInput_FallsBackSafelyWithoutCompileError()
        {
            // Regression test: connecting a non-Gradient (Float4) node into SampleGradient's Gradient slot
            // must not cast float4 into a fake ValueKind.Gradient; it must fall back to the default gradient cleanly.
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_bad_grad_in"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_col"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_col"" }, { ""m_Id"": ""n_sg"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_col"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"", ""m_ObjectId"": ""p_col"", ""m_Name"": ""NotAGradient"", ""m_DefaultReferenceName"": ""_NotAGradient"", ""m_Value"": { ""r"": 1.0, ""g"": 0.0, ""b"": 0.0, ""a"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_col"", ""m_Property"": { ""m_Id"": ""p_col"" }, ""m_Slots"": [ { ""m_Id"": ""scol0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""scol0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_sp"", ""m_Slots"": [ { ""m_Id"": ""ssp0"" }, { ""m_Id"": ""ssp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssp1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Gradient"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Time"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""Out"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltIn_NonGradInputFallback", graphJson);
            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Non-Gradient input wired to SampleGradient must fall back to default gradient with 0 HLSL errors.");

            const int w = 64, h = 16;
            Color[] px = RenderMaterialToPixels(Track(new Material(shader)), w, h);
            Color start = SampleRow(px, w, h, 0.02f);
            Color end = SampleRow(px, w, h, 0.98f);
            Assert.IsFalse(IsMagentaError(start), $"Fallback must not render magenta error shader: {start}");
            Assert.Less(start.r + start.g + start.b, 0.15f, $"Default fallback must start near black, got {start}");
            Assert.Greater(end.r, 0.9f, $"Default fallback must end near white, got {end}");
        }

        [Test]
        public void KeywordNode_UnconnectedInlineGradientSlots_PreservesGradientTypeAndSwitches()
        {
            // Regression test: Boolean KeywordNode with all-unconnected inline GradientInputMaterialSlots
            // must preserve ValueKind.Gradient and switch between the two inline gradients.
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_kw_inline_grad"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Keywords"": [ { ""m_Id"": ""kw_inline_warm"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_kw"" }, { ""m_Id"": ""n_sg"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_kw"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_inline_warm"", ""m_Name"": ""InlineWarm"", ""m_DefaultReferenceName"": ""_INLINE_WARM_GRAD"", ""m_KeywordType"": 0, ""m_KeywordDefinition"": 1, ""m_KeywordScope"": 0, ""m_KeywordStages"": 3 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_sp"", ""m_Slots"": [ { ""m_Id"": ""ssp0"" }, { ""m_Id"": ""ssp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssp1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.KeywordNode"", ""m_ObjectId"": ""n_kw"", ""m_Keyword"": { ""m_Id"": ""kw_inline_warm"" }, ""m_Slots"": [ { ""m_Id"": ""skw0"" }, { ""m_Id"": ""skw1"" }, { ""m_Id"": ""skw2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""skw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""skw1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""key0"": { ""r"": 1.0, ""g"": 0.1, ""b"": 0.0, ""a"": 1.0 }, ""key1"": { ""r"": 1.0, ""g"": 0.9, ""b"": 0.0, ""a"": 1.0 }, ""ctime0"": 0, ""ctime1"": 65535, ""atime0"": 0, ""atime1"": 65535, ""m_Mode"": 0, ""m_NumColorKeys"": 2, ""m_NumAlphaKeys"": 2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""skw2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": { ""key0"": { ""r"": 0.0, ""g"": 0.1, ""b"": 1.0, ""a"": 1.0 }, ""key1"": { ""r"": 0.0, ""g"": 0.9, ""b"": 1.0, ""a"": 1.0 }, ""ctime0"": 0, ""ctime1"": 65535, ""atime0"": 0, ""atime1"": 65535, ""m_Mode"": 0, ""m_NumColorKeys"": 2, ""m_NumAlphaKeys"": 2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltIn_KeywordInlineGrad", graphJson);
            StringAssert.Contains("Gradient ", src, "KeywordNode with unconnected inline Gradient slots must declare a Gradient temp.");
            var shader = Track(ShaderUtil.CreateShaderAsset(src));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "KeywordNode with unconnected inline Gradient slots must compile with 0 errors.");

            const int w = 64, h = 16;
            var matOff = Track(new Material(shader));
            matOff.DisableKeyword("_INLINE_WARM_GRAD");
            Color coolMid = SampleRow(RenderMaterialToPixels(matOff, w, h), w, h, 0.5f);
            Assert.Greater(coolMid.b, 0.85f, $"OFF branch should sample inline cool gradient, got {coolMid}");
            Assert.Less(coolMid.r, 0.10f, $"OFF branch should have low red, got {coolMid}");

            var matOn = Track(new Material(shader));
            matOn.EnableKeyword("_INLINE_WARM_GRAD");
            Color warmMid = SampleRow(RenderMaterialToPixels(matOn, w, h), w, h, 0.5f);
            Assert.Greater(warmMid.r, 0.85f, $"ON branch should sample inline warm gradient, got {warmMid}");
            Assert.Less(warmMid.b, 0.10f, $"ON branch should have low blue, got {warmMid}");
        }

        [Test]
        public void GradientShaderProperty_SingleKeyAndInnerClampedStops_EvaluatesCorrectly()
        {
            // 1. Single-key gradient (m_NumColorKeys=1, m_NumAlphaKeys=1) -> constant color across u in [0, 1]
            const string singleKeyJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_single_key"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_g"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_pg"" }, { ""m_Id"": ""n_sg"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pg"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientShaderProperty"", ""m_ObjectId"": ""p_g"", ""m_Name"": ""ConstGrad"", ""m_DefaultReferenceName"": ""_ConstGrad"", ""m_Value"": { ""key0"": { ""r"": 0.2, ""g"": 0.8, ""b"": 0.4, ""a"": 1.0 }, ""ctime0"": 32768, ""atime0"": 32768, ""m_Mode"": 0, ""m_NumColorKeys"": 1, ""m_NumAlphaKeys"": 1 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pg"", ""m_Property"": { ""m_Id"": ""p_g"" }, ""m_Slots"": [ { ""m_Id"": ""spg0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""spg0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_sp"", ""m_Slots"": [ { ""m_Id"": ""ssp0"" }, { ""m_Id"": ""ssp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssp1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            // 2. Inner-clamped 2-key gradient (stops at t=0.25 red, t=0.75 green)
            const string innerStopsJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_bi_inner_stops"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_g"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_pg"" }, { ""m_Id"": ""n_sg"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pg"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_bi"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget"", ""m_ObjectId"": ""t_bi"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_bi"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget"", ""m_ObjectId"": ""st_bi"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientShaderProperty"", ""m_ObjectId"": ""p_g"", ""m_Name"": ""InnerGrad"", ""m_DefaultReferenceName"": ""_InnerGrad"", ""m_Value"": { ""key0"": { ""r"": 1.0, ""g"": 0.0, ""b"": 0.0, ""a"": 1.0 }, ""key1"": { ""r"": 0.0, ""g"": 1.0, ""b"": 0.0, ""a"": 1.0 }, ""ctime0"": 16384, ""ctime1"": 49151, ""atime0"": 0, ""atime1"": 65535, ""m_Mode"": 0, ""m_NumColorKeys"": 2, ""m_NumAlphaKeys"": 2 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pg"", ""m_Property"": { ""m_Id"": ""p_g"" }, ""m_Slots"": [ { ""m_Id"": ""spg0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""spg0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_sp"", ""m_Slots"": [ { ""m_Id"": ""ssp0"" }, { ""m_Id"": ""ssp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssp1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            var singleShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltIn_GradSingleKey", singleKeyJson)));
            var innerShader = Track(ShaderUtil.CreateShaderAsset(
                ShaderGraphImporter.GenerateShaderSourceFromText("Shader Graphs/Test_BuiltIn_GradInnerStops", innerStopsJson)));
            Assert.IsFalse(ShaderUtil.ShaderHasError(singleShader), "1-key gradient must compile with 0 errors.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(innerShader), "Inner-clamped 2-key gradient must compile with 0 errors.");

            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            const int w = 128, h = 16;

            Color[] singlePx = RenderMaterialToPixels(Track(new Material(singleShader)), w, h);
            float expR = isLinear ? SrgbToLinear(0.2f) : 0.2f;
            float expG = isLinear ? SrgbToLinear(0.8f) : 0.8f;
            float expB = isLinear ? SrgbToLinear(0.4f) : 0.4f;
            foreach (float u in new[] { 0.05f, 0.50f, 0.95f })
            {
                Color got = SampleRow(singlePx, w, h, u);
                Assert.That(got.r, Is.EqualTo(expR).Within(0.025f), $"1-key gradient R at u={u}: {got}");
                Assert.That(got.g, Is.EqualTo(expG).Within(0.025f), $"1-key gradient G at u={u}: {got}");
                Assert.That(got.b, Is.EqualTo(expB).Within(0.025f), $"1-key gradient B at u={u}: {got}");
            }

            Color[] innerPx = RenderMaterialToPixels(Track(new Material(innerShader)), w, h);
            Color beforeStop = SampleRow(innerPx, w, h, 0.05f);
            Color midStop = SampleRow(innerPx, w, h, 0.50f);
            Color afterStop = SampleRow(innerPx, w, h, 0.95f);
            float expMid = isLinear ? SrgbToLinear(0.5f) : 0.5f;
            Assert.That(beforeStop.r, Is.EqualTo(1.0f).Within(0.025f), $"u<0.25 must clamp to red key: {beforeStop}");
            Assert.That(beforeStop.g, Is.EqualTo(0.0f).Within(0.025f), $"u<0.25 must clamp to red key: {beforeStop}");
            Assert.That(midStop.r, Is.EqualTo(expMid).Within(0.03f), $"u=0.50 must blend halfway between stops: {midStop}");
            Assert.That(midStop.g, Is.EqualTo(expMid).Within(0.03f), $"u=0.50 must blend halfway between stops: {midStop}");
            Assert.That(afterStop.r, Is.EqualTo(0.0f).Within(0.025f), $"u>0.75 must clamp to green key: {afterStop}");
            Assert.That(afterStop.g, Is.EqualTo(1.0f).Within(0.025f), $"u>0.75 must clamp to green key: {afterStop}");
        }

        [Test]
        public void PackageJson_DeclaresCoreRenderPipelineDependency()
        {
            var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unbound.shadergraph/package.json")
                      ?? UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.shadergraph/package.json");
            Assert.IsNotNull(pkg, "Must resolve shadergraph PackageInfo.");
            string pkgJsonPath = Path.Combine(pkg.resolvedPath, "package.json");
            Assert.IsTrue(File.Exists(pkgJsonPath), $"package.json must exist at {pkgJsonPath}");
            string text = File.ReadAllText(pkgJsonPath);
            bool hasDep = text.Contains("\"com.unbound.render-pipelines.core\"") ||
                          text.Contains("\"com.unity.render-pipelines.core\"");
            Assert.IsTrue(hasDep,
                "com.unbound.shadergraph package.json must declare dependency on com.unbound.render-pipelines.core.");
        }
    }
}
