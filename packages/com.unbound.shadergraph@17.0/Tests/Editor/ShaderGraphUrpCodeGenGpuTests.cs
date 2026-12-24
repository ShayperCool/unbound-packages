using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ShaderGraph;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.ShaderGraph.Tests
{
    public class ShaderGraphUrpCodeGenGpuTests
    {
        private readonly List<UnityEngine.Object> m_Owned = new List<UnityEngine.Object>();
        private string m_PrevPipeline;

        [SetUp]
        public void SetUp()
        {
            m_PrevPipeline = Shader.globalRenderPipeline;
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

        private static bool HasUrpShaders()
        {
            return Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null
                || Shader.Find("Universal Render Pipeline/Lit") != null;
        }

        private Mesh CreateQuadMesh(float halfSize = 0.5f)
        {
            var mesh = Track(new Mesh());
            mesh.vertices = new[]
            {
                new Vector3(-halfSize, -halfSize, 0f),
                new Vector3( halfSize, -halfSize, 0f),
                new Vector3( halfSize,  halfSize, 0f),
                new Vector3(-halfSize,  halfSize, 0f),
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
            mesh.colors = new[]
            {
                Color.white, Color.white, Color.white, Color.white,
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private Texture2D CreateSolidTexture(Color c)
        {
            var tex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = c;
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private Color ReadCenterPixel(RenderTexture rt, float u = 0.5f, float v = 0.5f)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readTex.Apply(false, false);
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (rt.width - 1)), 0, rt.width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(v * (rt.height - 1)), 0, rt.height - 1);
            Color c = readTex.GetPixel(x, y);
            UnityEngine.Object.DestroyImmediate(readTex);
            RenderTexture.active = prev;
            return c;
        }

        private Color[] ReadAllPixels(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readTex.Apply(false, false);
            Color[] pixels = readTex.GetPixels();
            UnityEngine.Object.DestroyImmediate(readTex);
            RenderTexture.active = prev;
            return pixels;
        }

        private static void ComputeRgbMaeAndMaxTile32(Color[] a, Color[] b, int width, int height, out float mae, out float maxTile32)
        {
            Assert.AreEqual(width * height, a.Length);
            Assert.AreEqual(width * height, b.Length);
            double sumAll = 0.0;
            for (int i = 0; i < a.Length; i++)
            {
                sumAll += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            }
            mae = (float)(sumAll / (a.Length * 3.0));

            maxTile32 = 0f;
            int tileSize = Math.Min(32, Math.Min(width, height));
            for (int ty = 0; ty <= height - tileSize; ty += tileSize)
            {
                for (int tx = 0; tx <= width - tileSize; tx += tileSize)
                {
                    double tileSum = 0.0;
                    for (int y = ty; y < ty + tileSize; y++)
                    {
                        int row = y * width;
                        for (int x = tx; x < tx + tileSize; x++)
                        {
                            int idx = row + x;
                            tileSum += Mathf.Abs(a[idx].r - b[idx].r)
                                     + Mathf.Abs(a[idx].g - b[idx].g)
                                     + Mathf.Abs(a[idx].b - b[idx].b);
                        }
                    }
                    float tileMae = (float)(tileSum / (tileSize * tileSize * 3.0));
                    if (tileMae > maxTile32) maxTile32 = tileMae;
                }
            }
        }

        private static string BuildUrp3dLitTriplanarGraphJson()
        {
            return @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_triplanar"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [
        { ""m_Id"": ""prop_tex"" },
        { ""m_Id"": ""prop_tint"" }
    ],
    ""m_Nodes"": [
        { ""m_Id"": ""node_prop_tex"" },
        { ""m_Id"": ""node_prop_tint"" },
        { ""m_Id"": ""node_triplanar"" },
        { ""m_Id"": ""node_mul"" },
        { ""m_Id"": ""blk_basecolor"" },
        { ""m_Id"": ""blk_smoothness"" },
        { ""m_Id"": ""blk_metallic"" },
        { ""m_Id"": ""blk_occlusion"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": {
        ""m_Blocks"": [
            { ""m_Id"": ""blk_basecolor"" },
            { ""m_Id"": ""blk_smoothness"" },
            { ""m_Id"": ""blk_metallic"" },
            { ""m_Id"": ""blk_occlusion"" }
        ]
    },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_prop_tex"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_triplanar"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_triplanar"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_mul"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_prop_tint"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_mul"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_mul"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_basecolor"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""tgt_urp"" } ]
}

{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""tgt_urp"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""sub_lit"" },
    ""m_SurfaceType"": 0,
    ""m_RenderFace"": 0,
    ""m_AlphaClip"": false
}

{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"",
    ""m_ObjectId"": ""sub_lit"",
    ""m_WorkflowMode"": 1
}

{
    ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"",
    ""m_ObjectId"": ""prop_tex"",
    ""m_Name"": ""FloorMap"",
    ""m_DefaultReferenceName"": ""_FloorMap"",
    ""m_GeneratePropertyBlock"": true
}

{
    ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"",
    ""m_ObjectId"": ""prop_tint"",
    ""m_Name"": ""Tint"",
    ""m_DefaultReferenceName"": ""_Tint"",
    ""m_GeneratePropertyBlock"": true,
    ""m_Value"": { ""r"": 1.0, ""g"": 1.0, ""b"": 1.0, ""a"": 1.0 }
}

{
    ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"",
    ""m_ObjectId"": ""node_prop_tex"",
    ""m_Property"": { ""m_Id"": ""prop_tex"" },
    ""m_Slots"": [ { ""m_Id"": ""slot_ptex_0"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""slot_ptex_0"", ""m_Id"": 0, ""m_SlotType"": 1 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"",
    ""m_ObjectId"": ""node_prop_tint"",
    ""m_Property"": { ""m_Id"": ""prop_tint"" },
    ""m_Slots"": [ { ""m_Id"": ""slot_ptint_0"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""slot_ptint_0"", ""m_Id"": 0, ""m_SlotType"": 1 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.TriplanarNode"",
    ""m_ObjectId"": ""node_triplanar"",
    ""m_TextureType"": 0,
    ""m_Slots"": [
        { ""m_Id"": ""slot_tp_0"" },
        { ""m_Id"": ""slot_tp_1"" },
        { ""m_Id"": ""slot_tp_5"" },
        { ""m_Id"": ""slot_tp_6"" }
    ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""slot_tp_0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""slot_tp_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""slot_tp_5"", ""m_Id"": 5, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""slot_tp_6"", ""m_Id"": 6, ""m_SlotType"": 0, ""m_Value"": 1.0 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"",
    ""m_ObjectId"": ""node_mul"",
    ""m_Slots"": [
        { ""m_Id"": ""slot_mul_0"" },
        { ""m_Id"": ""slot_mul_1"" },
        { ""m_Id"": ""slot_mul_2"" }
    ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slot_mul_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slot_mul_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slot_mul_2"", ""m_Id"": 2, ""m_SlotType"": 1 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"",
    ""m_ObjectId"": ""blk_basecolor"",
    ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"",
    ""m_Slots"": [ { ""m_Id"": ""slot_bc"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""slot_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.5, ""y"": 0.5, ""z"": 0.5 } }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"",
    ""m_ObjectId"": ""blk_smoothness"",
    ""m_SerializedDescriptor"": ""SurfaceDescription.Smoothness"",
    ""m_Slots"": [ { ""m_Id"": ""slot_sm"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""slot_sm"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.65 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"",
    ""m_ObjectId"": ""blk_metallic"",
    ""m_SerializedDescriptor"": ""SurfaceDescription.Metallic"",
    ""m_Slots"": [ { ""m_Id"": ""slot_mt"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""slot_mt"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.1 }

{
    ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"",
    ""m_ObjectId"": ""blk_occlusion"",
    ""m_SerializedDescriptor"": ""SurfaceDescription.Occlusion"",
    ""m_Slots"": [ { ""m_Id"": ""slot_oc"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""slot_oc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
        }

        private static string BuildUrp2dSpriteLitDisplacedGraphJson()
        {
            return @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_sprite2d"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [
        { ""m_Id"": ""prop_maintex"" },
        { ""m_Id"": ""prop_offset"" }
    ],
    ""m_Nodes"": [
        { ""m_Id"": ""node_maintex"" },
        { ""m_Id"": ""node_offset"" },
        { ""m_Id"": ""node_pos"" },
        { ""m_Id"": ""node_add"" },
        { ""m_Id"": ""node_sample"" },
        { ""m_Id"": ""blk_vpos"" },
        { ""m_Id"": ""blk_base"" },
        { ""m_Id"": ""blk_alpha"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""blk_vpos"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""blk_base"" }, { ""m_Id"": ""blk_alpha"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_offset"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_vpos"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_maintex"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_sample"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_sample"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_base"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_sample"" }, ""m_SlotId"": 7 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_alpha"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""tgt_urp2d"" } ]
}

{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""tgt_urp2d"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""sub_sprite"" }
}

{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"",
    ""m_ObjectId"": ""sub_sprite""
}

{
    ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"",
    ""m_ObjectId"": ""prop_maintex"",
    ""m_Name"": ""MainTex"",
    ""m_DefaultReferenceName"": ""_MainTex"",
    ""m_GeneratePropertyBlock"": true
}

{
    ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector3ShaderProperty"",
    ""m_ObjectId"": ""prop_offset"",
    ""m_Name"": ""Offset"",
    ""m_DefaultReferenceName"": ""_Offset"",
    ""m_GeneratePropertyBlock"": true,
    ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 }
}

{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""node_maintex"", ""m_Property"": { ""m_Id"": ""prop_maintex"" }, ""m_Slots"": [ { ""m_Id"": ""s_mt_0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_mt_0"", ""m_Id"": 0, ""m_SlotType"": 1 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""node_offset"", ""m_Property"": { ""m_Id"": ""prop_offset"" }, ""m_Slots"": [ { ""m_Id"": ""s_off_0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_off_0"", ""m_Id"": 0, ""m_SlotType"": 1 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""node_pos"", ""m_Space"": 0, ""m_Slots"": [ { ""m_Id"": ""s_pos_0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_pos_0"", ""m_Id"": 0, ""m_SlotType"": 1 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""node_add"", ""m_Slots"": [ { ""m_Id"": ""s_add_0"" }, { ""m_Id"": ""s_add_1"" }, { ""m_Id"": ""s_add_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_add_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_add_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_add_2"", ""m_Id"": 2, ""m_SlotType"": 1 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""node_sample"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""s_sm_0"" }, { ""m_Id"": ""s_sm_1"" }, { ""m_Id"": ""s_sm_2"" }, { ""m_Id"": ""s_sm_7"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_sm_0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""s_sm_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""s_sm_2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Channel"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_sm_7"", ""m_Id"": 7, ""m_SlotType"": 1 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""blk_vpos"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""s_bvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""s_bvp"", ""m_Id"": 0, ""m_SlotType"": 0 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""blk_base"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""s_bbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bbc"", ""m_Id"": 0, ""m_SlotType"": 0 }

{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""blk_alpha"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""s_bal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_bal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
        }

        [Test]
        public void Urp3dLitTriplanarGraph_ForwardAndDeferredGpuReadback_RendersLitTexturedNotBlack()
        {
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_TriplanarLit", BuildUrp3dLitTriplanarGraphJson());
            Assert.IsNotNull(src);
            StringAssert.Contains("\"RenderPipeline\" = \"UniversalPipeline\"", src);
            StringAssert.Contains("\"LightMode\" = \"UniversalForward\"", src);
            StringAssert.Contains("\"LightMode\" = \"UniversalGBuffer\"", src);
            StringAssert.Contains("\"LightMode\" = \"ShadowCaster\"", src);
            StringAssert.Contains("\"LightMode\" = \"DepthOnly\"", src);
            StringAssert.Contains("\"LightMode\" = \"DepthNormals\"", src);
            StringAssert.Contains("UniversalFragmentPBR", src);
            StringAssert.Contains("UniversalFragmentGBuffer", src);
            StringAssert.Contains("FallBack \"Hidden/Universal Render Pipeline/FallbackError\"", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Generated 3D URP Lit Triplanar shader must compile with 0 errors.");

            var mat = Track(new Material(shader));
            mat.SetTexture("_FloorMap", CreateSolidTexture(new Color(0.25f, 0.85f, 0.40f, 1.0f)));
            mat.SetColor("_Tint", Color.white);

            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            // 1. Forward pass (pass 0 = UniversalForward)
            var fwdRt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            fwdRt.Create();
            using (var cmd = new CommandBuffer())
            {
                // Angle light away from the head-on N=L=V mirror specular spike so LDR ARGB32 does not saturate to white.
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0.6f, 0.6f, 0.529f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1.0f, 1.0f, 1.0f, 1.0f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1.0f));
                cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                cmd.SetRenderTarget(fwdRt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color fwdPixel = ReadCenterPixel(fwdRt);
            Assert.Greater(fwdPixel.g, 0.25f, $"Forward URP Lit Triplanar pixel must be lit & textured green, got {fwdPixel}");
            Assert.Greater(fwdPixel.g, fwdPixel.r + 0.1f, $"Forward pixel green channel must dominate red, got {fwdPixel}");

            // 2. Deferred GBuffer pass (pass 1 = UniversalGBuffer)
            var gb0 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            var gb1 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            var gb2 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            var gb3 = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            gb0.Create(); gb1.Create(); gb2.Create(); gb3.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(new RenderTargetIdentifier[] { gb0, gb1, gb2, gb3 }, gb3.depthBuffer);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color gb0Pixel = ReadCenterPixel(gb0);
            Color gb2Pixel = ReadCenterPixel(gb2);
            Assert.Greater(gb0Pixel.g, 0.20f, $"Deferred GBuffer0 diffuse must contain textured green albedo, got {gb0Pixel}");
            Assert.Greater(gb2Pixel.a, 0.45f, $"Deferred GBuffer2 alpha must encode smoothness ~0.65, got {gb2Pixel}");
        }

        [Test]
        public void Urp2dSpriteLitGraph_WithVertexDisplacement_Universal2dPassRendersDisplacedSprite()
        {
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_Sprite2DLit", BuildUrp2dSpriteLitDisplacedGraphJson());
            Assert.IsNotNull(src);
            StringAssert.Contains("\"RenderPipeline\" = \"UniversalPipeline\"", src);
            StringAssert.Contains("\"LightMode\" = \"Universal2D\"", src);
            StringAssert.Contains("CombinedShapeLightShared", src);
            StringAssert.Contains("\"LightMode\" = \"NormalsRendering\"", src);
            StringAssert.Contains("\"LightMode\" = \"UniversalForward\"", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Generated 2D URP SpriteLit shader must compile with 0 errors.");

            var mat = Track(new Material(shader));
            mat.SetTexture("_MainTex", CreateSolidTexture(new Color(0.95f, 0.45f, 0.10f, 1.0f)));
            mat.SetVector("_Offset", new Vector4(0.55f, 0f, 0f, 0f));

            var mesh = CreateQuadMesh(0.35f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            var rt = Track(new RenderTexture(64, 64, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetGlobalFloat("_HDREmulationScale", 1.0f);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, new Color(0.05f, 0.05f, 0.15f, 1.0f));
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            // Displaced right side (x ~ +0.55 -> u ~ 0.78) must be bright orange sprite, NOT invisible!
            Color displacedPixel = ReadCenterPixel(rt, 0.78f, 0.5f);
            // Undisplaced left side (x ~ -0.55 -> u ~ 0.22) must remain background blue clear color!
            Color emptyLeftPixel = ReadCenterPixel(rt, 0.22f, 0.5f);

            Assert.Greater(displacedPixel.r, 0.70f, $"Displaced 2D SpriteLit pixel must be visible bright orange, got {displacedPixel}");
            Assert.Less(emptyLeftPixel.r, 0.20f, $"Left side outside displaced sprite must remain clear background, got {emptyLeftPixel}");
        }

        [Test]
        public void UrpShaderGraph_UnderBuiltInRenderPipeline_RejectedViaRenderPipelineTag()
        {
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_UrpOnly", BuildUrp3dLitTriplanarGraphJson());
            Assert.IsNotNull(src);
            StringAssert.Contains("\"RenderPipeline\" = \"UniversalPipeline\"", src);
            StringAssert.Contains("FallBack \"Hidden/Universal Render Pipeline/FallbackError\"", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            // Switch active pipeline to Built-in RP (empty tag) and render via a real Built-in Camera + MeshRenderer
            var prevDefaultRp = GraphicsSettings.defaultRenderPipeline;
            var prevQualityRp = QualitySettings.renderPipeline;
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            Shader.globalRenderPipeline = "";
            try
            {
                var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
                Assert.IsNotNull(shader);
                var mat = Track(new Material(shader));
                mat.SetTexture("_FloorMap", CreateSolidTexture(new Color(0.10f, 0.90f, 0.10f, 1.0f)));
                mat.SetColor("_Tint", Color.white);

                var quadGo = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
                quadGo.name = "SG_UrpOnlyQuad";
                quadGo.transform.position = Vector3.zero;
                quadGo.transform.localScale = new Vector3(2f, 2f, 1f);
                quadGo.GetComponent<MeshRenderer>().sharedMaterial = mat;

                var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
                rt.Create();

                var camGo = Track(new GameObject("SG_BuiltInCam"));
                camGo.transform.position = new Vector3(0f, 0f, -2f);
                camGo.transform.LookAt(Vector3.zero);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 0.5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0.2f, 1f);
                cam.targetTexture = rt;
                cam.Render();

                Color pixel = ReadCenterPixel(rt);
                // Under Built-in RP, the URP SubShader MUST be rejected via RenderPipeline="UniversalPipeline" -> error shader magenta (1, 0, 1), NEVER green!
                Assert.Less(pixel.g, 0.15f, $"URP ShaderGraph must NOT execute its UniversalPipeline SubShader under Built-in RP (got pixel {pixel}).");
                Assert.Greater(pixel.r, 0.80f, $"Rejected URP ShaderGraph under Built-in RP must render FallbackError/InternalErrorShader magenta, got {pixel}.");
                Assert.Greater(pixel.b, 0.80f, $"Rejected URP ShaderGraph under Built-in RP must render FallbackError/InternalErrorShader magenta, got {pixel}.");
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = prevDefaultRp;
                QualitySettings.renderPipeline = prevQualityRp;
            }
        }

        [Test]
        public void Urp2dWaterGraph_CameraSortingLayerTexture_RendersBoundGlobalBufferNotInvisible()
        {
            const string waterJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_water2d"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""prop_cslt"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""node_cslt"" },
        { ""m_Id"": ""node_samp"" },
        { ""m_Id"": ""blk_bc"" },
        { ""m_Id"": ""blk_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""blk_bc"" }, { ""m_Id"": ""blk_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_cslt"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""node_samp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""node_samp"" }, ""m_SlotId"": 7 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""blk_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""tgt_w"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""tgt_w"", ""m_ActiveSubTarget"": { ""m_Id"": ""sub_w"" } }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteUnlitSubTarget"", ""m_ObjectId"": ""sub_w"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""prop_cslt"", ""m_Name"": ""CameraSortingLayerTexture"", ""m_OverrideReferenceName"": ""_CameraSortingLayerTexture"", ""m_GeneratePropertyBlock"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""node_cslt"", ""m_Property"": { ""m_Id"": ""prop_cslt"" }, ""m_Slots"": [ { ""m_Id"": ""sw0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""node_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""sws0"" }, { ""m_Id"": ""sws1"" }, { ""m_Id"": ""sws2"" }, { ""m_Id"": ""sws7"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sws0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sws1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""sws2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sws7"", ""m_Id"": 7, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""blk_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""swb0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""swb0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""blk_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""swa0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""swa0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_Water2D", waterJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("\"LightMode\" = \"Universal2D\"", src);
            StringAssert.Contains("#if !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED)", src,
                "2D passes must guard _CameraSortingLayerTexture with !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED) so it compiles against both Unity URP and Unbound URP 2D LightingUtility.hlsl.");
            int guardIdx = src.IndexOf("#if !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED)", StringComparison.Ordinal);
            int texIdx = src.IndexOf("TEXTURE2D(_CameraSortingLayerTexture);", guardIdx, StringComparison.Ordinal);
            Assert.Greater(texIdx, guardIdx, "TEXTURE2D(_CameraSortingLayerTexture) must appear inside the !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED) guard.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "2D Water ShaderGraph sampling _CameraSortingLayerTexture must compile cleanly.");

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var waterTex = CreateSolidTexture(new Color(0.15f, 0.65f, 0.90f, 1.0f));

            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalTexture("_CameraSortingLayerTexture", waterTex);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            Color pixel = ReadCenterPixel(rt);
            Assert.Greater(pixel.b, 0.70f, $"2D Water ShaderGraph must sample bound _CameraSortingLayerTexture (blue water), got {pixel}");
            Assert.Greater(pixel.a, 0.80f, $"2D Water pixel must be visible (alpha > 0.8), got {pixel}");
        }

        [Test]
        public void Urp2dSpriteLitGraph_OutputSpaceObjectWithTimeSinAnd3dTargetDefaults_RendersVisibleAtOffsetWorldPos()
        {
            // Regression for 2D foliage/crop ShaderGraphs (PositionNode m_OutputSpace=0 Object + Time/Sin displacement + UniversalTarget 3D defaults):
            // 1. PositionNode serializes m_OutputSpace (NOT m_Space); misreading it as World Space double-transforms offset sprites off-screen.
            // 2. UniversalTarget serializes m_SurfaceType=0, m_RenderFace=2 (Cull Back), m_ZWriteControl=0 even on SpriteLit; 2D sprites must force Transparent, Cull Off, ZWrite Off.
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_moveverts"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_tex"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" },
        { ""m_Id"": ""n_time"" },
        { ""m_Id"": ""n_sin"" },
        { ""m_Id"": ""n_amp"" },
        { ""m_Id"": ""n_mul"" },
        { ""m_Id"": ""n_comb"" },
        { ""m_Id"": ""n_add"" },
        { ""m_Id"": ""n_ptex"" },
        { ""m_Id"": ""n_samp"" },
        { ""m_Id"": ""b_vpos"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vpos"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sin"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sin"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_amp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 5 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vpos"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ptex"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 7 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""t_urp"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""t_sub"" },
    ""m_SurfaceType"": 0,
    ""m_RenderFace"": 2,
    ""m_ZWriteControl"": 0,
    ""m_AlphaClip"": false
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"", ""m_ObjectId"": ""t_sub"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_tex"", ""m_Name"": ""MainTex"", ""m_DefaultReferenceName"": ""_MainTex"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_ptex"", ""m_Property"": { ""m_Id"": ""p_tex"" }, ""m_Slots"": [ { ""m_Id"": ""s_pt0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_pt0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ { ""m_Id"": ""s_pos0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_pos0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TimeNode"", ""m_ObjectId"": ""n_time"", ""m_Slots"": [ { ""m_Id"": ""s_tm0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_tm0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SineNode"", ""m_ObjectId"": ""n_sin"", ""m_Slots"": [ { ""m_Id"": ""s_sn0"" }, { ""m_Id"": ""s_sn1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_sn0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_sn1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1Node"", ""m_ObjectId"": ""n_amp"", ""m_Slots"": [ { ""m_Id"": ""s_v1_0"" }, { ""m_Id"": ""s_v1_1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_v1_0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_v1_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.05 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_mul"", ""m_Slots"": [ { ""m_Id"": ""s_m0"" }, { ""m_Id"": ""s_m1"" }, { ""m_Id"": ""s_m2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_m0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_m1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_m2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_comb"", ""m_Slots"": [ { ""m_Id"": ""s_c0"" }, { ""m_Id"": ""s_c1"" }, { ""m_Id"": ""s_c2"" }, { ""m_Id"": ""s_c5"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_c0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_c1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_c2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_c5"", ""m_Id"": 5, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""s_a0"" }, { ""m_Id"": ""s_a1"" }, { ""m_Id"": ""s_a2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_a0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_a1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""s_a2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""s_sm0"" }, { ""m_Id"": ""s_sm1"" }, { ""m_Id"": ""s_sm2"" }, { ""m_Id"": ""s_sm7"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_sm0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""s_sm1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""s_sm2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_sm7"", ""m_Id"": 7, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vpos"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""sb_vp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sb_vp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sb_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sb_bc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sb_al"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sb_al"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_MoveVertices2D", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("\"Queue\" = \"Transparent\"", src, "SpriteLit must force Queue=Transparent even when UniversalTarget serializes m_SurfaceType=0.");
            StringAssert.Contains("Cull Off", src, "SpriteLit must force Cull Off even when UniversalTarget serializes m_RenderFace=2.");
            StringAssert.Contains("ZWrite Off", src, "SpriteLit must force ZWrite Off even when UniversalTarget serializes m_ZWriteControl=0.");
            StringAssert.Contains("ZTest LEqual", src);
            StringAssert.Contains("0.05", src, "Unconnected Vector1Node must emit its slot 1 m_Value (0.05), not 0.0.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "2D MoveVertices ShaderGraph must compile cleanly.");

            var mat = Track(new Material(shader));
            mat.SetTexture("_MainTex", CreateSolidTexture(new Color(0.15f, 0.90f, 0.25f, 1.0f)));

            var mesh = CreateQuadMesh(0.75f);
            // Place sprite far from world origin (10, 5, 0) AND flip X scale (-1) to catch BOTH double-world-transform AND accidental Cull Back!
            var model = Matrix4x4.TRS(new Vector3(10f, 5f, 0f), Quaternion.identity, new Vector3(-1f, 1f, 1f));
            var view = Matrix4x4.Translate(new Vector3(-10f, -5f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            var rt = Track(new RenderTexture(64, 64, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetGlobalFloat("_HDREmulationScale", 1.0f);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, new Color(0.10f, 0.05f, 0.15f, 1.0f));
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, model, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            Color center = ReadCenterPixel(rt, 0.5f, 0.5f);
            Assert.Greater(center.g, 0.70f, $"2D SpriteLit with Object-space PositionNode at world (10,5,0) & flipped X scale must render visible green (not off-screen or culled), got {center}");
        }

        [Test]
        public void Urp2dWaterGraph_UniversalTarget3dDefaultsAndUnconnectedAlpha_ForcesTransparentAndRendersVisible()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_water_3ddef"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_cslt"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_cslt"" },
        { ""m_Id"": ""n_samp"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cslt"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_w"" } ]
}
{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""t_w"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""s_w"" },
    ""m_SurfaceType"": 0,
    ""m_RenderFace"": 2,
    ""m_ZWriteControl"": 0
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteUnlitSubTarget"", ""m_ObjectId"": ""s_w"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_cslt"", ""m_Name"": ""CameraSortingLayerTexture"", ""m_OverrideReferenceName"": ""_CameraSortingLayerTexture"", ""m_GeneratePropertyBlock"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_cslt"", ""m_Property"": { ""m_Id"": ""p_cslt"" }, ""m_Slots"": [ { ""m_Id"": ""sw0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""sws0"" }, { ""m_Id"": ""sws1"" }, { ""m_Id"": ""sws2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sws0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sws1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""sws2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""swb0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""swb0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""swa0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""swa0"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_Water2D_3DDefaults", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("\"Queue\" = \"Transparent\"", src, "SpriteUnlit water graph must force Queue=Transparent so _CameraSortingLayerTexture is captured first.");
            StringAssert.Contains("Cull Off", src);
            StringAssert.Contains("ZWrite Off", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "2D Water ShaderGraph with 3D target defaults and unconnected Alpha must compile cleanly.");

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var waterTex = CreateSolidTexture(new Color(0.10f, 0.75f, 0.95f, 1.0f));

            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalTexture("_CameraSortingLayerTexture", waterTex);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            Color pixel = ReadCenterPixel(rt);
            Assert.Greater(pixel.b, 0.75f, $"2D Water graph with unconnected Alpha block must default Alpha=1.0 and render visible cyan-blue, got {pixel}");
            Assert.Greater(pixel.a, 0.85f, $"2D Water alpha must default to 1.0 when Alpha block has no explicit m_Value, got {pixel}");
        }

        [Test]
        public void Urp3dLitGraph_CustomFunctionStringAndFile_Fresnel_Gradient_VectorMath_Skinning_CompilesAndRendersLit()
        {
            // Regression for 3D Ghost/Toon/SpeedTree graphs:
            // CustomFunctionNode (both String with $precision and File mode with _half signature), FresnelNode, SampleGradientNode,
            // Power/Divide on float3, Vector1Node constant slot, BranchOnInputConnectionNode, LinearBlendSkinningNode, m_AllowMaterialOverride.
            string hlslAssetPath = "Assets/__SG_TestCustomFuncHalf.hlsl";
            string hlslGuid = string.Empty;
            bool createdHlsl = false;
            try
            {
                if (System.IO.Directory.Exists("Assets"))
                {
                    System.IO.File.WriteAllText(hlslAssetPath,
                        "void BoostColor_half(half3 InCol, half Gain, out half3 OutCol)\n{\n    OutCol = saturate(InCol * Gain);\n}\n");
                    AssetDatabase.ImportAsset(hlslAssetPath, ImportAssetOptions.ForceSynchronousImport);
                    hlslGuid = AssetDatabase.AssetPathToGUID(hlslAssetPath) ?? string.Empty;
                    createdHlsl = true;
                }

                string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_ghost_combo"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [
        { ""m_Id"": ""p_base"" }
    ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_skin"" },
        { ""m_Id"": ""b_vpos"" },
        { ""m_Id"": ""n_pbase"" },
        { ""m_Id"": ""n_cf_str"" },
        { ""m_Id"": ""n_cf_file"" },
        { ""m_Id"": ""n_grad"" },
        { ""m_Id"": ""n_sgrad"" },
        { ""m_Id"": ""n_fresnel"" },
        { ""m_Id"": ""n_pow"" },
        { ""m_Id"": ""n_div"" },
        { ""m_Id"": ""n_v1"" },
        { ""m_Id"": ""n_branch"" },
        { ""m_Id"": ""n_add"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_em"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vpos"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_em"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_skin"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vpos"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pbase"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf_str"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf_str"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_pow"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pow"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_div"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_v1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_div"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_div"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf_file"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_grad"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_fresnel"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf_file"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_branch"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_branch"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_em"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""t_urp"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""t_lit"" },
    ""m_SurfaceType"": 0,
    ""m_RenderFace"": 0,
    ""m_AlphaClip"": false,
    ""m_AllowMaterialOverride"": true
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""t_lit"", ""m_WorkflowMode"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"", ""m_ObjectId"": ""p_base"", ""m_Name"": ""BaseColor"", ""m_DefaultReferenceName"": ""_BaseColor"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""r"": 0.9, ""g"": 0.3, ""b"": 0.2, ""a"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pbase"", ""m_Property"": { ""m_Id"": ""p_base"" }, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.LinearBlendSkinningNode"", ""m_ObjectId"": ""n_skin"", ""m_Slots"": [ { ""m_Id"": ""sk0"" }, { ""m_Id"": ""sk3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sk0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sk3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vpos"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""sbvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sbvp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{
    ""m_Type"": ""UnityEditor.ShaderGraph.CustomFunctionNode"",
    ""m_ObjectId"": ""n_cf_str"",
    ""m_SourceType"": 1,
    ""m_FunctionName"": ""TintPrecision"",
    ""m_FunctionBody"": ""$precision3 tmp = saturate(InCol * 1.1); OutCol = tmp;"",
    ""m_Slots"": [ { ""m_Id"": ""cfs0"" }, { ""m_Id"": ""cfs1"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""cfs0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""InCol"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""cfs1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""OutCol"" }
{
    ""m_Type"": ""UnityEditor.ShaderGraph.CustomFunctionNode"",
    ""m_ObjectId"": ""n_cf_file"",
    ""m_SourceType"": 0,
    ""m_FunctionName"": ""BoostColor"",
    ""m_FunctionSource"": """ + hlslGuid + @""",
    ""m_Slots"": [ { ""m_Id"": ""cff0"" }, { ""m_Id"": ""cff1"" }, { ""m_Id"": ""cff2"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""cff0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""InCol"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""cff1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Gain"", ""m_Value"": 1.25 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""cff2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""OutCol"" }
{
    ""m_Type"": ""UnityEditor.ShaderGraph.GradientNode"",
    ""m_ObjectId"": ""n_grad"",
    ""m_Gradient"": {
        ""m_Mode"": 0,
        ""m_ColorKeys"": [
            { ""color"": { ""r"": 0.1, ""g"": 0.2, ""b"": 0.8, ""a"": 1.0 }, ""time"": 0.0 },
            { ""color"": { ""r"": 0.9, ""g"": 0.8, ""b"": 0.2, ""a"": 1.0 }, ""time"": 1.0 }
        ],
        ""m_AlphaKeys"": [ { ""alpha"": 1.0, ""time"": 0.0 }, { ""alpha"": 1.0, ""time"": 1.0 } ]
    },
    ""m_Slots"": [ { ""m_Id"": ""sgr0"" } ]
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""sgr0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradientNode"", ""m_ObjectId"": ""n_sgrad"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 0.5 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.FresnelNode"", ""m_ObjectId"": ""n_fresnel"", ""m_Slots"": [ { ""m_Id"": ""sfr0"" }, { ""m_Id"": ""sfr1"" }, { ""m_Id"": ""sfr2"" }, { ""m_Id"": ""sfr3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""sfr0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ViewDirectionMaterialSlot"", ""m_ObjectId"": ""sfr1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sfr2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 2.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sfr3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PowerNode"", ""m_ObjectId"": ""n_pow"", ""m_Slots"": [ { ""m_Id"": ""spw0"" }, { ""m_Id"": ""spw1"" }, { ""m_Id"": ""spw2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""spw0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""spw1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""spw2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1Node"", ""m_ObjectId"": ""n_v1"", ""m_Slots"": [ { ""m_Id"": ""sv10"" }, { ""m_Id"": ""sv11"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv10"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv11"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 1.5 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DivideNode"", ""m_ObjectId"": ""n_div"", ""m_Slots"": [ { ""m_Id"": ""sdv0"" }, { ""m_Id"": ""sdv1"" }, { ""m_Id"": ""sdv2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sdv0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sdv1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sdv2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BranchOnInputConnectionNode"", ""m_ObjectId"": ""n_branch"", ""m_Slots"": [ { ""m_Id"": ""sbr0"" }, { ""m_Id"": ""sbr1"" }, { ""m_Id"": ""sbr2"" }, { ""m_Id"": ""sbr3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sbr0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sbr1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sbr2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sbr3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""sad0"" }, { ""m_Id"": ""sad1"" }, { ""m_Id"": ""sad2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sad0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sad1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sad2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_em"", ""m_SerializedDescriptor"": ""SurfaceDescription.Emission"", ""m_Slots"": [ { ""m_Id"": ""sbem"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbem"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
                string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_GhostCombo", graphJson);
                Assert.IsNotNull(src);
                StringAssert.Contains("SG_SampleGradient", src);
                StringAssert.Contains("sg_cf_TintPrecision", src);
                StringAssert.DoesNotContain("$precision", src);
                StringAssert.Contains("Cull [_Cull]", src, "m_AllowMaterialOverride=true must emit material-overridable Cull [_Cull].");
                if (!string.IsNullOrEmpty(hlslGuid))
                    StringAssert.Contains("BoostColor_half(", src, "File-mode CustomFunctionNode must call BoostColor_half from the referenced .hlsl file.");

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
                Assert.IsNotNull(shader);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "3D URP Lit graph with CustomFunction (String + _half File) + Fresnel + Gradient + vector math + skinning must compile with 0 errors.");

                var mat = Track(new Material(shader));
                mat.SetColor("_BaseColor", new Color(0.9f, 0.3f, 0.2f, 1.0f));
                var mesh = CreateQuadMesh(1.0f);
                var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
                var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

                var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
                rt.Create();
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                    cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                    cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.3f, 0.3f, 0.3f, 1f));
                    cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }

                Color pixel = ReadCenterPixel(rt);
                Assert.Greater(pixel.r + pixel.g + pixel.b, 0.45f, $"3D CustomFunction + Gradient + Fresnel shader must render visible lit output, got {pixel}");
            }
            finally
            {
                if (createdHlsl)
                {
                    AssetDatabase.DeleteAsset(hlslAssetPath);
                    if (System.IO.File.Exists(hlslAssetPath))
                        System.IO.File.Delete(hlslAssetPath);
                }
            }
        }

        [Test]
        public void UrpFullscreenHeightFogGraph_SceneDepthAndBlitSource_DrawProceduralAndBlitGpuReadback()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_heightfog"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [
        { ""m_Id"": ""p_fogcol"" },
        { ""m_Id"": ""p_fogamt"" }
    ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_buf"" },
        { ""m_Id"": ""n_depth"" },
        { ""m_Id"": ""n_fogcol"" },
        { ""m_Id"": ""n_fogamt"" },
        { ""m_Id"": ""n_max"" },
        { ""m_Id"": ""n_lerp"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_depth"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_max"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_fogamt"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_max"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_buf"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_lerp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_fogcol"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_lerp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_max"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_lerp"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_lerp"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"",
    ""m_ObjectId"": ""t_urp"",
    ""m_ActiveSubTarget"": { ""m_Id"": ""t_fs"" }
}
{
    ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalFullscreenSubTarget"",
    ""m_ObjectId"": ""t_fs"",
    ""m_FullscreenData"": { ""m_Id"": ""fs_data"" }
}
{
    ""m_Type"": ""UnityEditor.Rendering.Fullscreen.ShaderGraph.FullscreenData"",
    ""m_ObjectId"": ""fs_data"",
    ""m_BlendMode"": 1,
    ""m_DepthWrite"": false
}
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"", ""m_ObjectId"": ""p_fogcol"", ""m_Name"": ""FogColor"", ""m_DefaultReferenceName"": ""_FogColor"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""r"": 0.0, ""g"": 0.2, ""b"": 1.0, ""a"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty"", ""m_ObjectId"": ""p_fogamt"", ""m_Name"": ""FogAmount"", ""m_DefaultReferenceName"": ""_FogAmount"", ""m_GeneratePropertyBlock"": true, ""m_Value"": 0.5 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_fogcol"", ""m_Property"": { ""m_Id"": ""p_fogcol"" }, ""m_Slots"": [ { ""m_Id"": ""sfc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sfc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_fogamt"", ""m_Property"": { ""m_Id"": ""p_fogamt"" }, ""m_Slots"": [ { ""m_Id"": ""sfa0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sfa0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.URPSampleBufferNode"", ""m_ObjectId"": ""n_buf"", ""m_BufferType"": 2, ""m_Slots"": [ { ""m_Id"": ""sbf0"" }, { ""m_Id"": ""sbf2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ScreenPositionMaterialSlot"", ""m_ObjectId"": ""sbf0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sbf2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SceneDepthNode"", ""m_ObjectId"": ""n_depth"", ""m_View"": 1, ""m_Slots"": [ { ""m_Id"": ""sdp0"" }, { ""m_Id"": ""sdp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sdp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ScreenPositionMaterialSlot"", ""m_ObjectId"": ""sdp1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_max"", ""m_Slots"": [ { ""m_Id"": ""smx0"" }, { ""m_Id"": ""smx1"" }, { ""m_Id"": ""smx2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""smx0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""smx1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""smx2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.LerpNode"", ""m_ObjectId"": ""n_lerp"", ""m_Slots"": [ { ""m_Id"": ""slp0"" }, { ""m_Id"": ""slp1"" }, { ""m_Id"": ""slp2"" }, { ""m_Id"": ""slp3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slp0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slp1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slp2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slp3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_HeightFogFS", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("Name \"DrawProcedural\"", src);
            StringAssert.Contains("Name \"Blit\"", src);
            StringAssert.Contains("SV_VertexID", src);
            StringAssert.Contains("GetFullScreenTriangleVertexPosition", src);
            StringAssert.Contains("Cull Off", src);
            StringAssert.Contains("ZWrite Off", src);
            StringAssert.Contains("ZTest Always", src);
            StringAssert.Contains("Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha", src);
            StringAssert.Contains("TEXTURE2D(_BlitTexture);", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "URP Fullscreen HeightFog ShaderGraph must compile with 0 errors.");

            var mat = Track(new Material(shader));
            mat.SetColor("_FogColor", new Color(0.0f, 0.2f, 1.0f, 1.0f));
            mat.SetFloat("_FogAmount", 0.5f);
            var srcTex = CreateSolidTexture(new Color(1.0f, 0.0f, 0.0f, 1.0f));
            var depthTex = CreateSolidTexture(new Color(0.0f, 0.0f, 0.0f, 1.0f));

            // 1. Test Pass 0 (DrawProcedural SV_VertexID fullscreen triangle)
            var rtProc = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rtProc.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalTexture("_BlitTexture", srcTex);
                cmd.SetGlobalTexture("_CameraDepthTexture", depthTex);
                cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                cmd.SetGlobalVector("_ZBufferParams", new Vector4(0f, 10f, 0f, 10f));
                cmd.SetRenderTarget(rtProc);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color procPixel = ReadCenterPixel(rtProc);
            Assert.Greater(procPixel.b, 0.35f, $"Fullscreen DrawProcedural pass must blend blue fog, got {procPixel}");
            Assert.Greater(procPixel.r, 0.20f, $"Fullscreen DrawProcedural pass must preserve red _BlitTexture contribution, got {procPixel}");

            // 2. Test Pass 1 (Blit mesh pass)
            var rtBlit = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rtBlit.Create();
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalTexture("_BlitTexture", srcTex);
                cmd.SetGlobalTexture("_CameraDepthTexture", depthTex);
                cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                cmd.SetGlobalVector("_ZBufferParams", new Vector4(0f, 10f, 0f, 10f));
                cmd.SetRenderTarget(rtBlit);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color blitPixel = ReadCenterPixel(rtBlit);
            Assert.Greater(blitPixel.b, 0.35f, $"Fullscreen Blit pass must blend blue fog, got {blitPixel}");
            Assert.Greater(blitPixel.r, 0.20f, $"Fullscreen Blit pass must preserve red _BlitTexture contribution, got {blitPixel}");
        }

        [Test]
        public void Urp2dSpriteLit_SampleGradientFixedBandsVertexPartition_DoesNotCollapseGeometry()
        {
            // Regression: real Unity graphs serialize node type "UnityEditor.ShaderGraph.SampleGradient" (no "Node" suffix)
            // and GradientNode stores m_SerializableColorKeys / m_SerializableAlphaKeys / m_SerializableMode (Fixed = 1).
            // Previously SampleGradient was dropped by the parser or fell through to 0, collapsing partitioned vertices to (0,0,0).
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_sgrad_vtx"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_tex"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" },
        { ""m_Id"": ""n_uv"" },
        { ""m_Id"": ""n_g0"" },
        { ""m_Id"": ""n_sg0"" },
        { ""m_Id"": ""n_g1"" },
        { ""m_Id"": ""n_sg1"" },
        { ""m_Id"": ""n_m0"" },
        { ""m_Id"": ""n_m1"" },
        { ""m_Id"": ""n_add"" },
        { ""m_Id"": ""n_ptex"" },
        { ""m_Id"": ""n_samp"" },
        { ""m_Id"": ""b_vpos"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vpos"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_g0"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg0"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg0"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_g1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg1"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg1"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_m0"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg0"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_m0"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_m1"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg1"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_m1"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_m0"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_m1"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vpos"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ptex"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_sl"" } }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"", ""m_ObjectId"": ""t_sl"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_tex"", ""m_Name"": ""MainTex"", ""m_OverrideReferenceName"": ""_MainTex"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_Space"": 0, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVNode"", ""m_ObjectId"": ""n_uv"", ""m_OutputChannel"": 0, ""m_Slots"": [ { ""m_Id"": ""suv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""suv0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientNode"", ""m_ObjectId"": ""n_g0"", ""m_SerializableMode"": 1, ""m_SerializableColorKeys"": [ { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0, ""w"": 0.5 }, { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 1.0 } ], ""m_SerializableAlphaKeys"": [ { ""x"": 1.0, ""y"": 0.0 }, { ""x"": 1.0, ""y"": 1.0 } ], ""m_Slots"": [ { ""m_Id"": ""sg0o"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""sg0o"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg0"", ""m_Slots"": [ { ""m_Id"": ""ssg0_0"" }, { ""m_Id"": ""ssg0_1"" }, { ""m_Id"": ""ssg0_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg0_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg0_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientNode"", ""m_ObjectId"": ""n_g1"", ""m_SerializableMode"": 1, ""m_SerializableColorKeys"": [ { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.5 }, { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0, ""w"": 1.0 } ], ""m_SerializableAlphaKeys"": [ { ""x"": 1.0, ""y"": 0.0 }, { ""x"": 1.0, ""y"": 1.0 } ], ""m_Slots"": [ { ""m_Id"": ""sg1o"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""sg1o"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sg1"", ""m_Slots"": [ { ""m_Id"": ""ssg1_0"" }, { ""m_Id"": ""ssg1_1"" }, { ""m_Id"": ""ssg1_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg1_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg1_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_m0"", ""m_Slots"": [ { ""m_Id"": ""sm0_0"" }, { ""m_Id"": ""sm0_1"" }, { ""m_Id"": ""sm0_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm0_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm0_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""e00"": 2.0, ""e01"": 2.0, ""e02"": 2.0, ""e03"": 2.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm0_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_m1"", ""m_Slots"": [ { ""m_Id"": ""sm1_0"" }, { ""m_Id"": ""sm1_1"" }, { ""m_Id"": ""sm1_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm1_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm1_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""e00"": 2.0, ""e01"": 2.0, ""e02"": 2.0, ""e03"": 2.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm1_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""sa0"" }, { ""m_Id"": ""sa1"" }, { ""m_Id"": ""sa2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_ptex"", ""m_Property"": { ""m_Id"": ""p_tex"" }, ""m_Slots"": [ { ""m_Id"": ""spt0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""spt0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""ssm0"" }, { ""m_Id"": ""ssm1"" }, { ""m_Id"": ""ssm2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssm0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""ssm1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""ssm2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vpos"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""sbvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sbvp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_SampleGradientPartition", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("NewGradient(1, 2, 2,", src, "GradientNode m_SerializableMode=1 and m_SerializableColorKeys must be emitted.");
            StringAssert.Contains("SG_SampleGradient(", src, "SampleGradient node (no 'Node' suffix) must be parsed and evaluated.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

            var mat = Track(new Material(shader));
            mat.SetTexture("_MainTex", CreateSolidTexture(new Color(0.15f, 0.90f, 0.25f, 1.0f)));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color center = ReadCenterPixel(rt);
            Assert.Greater(center.g, 0.75f, $"SampleGradient fixed-band vertex partition must preserve full quad geometry and render bright green, got {center}");
        }

        [Test]
        public void Urp2dSpriteLit_Vector1LegacyZero_MatrixSlotMultiply_NormalFromHeight_Premultiply_RenderNonZero()
        {
            // Regression:
            // 1. Vector1Node serializes legacy m_Value:0.0 on the node while storing actual constant on slot 1.
            // 2. DynamicValueMaterialSlot stores unconnected constants in matrix fields {e00..e33}.
            // 3. NormalFromHeightNode stores Strength on slot 2 (not output slot 1).
            // 4. 2D BlendMode=1 (Premultiply) must premultiply sg_BaseColor by sg_Alpha.
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_slot_consts"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_v1"" },
        { ""m_Id"": ""n_mul"" },
        { ""m_Id"": ""n_nfh"" },
        { ""m_Id"": ""n_add"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_v1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_nfh"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_sl"" }, ""m_BlendMode"": 1 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"", ""m_ObjectId"": ""t_sl"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1Node"", ""m_ObjectId"": ""n_v1"", ""m_Value"": 0.0, ""m_Slots"": [ { ""m_Id"": ""sv1_0"" }, { ""m_Id"": ""sv1_1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv1_0"", ""m_Id"": 0, ""m_SlotType"": 1, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv1_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.4 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_mul"", ""m_Slots"": [ { ""m_Id"": ""sm_0"" }, { ""m_Id"": ""sm_1"" }, { ""m_Id"": ""sm_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm_1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""e00"": 2.0, ""e01"": 2.0, ""e02"": 2.0, ""e03"": 2.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicValueMaterialSlot"", ""m_ObjectId"": ""sm_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalFromHeightNode"", ""m_ObjectId"": ""n_nfh"", ""m_Slots"": [ { ""m_Id"": ""sn_0"" }, { ""m_Id"": ""sn_1"" }, { ""m_Id"": ""sn_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sn_0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.5 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sn_1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sn_2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 0.05 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""sa_0"" }, { ""m_Id"": ""sa_1"" }, { ""m_Id"": ""sa_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.5 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_SlotConstsPremul", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("0.4 * 2.0", src, "Vector1Node slot 1 (0.4) and DynamicValueMaterialSlot e00 (2.0) must both be evaluated.");
            StringAssert.Contains("* (0.05)", src, "NormalFromHeightNode must read Strength from slot 2 (0.05), not slot 1.");
            StringAssert.Contains("sg_BaseColor *= sg_Alpha;", src, "2D BlendMode=1 (Premultiply) must premultiply sg_BaseColor by sg_Alpha.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            // R = (0.4 * 2.0 + 0.0) * 0.5 (premul) = 0.40; B = (0.8 + 1.0) * 0.5 = 0.90
            Color center = ReadCenterPixel(rt);
            Assert.Greater(center.r, 0.30f, $"Premultiplied (0.4*2.0)*0.5 red channel must be ~0.40, got {center}");
            Assert.Less(center.r, 0.55f, $"Premultiplied red channel must reflect alpha=0.5 premultiplication, got {center}");
            Assert.Greater(center.b, 0.70f, $"NormalFromHeight z=1.0 plus 0.8 premultiplied blue channel must be visible, got {center}");
        }

        [Test]
        public void Urp3dUnlit_CustomLightingLoopIncludeAndScreenSpaceUv3Overload_CompilesAndRendersLit()
        {
            // Regression: Unlit ShaderGraphs including custom lighting .hlsl files using URP 17 LIGHT_LOOP_BEGIN/END,
            // GetAdditionalLight, and GetNormalizedScreenSpaceUV(half3) must compile across shadow/light keyword sets and render lit.
            if (!System.IO.Directory.Exists("Assets"))
                Assert.Ignore("Assets directory not present.");

            string hlslPath = "Assets/__SG_TestCustomLightLoop.hlsl";
            try
            {
                System.IO.File.WriteAllText(hlslPath, @"
void EvalCustomLights_half(half3 WorldPos, half3 WorldNormal, half3 ScreenPos, out half3 DiffuseOut)
{
    Light mainLight = GetMainLight();
    half3 acc = LightingLambert(mainLight.color, mainLight.direction, WorldNormal);
    InputData inputData = (InputData)0;
    inputData.positionWS = WorldPos;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(ScreenPos);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light light = GetAdditionalLight(lightIndex, WorldPos);
        acc += LightingLambert(light.color, light.direction, WorldNormal) * light.distanceAttenuation;
    LIGHT_LOOP_END
    DiffuseOut = acc;
}
");
                AssetDatabase.ImportAsset(hlslPath, ImportAssetOptions.ForceSynchronousImport);
                string hlslGuid = AssetDatabase.AssetPathToGUID(hlslPath);
                Assert.IsFalse(string.IsNullOrEmpty(hlslGuid));

                string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_custom_lightloop"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" },
        { ""m_Id"": ""n_nrm"" },
        { ""m_Id"": ""n_sp"" },
        { ""m_Id"": ""n_cf"" },
        { ""m_Id"": ""b_bc"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_nrm"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""t_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalVectorNode"", ""m_ObjectId"": ""n_nrm"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""sn0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sn0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ScreenPositionNode"", ""m_ObjectId"": ""n_sp"", ""m_ScreenSpaceType"": 0, ""m_Slots"": [ { ""m_Id"": ""ssp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomFunctionNode"", ""m_ObjectId"": ""n_cf"", ""m_SourceType"": 0, ""m_FunctionName"": ""EvalCustomLights"", ""m_FunctionSource"": """ + hlslGuid + @""", ""m_Precision"": 1, ""m_Slots"": [ { ""m_Id"": ""scf0"" }, { ""m_Id"": ""scf1"" }, { ""m_Id"": ""scf2"" }, { ""m_Id"": ""scf3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
                string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_CustomLightLoop", graphJson);
                Assert.IsNotNull(src);
                StringAssert.Contains("#ifndef LIGHT_LOOP_BEGIN", src);
                StringAssert.Contains("EvalCustomLights_half(", src);

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
                Assert.IsNotNull(shader);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

                var mat = Track(new Material(shader));
                mat.EnableKeyword("_MAIN_LIGHT_SHADOWS");
                mat.EnableKeyword("_ADDITIONAL_LIGHTS");
                var mesh = CreateQuadMesh(1.0f);
                var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
                rt.Create();
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                    cmd.SetGlobalVector("_MainLightColor", new Vector4(0.9f, 0.4f, 0.2f, 1f));
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color center = ReadCenterPixel(rt);
                Assert.Greater(center.r, 0.70f, $"Unlit custom lighting loop must compile and shade directional main light, got {center}");
            }
            finally
            {
                if (System.IO.File.Exists(hlslPath)) AssetDatabase.DeleteAsset(hlslPath);
            }
        }

        [Test]
        public void Urp3dLit_InlineUnconnectedSlotTexture_EmitsNonModifiableDefaultAndSamplesBoundTexture()
        {
            // Regression: Graphs with 0 blackboard properties that embed inline texture GUIDs on unconnected
            // Texture2DInputMaterialSlot.m_Texture must emit synthetic [HideInInspector] [NoScaleOffset] properties,
            // bind them via EditorMaterialUtility.SetShaderNonModifiableDefaults on import, and sample the real texture on GPU.
            if (!System.IO.Directory.Exists("Assets"))
                Assert.Ignore("Assets directory not present.");

            string texPath = "Assets/__SG_TestInlineTex.png";
            string graphPath = "Assets/__SG_TestInlineSlotGraph.shadergraph";
            try
            {
                var texObj = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pix = new Color[16];
                for (int i = 0; i < 16; i++) pix[i] = new Color(0.95f, 0.05f, 0.85f, 1.0f);
                texObj.SetPixels(pix);
                texObj.Apply();
                System.IO.File.WriteAllBytes(texPath, texObj.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texObj);

                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                string texGuid = AssetDatabase.AssetPathToGUID(texPath);
                Assert.IsFalse(string.IsNullOrEmpty(texGuid));

                string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_inline_tex"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_samp"" },
        { ""m_Id"": ""b_bc"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""t_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""s0"" }, { ""m_Id"": ""s1"" }, { ""m_Id"": ""s2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""s1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Texture"": { ""m_SerializedTexture"": ""{\""texture\"":{\""fileID\"":2800000,\""guid\"":\""" + texGuid + @"\"",\""type\"":3}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""s2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
                string genSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_InlineTex", graphJson, null, out var texDefaults);
                StringAssert.Contains("[HideInInspector] [NoScaleOffset] _SGInlineTex_", genSrc);
                Assert.AreEqual(1, texDefaults.Count);
                Assert.IsTrue(texDefaults[0].nonModifiable);
                Assert.AreEqual(texGuid, texDefaults[0].guid);

                System.IO.File.WriteAllText(graphPath, graphJson);
                AssetDatabase.ImportAsset(graphPath, ImportAssetOptions.ForceSynchronousImport);

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(graphPath);
                Assert.IsNotNull(shader, "Imported inline-texture .shadergraph must produce a valid Shader asset.");
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

                // Deliberately do NOT call mat.SetTexture(...) — non-modifiable default binding must supply the magenta texture!
                var mat = Track(new Material(shader));
                var mesh = CreateQuadMesh(1.0f);
                var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
                rt.Create();
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color center = ReadCenterPixel(rt);
                Assert.Greater(center.r, 0.70f, $"Inline non-modifiable texture must render magenta R, got {center}");
                Assert.Less(center.g, 0.25f, $"Inline non-modifiable texture must NOT fall back to white (G must be low), got {center}");
                Assert.Greater(center.b, 0.60f, $"Inline non-modifiable texture must render magenta B, got {center}");
            }
            finally
            {
                if (System.IO.File.Exists(graphPath)) AssetDatabase.DeleteAsset(graphPath);
                if (System.IO.File.Exists(texPath)) AssetDatabase.DeleteAsset(texPath);
            }
        }

        [Test]
        public void UrpFullscreenDatasCubemapLodSwizzle_AndCustomInterpolatorSubGraphFallback_RenderVisible()
        {
            // Regression:
            // 1. FullscreenData inside UniversalTarget.m_Datas + SampleRawCubemapNode slot 4 LOD + SwizzleNode convertedMask.
            // 2. CustomInterpolatorNode + VertexDescription.<Name>#3 varyings + semantic SubGraph fallback (never coerce Bool into Alpha/Normal).
            const string fsGraphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_fs_datas"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_cube"" }, { ""m_Id"": ""p_lod"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pcube"" },
        { ""m_Id"": ""n_plod"" },
        { ""m_Id"": ""n_scube"" },
        { ""m_Id"": ""n_swiz"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pcube"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_scube"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_plod"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_scube"" }, ""m_SlotId"": 4 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_scube"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_swiz"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_swiz"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_fs"" }, ""m_Datas"": [ { ""m_Id"": ""fs_data"" } ] }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalFullscreenSubTarget"", ""m_ObjectId"": ""t_fs"" }
{ ""m_Type"": ""UnityEditor.Rendering.Fullscreen.ShaderGraph.FullscreenData"", ""m_ObjectId"": ""fs_data"", ""m_BlendMode"": 1, ""m_DepthWrite"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.CubemapShaderProperty"", ""m_ObjectId"": ""p_cube"", ""m_Name"": ""Cube"", ""m_OverrideReferenceName"": ""_Cube"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty"", ""m_ObjectId"": ""p_lod"", ""m_Name"": ""Lod"", ""m_OverrideReferenceName"": ""_Lod"", ""m_GeneratePropertyBlock"": true, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pcube"", ""m_Property"": { ""m_Id"": ""p_cube"" }, ""m_Slots"": [ { ""m_Id"": ""spc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CubemapMaterialSlot"", ""m_ObjectId"": ""spc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_plod"", ""m_Property"": { ""m_Id"": ""p_lod"" }, ""m_Slots"": [ { ""m_Id"": ""spl0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""spl0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleRawCubemapNode"", ""m_ObjectId"": ""n_scube"", ""m_Slots"": [ { ""m_Id"": ""sc0"" }, { ""m_Id"": ""sc1"" }, { ""m_Id"": ""sc2"" }, { ""m_Id"": ""sc3"" }, { ""m_Id"": ""sc4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CubemapInputMaterialSlot"", ""m_ObjectId"": ""sc1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sc2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.0, ""y"": 1.0, ""z"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SamplerStateMaterialSlot"", ""m_ObjectId"": ""sc3"", ""m_Id"": 3, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc4"", ""m_Id"": 4, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SwizzleNode"", ""m_ObjectId"": ""n_swiz"", ""convertedMask"": ""bgr"", ""m_Slots"": [ { ""m_Id"": ""sw0"" }, { ""m_Id"": ""sw1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sw1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string fsSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_FsDatasCubeLod", fsGraphJson);
            StringAssert.Contains("Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha", fsSrc, "FullscreenData in UniversalTarget.m_Datas must configure blend mode.");
            StringAssert.Contains("SAMPLE_TEXTURECUBE_LOD(_Cube, sampler_Cube,", fsSrc);
            StringAssert.Contains(", _Lod);", fsSrc, "SampleRawCubemapNode must read LOD from slot 4 (_Lod).");
            StringAssert.Contains(".bgr", fsSrc, "SwizzleNode must read convertedMask ('bgr').");

            const string ciGraphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_ci_fallback"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_vcol"" },
        { ""m_Id"": ""b_ci"" },
        { ""m_Id"": ""n_ci"" },
        { ""m_Id"": ""n_bool"" },
        { ""m_Id"": ""n_v1"" },
        { ""m_Id"": ""n_sub"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_ci"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vcol"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_ci"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ci"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_bool"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sub"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_v1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sub"" }, ""m_SlotId"": 11 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sub"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_unlit"" }, ""m_RenderFace"": 0, ""m_AlphaClip"": true }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""t_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3Node"", ""m_ObjectId"": ""n_vcol"", ""m_Value"": { ""x"": 0.1, ""y"": 0.85, ""z"": 0.4 }, ""m_Slots"": [ { ""m_Id"": ""svc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""svc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_ci"", ""m_SerializedDescriptor"": ""VertexDescription.CustomTint#3"", ""m_Slots"": [ { ""m_Id"": ""sbci"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbci"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomInterpolatorNode"", ""m_ObjectId"": ""n_ci"", ""m_Slots"": [ { ""m_Id"": ""snci"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""snci"", ""m_Id"": 0, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""CustomTint"", ""m_DisplayName"": ""CustomTint"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanNode"", ""m_ObjectId"": ""n_bool"", ""m_Value"": true, ""m_Slots"": [ { ""m_Id"": ""sbo0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""sbo0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1Node"", ""m_ObjectId"": ""n_v1"", ""m_Value"": 0.0, ""m_Slots"": [ { ""m_Id"": ""sv10"" }, { ""m_Id"": ""sv11"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv10"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv11"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.8 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_sub"", ""m_SerializedSubGraph"": """", ""m_Slots"": [ { ""m_Id"": ""ss10"" }, { ""m_Id"": ""ss11"" }, { ""m_Id"": ""ss1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""ss10"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_DisplayName"": ""Flag"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss11"", ""m_Id"": 11, ""m_SlotType"": 0, ""m_DisplayName"": ""Alpha"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""Opacity"", ""m_DisplayName"": ""Opacity"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
            string ciSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_CustomInterpFallback", ciGraphJson);
            StringAssert.Contains("float3 sg_ci_CustomTint :", ciSrc, "CustomInterpolator VertexDescription.CustomTint#3 must be plumbed in Varyings.");
            StringAssert.Contains("float sg_Alpha = 0.8;", ciSrc, "SubGraph semantic fallback for Opacity must pass Alpha (0.8), never Bool Flag.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var fsShader = Track(ShaderUtil.CreateShaderAsset(fsSrc, false));
            var ciShader = Track(ShaderUtil.CreateShaderAsset(ciSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(fsShader));
            Assert.IsFalse(ShaderUtil.ShaderHasError(ciShader));

            // Render fullscreen cubemap with Swizzle "bgr" (source red=0.9, blue=0.1 -> swizzled blue=0.9, red=0.1!)
            var cube = Track(new Cubemap(4, TextureFormat.RGBA32, false));
            var cubePix = new Color[16];
            for (int i = 0; i < 16; i++) cubePix[i] = new Color(0.90f, 0.20f, 0.10f, 1.0f);
            foreach (CubemapFace face in Enum.GetValues(typeof(CubemapFace)))
                if (face != CubemapFace.Unknown) cube.SetPixels(cubePix, face);
            cube.Apply();

            var fsMat = Track(new Material(fsShader));
            fsMat.SetTexture("_Cube", cube);
            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.DrawProcedural(Matrix4x4.identity, fsMat, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color fsPx = ReadCenterPixel(rt);
            Assert.Greater(fsPx.b, 0.70f, $"Swizzle 'bgr' on red cubemap must output high blue channel, got {fsPx}");
            Assert.Less(fsPx.r, 0.25f, $"Swizzle 'bgr' on red cubemap must output low red channel, got {fsPx}");

            // Render CustomInterpolator shader
            var ciMat = Track(new Material(ciShader));
            var mesh = CreateQuadMesh(1.0f);
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, ciMat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color ciPx = ReadCenterPixel(rt);
            Assert.Greater(ciPx.g, 0.70f, $"CustomInterpolator float3(0.1, 0.85, 0.4) must survive vertex->fragment and render bright green, got {ciPx}");
        }

        [Test]
        public void Urp2dSpriteLit_VertexColorTintAndDisableTintControl_AndSurfaceGradientNormalFromHeight()
        {
            string BuildGraph(bool disableTint, int nfhOutputSpace = 0) => @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_2d_tint_nfh"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" },
        { ""m_Id"": ""n_spl"" },
        { ""m_Id"": ""n_nfh"" },
        { ""m_Id"": ""n_abs"" },
        { ""m_Id"": ""n_c0"" },
        { ""m_Id"": ""n_add"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_spl"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_spl"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_nfh"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_nfh"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_abs"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_abs"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_c0"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_sl"" }, ""m_DisableTint"": " + (disableTint ? "true" : "false") + @" }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"", ""m_ObjectId"": ""t_sl"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SplitNode"", ""m_ObjectId"": ""n_spl"", ""m_Slots"": [ { ""m_Id"": ""ss0"" }, { ""m_Id"": ""ss1"" }, { ""m_Id"": ""ss2"" }, { ""m_Id"": ""ss3"" }, { ""m_Id"": ""ss4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""ss0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalFromHeightNode"", ""m_ObjectId"": ""n_nfh"", ""m_OutputSpace"": " + nfhOutputSpace + @", ""m_Slots"": [ { ""m_Id"": ""sn0"" }, { ""m_Id"": ""sn1"" }, { ""m_Id"": ""sn2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sn0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sn1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sn2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AbsoluteNode"", ""m_ObjectId"": ""n_abs"", ""m_Slots"": [ { ""m_Id"": ""sab0"" }, { ""m_Id"": ""sab1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sab0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sab1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorNode"", ""m_ObjectId"": ""n_c0"", ""m_Color"": { ""color"": { ""r"": 0.1, ""g"": 0.8, ""b"": 0.0, ""a"": 1.0 } }, ""m_Slots"": [ { ""m_Id"": ""sc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""sa0"" }, { ""m_Id"": ""sa1"" }, { ""m_Id"": ""sa2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string tintedSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_2DTintNfh", BuildGraph(false, 0));
            string untintedSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_2DNoTintNfh", BuildGraph(true, 0));
            string worldNfhSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_2DWorldNfh", BuildGraph(true, 1));

            StringAssert.Contains("[HideInInspector] _RendererColor (\"RendererColor\", Color) = (1, 1, 1, 1)", tintedSrc);
            StringAssert.Contains("sg_SpriteTint = sg_VertexColor * _RendererColor;", tintedSrc);
            StringAssert.Contains("ddx(sg_PositionWS)", tintedSrc, "NormalFromHeightNode must compute surface gradient via ddx(sg_PositionWS).");
            StringAssert.DoesNotContain("sg_SpriteTint", untintedSrc, "m_DisableTint=true must NOT multiply output by vertex/renderer tint.");
            StringAssert.Contains("_nws, sg_TangentWS)", untintedSrc, "NormalFromHeightNode m_OutputSpace=0 (Tangent) must project world-space normal into Tangent space.");
            StringAssert.DoesNotContain("_nws, sg_TangentWS)", worldNfhSrc, "NormalFromHeightNode m_OutputSpace=1 (World) must return world-space normal without projecting into Tangent space.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var tintedShader = Track(ShaderUtil.CreateShaderAsset(tintedSrc, false));
            var untintedShader = Track(ShaderUtil.CreateShaderAsset(untintedSrc, false));
            var worldNfhShader = Track(ShaderUtil.CreateShaderAsset(worldNfhSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(tintedShader));
            Assert.IsFalse(ShaderUtil.ShaderHasError(untintedShader));
            Assert.IsFalse(ShaderUtil.ShaderHasError(worldNfhShader));

            // Quad with strong blue vertex color tint (kills R/G, preserves B)
            var mesh = CreateQuadMesh(1.0f);
            mesh.colors = new[]
            {
                new Color(0.10f, 0.20f, 1.0f, 1.0f),
                new Color(0.10f, 0.20f, 1.0f, 1.0f),
                new Color(0.10f, 0.20f, 1.0f, 1.0f),
                new Color(0.10f, 0.20f, 1.0f, 1.0f),
            };

            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            var untintedMat = Track(new Material(untintedShader));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, untintedMat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color untintedPx = ReadCenterPixel(rt);
            // NormalFromHeight on PositionWS.x with Strength=1.0 gives |n.x| ~ 0.707, so R = 0.707 + 0.10 = 0.807!
            Assert.Greater(untintedPx.r, 0.55f, $"Surface-gradient NormalFromHeight on PositionWS.x must deflect X normal significantly (>0.55), got {untintedPx}");
            Assert.Greater(untintedPx.g, 0.65f, $"Untinted control (m_DisableTint=true) must preserve high green channel, got {untintedPx}");

            // World-space control (m_OutputSpace=1) on a 90-degree Z-rotated quad:
            // TangentWS is now +Y, BitangentWS is -X, so Tangent-space puts |dH/dX| in G (y) and ~0 in R (x),
            // whereas World-space keeps |dH/dX| in R (x) (>0.55)!
            var rotModel = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, rotModel, untintedMat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color rotTangentPx = ReadCenterPixel(rt);

            var worldNfhMat = Track(new Material(worldNfhShader));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, rotModel, worldNfhMat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color rotWorldPx = ReadCenterPixel(rt);
            Assert.Less(rotTangentPx.r, 0.25f, $"Rotated Tangent-space NormalFromHeight must project world-X slope out of tangent X, got {rotTangentPx}");
            Assert.Greater(rotWorldPx.r, 0.55f, $"Rotated World-space NormalFromHeight (m_OutputSpace=1) must keep world-X slope in world X, got {rotWorldPx}");

            var tintedMat = Track(new Material(tintedShader));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, tintedMat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color tintedPx = ReadCenterPixel(rt);
            Assert.Less(tintedPx.r, untintedPx.r * 0.40f, $"Tinted 2D SpriteLit (m_DisableTint=false) must apply vertex tint to R, got tinted={tintedPx} vs untinted={untintedPx}");
            Assert.Less(tintedPx.g, untintedPx.g * 0.45f, $"Tinted 2D SpriteLit (m_DisableTint=false) must apply vertex tint to G, got tinted={tintedPx} vs untinted={untintedPx}");
            Assert.Greater(tintedPx.b, 0.50f, $"Tinted 2D SpriteLit must preserve blue channel through blue vertex tint, got {tintedPx}");
        }

        [Test]
        public void Urp3dUnlit_UniversalForwardOnlyTag_PunctualShadowKeyword_AndEmbeddedMaterialSubAsset()
        {
            // Regression:
            // 1. UniversalUnlitSubTarget has no UniversalGBuffer pass, so its main pass MUST use
            //    "LightMode" = "UniversalForwardOnly" (otherwise URP Deferred skips it completely!).
            // 2. ShadowCaster must support _CASTING_PUNCTUAL_LIGHT_SHADOW with _LightPosition.
            // 3. ShaderGraphImporter must attach a default Material sub-asset under identifier "Material"
            //    (FileID -876546973899608171) inheriting non-modifiable inline textures.
            if (!System.IO.Directory.Exists("Assets"))
                Assert.Ignore("Assets directory not present.");

            string texPath = "Assets/__SG_TestSubMatTex.png";
            string graphPath = "Assets/__SG_TestUnlitSubMat.shadergraph";
            try
            {
                var texObj = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pix = new Color[16];
                for (int i = 0; i < 16; i++) pix[i] = new Color(0.95f, 0.85f, 0.10f, 1.0f);
                texObj.SetPixels(pix);
                texObj.Apply();
                System.IO.File.WriteAllBytes(texPath, texObj.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texObj);

                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                string texGuid = AssetDatabase.AssetPathToGUID(texPath);
                Assert.IsFalse(string.IsNullOrEmpty(texGuid));

                string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_unlit_submat"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_samp"" },
        { ""m_Id"": ""b_bc"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_unlit"" }, ""m_RenderFace"": 0, ""m_CastShadows"": true }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""t_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""s0"" }, { ""m_Id"": ""s1"" }, { ""m_Id"": ""s2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""s1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Texture"": { ""m_SerializedTexture"": ""{\""texture\"":{\""fileID\"":2800000,\""guid\"":\""" + texGuid + @"\"",\""type\"":3}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""s2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
";
                string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_UnlitFwdOnly", graphJson);
                StringAssert.Contains("\"LightMode\" = \"UniversalForwardOnly\"", src, "Unlit 3D ShaderGraph must use UniversalForwardOnly so URP Deferred ForwardOnly draws it.");
                StringAssert.Contains("#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION", src);
                StringAssert.Contains("#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW", src);
                StringAssert.Contains("_LightPosition.xyz", src);

                System.IO.File.WriteAllText(graphPath, graphJson);
                AssetDatabase.ImportAsset(graphPath, ImportAssetOptions.ForceSynchronousImport);

                var allAssets = AssetDatabase.LoadAllAssetsAtPath(graphPath);
                Material subMat = null;
                foreach (var obj in allAssets)
                {
                    if (obj is Material m)
                    {
                        subMat = m;
                        break;
                    }
                }
                Assert.IsNotNull(subMat, "Imported .shadergraph must include an embedded Material sub-asset.");
                Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(subMat, out _, out long matFileId));
                Assert.AreEqual(-876546973899608171L, matFileId, "Embedded Material sub-asset must use Unity's deterministic FileID for identifier 'Material'.");
                Assert.IsNotNull(subMat.shader);
                Assert.AreNotEqual("Hidden/InternalErrorShader", subMat.shader.name);

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                Assert.IsFalse(ShaderUtil.ShaderHasError(subMat.shader));

                var mesh = CreateQuadMesh(1.0f);
                var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
                rt.Create();
                var drawMat = Track(new Material(subMat));
                drawMat.EnableKeyword("_SCREEN_SPACE_OCCLUSION");
                drawMat.EnableKeyword("_CASTING_PUNCTUAL_LIGHT_SHADOW");
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                    // Draw Pass 0 (UniversalForwardOnly) and Pass 1 (ShadowCaster with _CASTING_PUNCTUAL_LIGHT_SHADOW)
                    cmd.DrawMesh(mesh, Matrix4x4.identity, drawMat, 0, 1);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, drawMat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color px = ReadCenterPixel(rt);
                Assert.Greater(px.r, 0.70f, $"Embedded Material sub-asset must render yellow inline texture R, got {px}");
                Assert.Greater(px.g, 0.65f, $"Embedded Material sub-asset must render yellow inline texture G, got {px}");
                Assert.Less(px.b, 0.25f, $"Embedded Material sub-asset must NOT fall back to white, got {px}");
            }
            finally
            {
                if (System.IO.File.Exists(graphPath)) AssetDatabase.DeleteAsset(graphPath);
                if (System.IO.File.Exists(texPath)) AssetDatabase.DeleteAsset(texPath);
            }
        }

        [Test]
        public void UrpMultiTarget_HdTargetBeforeUniversalTarget_TagsHdrpAndOrdersUrpSubShaderFirst()
        {
            // Regression: multi-target graphs listing HDTarget before UniversalTarget previously emitted an
            // untagged Generic SubShader before UniversalPipeline, shadowing the URP SubShader under URP!
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""graph_multi_hd_urp"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [
        { ""m_Id"": ""n_col"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_col"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_hd"" }, { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.HighDefinition.ShaderGraph.HDTarget"", ""m_ObjectId"": ""t_hd"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_hd"" } }
{ ""m_Type"": ""UnityEditor.Rendering.HighDefinition.ShaderGraph.HDLitSubTarget"", ""m_ObjectId"": ""st_hd"" }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_urp"" }, ""m_SurfaceType"": 1, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_urp"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorNode"", ""m_ObjectId"": ""n_col"", ""m_Color"": { ""color"": { ""r"": 0.15, ""g"": 0.75, ""b"": 0.95, ""a"": 1.0 } }, ""m_Slots"": [ { ""m_Id"": ""sc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.9 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_MultiHdUrp", graphJson);
            int urpIdx = src.IndexOf("\"RenderPipeline\" = \"UniversalPipeline\"", StringComparison.Ordinal);
            int hdIdx = src.IndexOf("\"RenderPipeline\" = \"HDRenderPipeline\"", StringComparison.Ordinal);
            Assert.Greater(urpIdx, 0, "Multi-target graph must emit a UniversalPipeline SubShader.");
            Assert.Greater(hdIdx, urpIdx, "UniversalPipeline SubShader must precede HDRenderPipeline SubShader (and HDRP must be explicitly tagged).");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.GreaterOrEqual(shader.renderQueue, 3000, "Under URP, transparent UniversalPipeline SubShader (Queue=Transparent) must be selected, NOT opaque HDRP SubShader.");

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.4f, 0.4f, 0.4f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.Greater(px.b, 0.50f, $"Multi-target HD+URP shader must compile and render cyan-blue under URP, got {px}");
        }

        [Test]
        public void V7_VfxSupportSubAssets_EmitsShaderGraphVfxAssetAndUniversalMetadataAndSpriteTintGuard()
        {
            if (!System.IO.Directory.Exists("Assets"))
                Assert.Ignore("AssetDatabase import test requires an Assets/ directory.");

            string buildGraph(string subTargetType, bool supportVfx) => @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_vfx_sprite"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_col"" }, { ""m_Id"": ""p_tex"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_prop"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_prop"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_su"" }, ""m_SupportVFX"": " + (supportVfx ? "true" : "false") + @" }
{ ""m_Type"": """ + subTargetType + @""", ""m_ObjectId"": ""st_su"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector4ShaderProperty"", ""m_ObjectId"": ""p_col"", ""m_Name"": ""TintAndAlpha"", ""m_DefaultReferenceName"": ""_TintAndAlpha"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""x"": 0.9, ""y"": 0.4, ""z"": 0.2, ""w"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_tex"", ""m_Name"": ""BaseMap"", ""m_DefaultReferenceName"": ""_BaseMap"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_prop"", ""m_Property"": { ""m_Id"": ""p_col"" }, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string vfxGraphPath = "Assets/SG_V7_VfxSpriteUnlit.shadergraph";
            string ctrlGraphPath = "Assets/SG_V7_NoVfxSpriteUnlit.shadergraph";
            string disallowedGraphPath = "Assets/SG_V7_VfxFullscreenDisallowed.shadergraph";
            try
            {
                const string spriteUnlitType = "UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteUnlitSubTarget";
                const string fullscreenType = "UnityEditor.Rendering.Universal.ShaderGraph.UniversalFullscreenSubTarget";
                string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_VfxSpriteUnlit", buildGraph(spriteUnlitType, true));
                StringAssert.Contains("#if !defined(HAVE_VFX_MODIFICATION) && !defined(_DISABLE_COLOR_TINT)", src,
                    "2D Sprite passes must guard vertex-color tint multiplication against HAVE_VFX_MODIFICATION and _DISABLE_COLOR_TINT.");

                System.IO.File.WriteAllText(vfxGraphPath, buildGraph(spriteUnlitType, true));
                System.IO.File.WriteAllText(ctrlGraphPath, buildGraph(spriteUnlitType, false));
                System.IO.File.WriteAllText(disallowedGraphPath, buildGraph(fullscreenType, true));
                AssetDatabase.ImportAsset(vfxGraphPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(ctrlGraphPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(disallowedGraphPath, ImportAssetOptions.ForceUpdate);

                UnityEngine.Object[] vfxAll = AssetDatabase.LoadAllAssetsAtPath(vfxGraphPath);
                UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset vfxSub = null;
                ScriptableObject urpMeta = null;
                foreach (var obj in vfxAll)
                {
                    if (obj is UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset va) vfxSub = va;
                    if (obj != null && obj.GetType().FullName == "UnityEditor.Rendering.Universal.ShaderGraph.UniversalMetadata")
                        urpMeta = obj as ScriptableObject;
                }
                Assert.IsNotNull(vfxSub, "m_SupportVFX=true UniversalTarget graph must emit ShaderGraphVfxAsset sub-asset.");
                Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(vfxSub, out _, out long vfxFileId));
                Assert.AreEqual(4333940904281232215L, vfxFileId, "ShaderGraphVfxAsset sub-asset under 'VFXShaderGraph' must hash to FileID 4333940904281232215.");
                Assert.IsTrue(vfxSub.generatesWithShaderGraph, "UniversalTarget VFX sub-asset must set generatesWithShaderGraph = true.");
                Assert.IsFalse(vfxSub.lit, "SpriteUnlit VFX sub-asset must set lit = false.");
                Assert.AreEqual(2, vfxSub.properties.Count, "VFX sub-asset must populate exposed ShaderGraph properties.");
                Assert.AreEqual(2, vfxSub.fragmentProperties.Count, "Fragment-only properties must populate fragmentProperties.");
                Assert.AreEqual(0, vfxSub.vertexProperties.Count, "Fragment-only properties must NOT duplicate into vertexProperties.");
                Assert.AreEqual("_TintAndAlpha", vfxSub.properties[0].referenceName);
                var texProp = vfxSub.properties[1] as UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty;
                Assert.IsNotNull(texProp, "VFX sub-asset must expose Texture2DShaderProperty.");
                Assert.IsNotNull(texProp.value, "Texture2DShaderProperty.value (SerializableTexture) must never be null (prevents VFXShaderGraphHelpers.GetPropertyValue NRE).");
                foreach (var ti in vfxSub.textureInfos)
                    Assert.AreNotEqual("_BaseMap", ti.name, "Exposed Texture2DShaderProperty must NOT also be duplicated in textureInfos (prevents duplicate VFX uniform registration).");

                // Exercise m_SerializedVfxAssetData round-trip via OnAfterDeserialize.
                vfxSub.OnAfterDeserialize();
                Assert.AreEqual(2, vfxSub.properties.Count, "OnAfterDeserialize must rebuild exposed properties.");
                Assert.AreEqual(2, vfxSub.fragmentProperties.Count, "OnAfterDeserialize must rebuild fragmentProperties.");
                Assert.AreEqual(0, vfxSub.vertexProperties.Count, "OnAfterDeserialize must preserve vertex/fragment stage separation.");
                var texPropAfter = vfxSub.properties[1] as UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty;
                Assert.IsNotNull(texPropAfter?.value, "OnAfterDeserialize must preserve non-null SerializableTexture wrapper.");

                // Control 1: m_SupportVFX = false must NOT emit ShaderGraphVfxAsset.
                UnityEngine.Object[] ctrlAll = AssetDatabase.LoadAllAssetsAtPath(ctrlGraphPath);
                ScriptableObject ctrlUrpMeta = null;
                foreach (var obj in ctrlAll)
                {
                    Assert.IsNotInstanceOf<UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset>(obj,
                        "m_SupportVFX=false control graph must NOT emit ShaderGraphVfxAsset.");
                    if (obj != null && obj.GetType().FullName == "UnityEditor.Rendering.Universal.ShaderGraph.UniversalMetadata")
                        ctrlUrpMeta = obj as ScriptableObject;
                }

                // Control 2: Disallowed SubTarget (UniversalFullscreenSubTarget) with m_SupportVFX = true must NOT emit ShaderGraphVfxAsset.
                UnityEngine.Object[] disallowedAll = AssetDatabase.LoadAllAssetsAtPath(disallowedGraphPath);
                ScriptableObject disallowedUrpMeta = null;
                foreach (var obj in disallowedAll)
                {
                    Assert.IsNotInstanceOf<UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset>(obj,
                        "Disallowed SubTarget (Fullscreen) with m_SupportVFX=true must NOT emit ShaderGraphVfxAsset.");
                    if (obj != null && obj.GetType().FullName == "UnityEditor.Rendering.Universal.ShaderGraph.UniversalMetadata")
                        disallowedUrpMeta = obj as ScriptableObject;
                }

                if (urpMeta != null)
                {
                    var tMeta = urpMeta.GetType();
                    Assert.AreEqual(true, tMeta.GetProperty("isVFXCompatible")?.GetValue(urpMeta));
                    Assert.AreEqual("SG_SpriteUnlit", tMeta.GetProperty("shaderID")?.GetValue(urpMeta)?.ToString());
                    Assert.IsNotNull(ctrlUrpMeta);
                    Assert.AreEqual(false, tMeta.GetProperty("isVFXCompatible")?.GetValue(ctrlUrpMeta));
                    Assert.IsNotNull(disallowedUrpMeta);
                    Assert.AreEqual(false, tMeta.GetProperty("isVFXCompatible")?.GetValue(disallowedUrpMeta));
                }

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(vfxGraphPath);
                Assert.IsNotNull(shader);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
                var mat = Track(new Material(shader));
                mat.SetVector("_TintAndAlpha", new Vector4(0.85f, 0.35f, 0.15f, 1.0f));
                mat.SetColor("_RendererColor", Color.white);
                var mesh = CreateQuadMesh(1.0f);
                var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
                rt.Create();
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color px = ReadCenterPixel(rt);
                Assert.Greater(px.r, 0.70f, $"2D SpriteUnlit VFX-enabled shader must render R channel cleanly on GPU, got {px}");
                Assert.Less(px.b, 0.30f, $"2D SpriteUnlit VFX-enabled shader must preserve low B channel, got {px}");
            }
            finally
            {
                if (System.IO.File.Exists(vfxGraphPath)) AssetDatabase.DeleteAsset(vfxGraphPath);
                if (System.IO.File.Exists(ctrlGraphPath)) AssetDatabase.DeleteAsset(ctrlGraphPath);
                if (System.IO.File.Exists(disallowedGraphPath)) AssetDatabase.DeleteAsset(disallowedGraphPath);
            }
        }

        [Test]
        public void V7_UnlitAndFullscreenKeywordScoping_PixelScreenPos_AndExp2Log2_GpuVerified()
        {
            const string unlitPixelPosGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_unlit_px"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_div"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_div"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_div"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ScreenPositionNode"", ""m_ObjectId"": ""n_sp"", ""m_ScreenSpaceType"": 4, ""m_Slots"": [ { ""m_Id"": ""ssp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DivideNode"", ""m_ObjectId"": ""n_div"", ""m_Slots"": [ { ""m_Id"": ""sda"" }, { ""m_Id"": ""sdb"" }, { ""m_Id"": ""sdo"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sda"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sdb"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""x"": 32.0, ""y"": 32.0, ""z"": 1.0, ""w"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sdo"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string buildFsExpGraph(int expBase) => @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_fs_exp"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_exp"" }, { ""m_Id"": ""n_log"" }, { ""m_Id"": ""n_comb"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_exp"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_log"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 4 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_fs"" } }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalFullscreenSubTarget"", ""m_ObjectId"": ""st_fs"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ExponentialNode"", ""m_ObjectId"": ""n_exp"", ""m_ExponentialBase"": " + expBase + @", ""m_Slots"": [ { ""m_Id"": ""sei"" }, { ""m_Id"": ""seo"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sei"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": -1.0, ""y"": -1.0, ""z"": -1.0, ""w"": -1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""seo"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.LogNode"", ""m_ObjectId"": ""n_log"", ""m_LogBase"": 1, ""m_Slots"": [ { ""m_Id"": ""sli"" }, { ""m_Id"": ""slo"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sli"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.4142135, ""y"": 1.4142135, ""z"": 1.4142135, ""w"": 1.4142135 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""slo"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_comb"", ""m_Slots"": [ { ""m_Id"": ""scr"" }, { ""m_Id"": ""scg"" }, { ""m_Id"": ""scb"" }, { ""m_Id"": ""sca"" }, { ""m_Id"": ""sco"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scr"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scg"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scb"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sca"", ""m_Id"": 3, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sco"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string unlitSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_UnlitPx", unlitPixelPosGraph);
            StringAssert.Contains("sg_PixelPos", unlitSrc, "ScreenPositionNode Pixel mode must emit sg_PixelPos derived from input.positionCS.");
            StringAssert.Contains("input.positionCS.x", unlitSrc, "ScreenPositionNode Pixel mode must derive from input.positionCS.x/y.");
            StringAssert.Contains("_SCREEN_SPACE_OCCLUSION", unlitSrc);
            StringAssert.Contains("LIGHTMAP_ON", unlitSrc);
            StringAssert.Contains("_DBUFFER_MRT1", unlitSrc);
            StringAssert.Contains("DEBUG_DISPLAY", unlitSrc);
            StringAssert.DoesNotContain("_ADDITIONAL_LIGHTS", unlitSrc, "UniversalUnlitSubTarget must NOT emit _ADDITIONAL_LIGHTS* pragmas.");
            StringAssert.DoesNotContain("_MAIN_LIGHT_SHADOWS", unlitSrc, "UniversalUnlitSubTarget must NOT emit _MAIN_LIGHT_SHADOWS* pragmas.");
            StringAssert.DoesNotContain("_SHADOWS_SOFT", unlitSrc, "UniversalUnlitSubTarget must NOT emit _SHADOWS_SOFT* pragmas.");

            string fsExp2Src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_FsExp2", buildFsExpGraph(1));
            string fsExpESrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_FsExpE", buildFsExpGraph(0));
            StringAssert.Contains("_GBUFFER_NORMALS_OCT", fsExp2Src);
            StringAssert.DoesNotContain("_MAIN_LIGHT_SHADOWS", fsExp2Src, "UniversalFullscreenSubTarget must NOT emit _MAIN_LIGHT_SHADOWS*.");
            StringAssert.DoesNotContain("_ADDITIONAL_LIGHTS", fsExp2Src, "UniversalFullscreenSubTarget must NOT emit _ADDITIONAL_LIGHTS*.");
            StringAssert.DoesNotContain("_SHADOWS_SOFT", fsExp2Src, "UniversalFullscreenSubTarget must NOT emit _SHADOWS_SOFT*.");
            StringAssert.DoesNotContain("PROBE_VOLUMES_", fsExp2Src, "UniversalFullscreenSubTarget must NOT emit PROBE_VOLUMES_*.");
            StringAssert.DoesNotContain("_FORWARD_PLUS", fsExp2Src, "UniversalFullscreenSubTarget must NOT emit _FORWARD_PLUS.");
            StringAssert.Contains("exp2(", fsExp2Src, "ExponentialNode with m_ExponentialBase=1 must emit exp2().");
            StringAssert.Contains("log2(", fsExp2Src, "LogNode with m_LogBase=1 must emit log2().");
            StringAssert.DoesNotContain("exp2(", fsExpESrc, "Control ExponentialNode with m_ExponentialBase=0 must emit exp(), not exp2().");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shExp2 = Track(ShaderUtil.CreateShaderAsset(fsExp2Src, false));
            var shExpE = Track(ShaderUtil.CreateShaderAsset(fsExpESrc, false));
            var shUnlit = Track(ShaderUtil.CreateShaderAsset(unlitSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shExp2));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shExpE));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shUnlit));

            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGBFloat));
            rt.Create();

            var matExp2 = Track(new Material(shExp2));
            var matExpE = Track(new Material(shExpE));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                cmd.DrawProcedural(Matrix4x4.identity, matExp2, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxExp2 = ReadCenterPixel(rt);
            Assert.That(pxExp2.r, Is.EqualTo(0.5f).Within(0.02f), $"exp2(-1) must equal 0.50 on GPU, got {pxExp2}");
            Assert.That(pxExp2.g, Is.EqualTo(0.5f).Within(0.02f), $"log2(sqrt(2)) must equal 0.50 on GPU, got {pxExp2}");

            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.SetGlobalVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                cmd.DrawProcedural(Matrix4x4.identity, matExpE, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxExpE = ReadCenterPixel(rt);
            Assert.That(pxExpE.r, Is.EqualTo(Mathf.Exp(-1f)).Within(0.02f), $"Control exp(-1) must equal 0.368 on GPU, got {pxExpE}");
            Assert.Greater(pxExp2.r - pxExpE.r, 0.10f, "exp2(-1) and exp(-1) must produce clearly distinct GPU outputs.");

            // Verify Unlit ScreenPosition(Pixel) renders cleanly on GPU with finite non-zero coordinates.
            var matUnlit = Track(new Material(shUnlit));
            var mesh = CreateQuadMesh(1.0f);
            var unlitRt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat));
            unlitRt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(unlitRt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, matUnlit, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxCenter = ReadCenterPixel(unlitRt);
            Assert.That(pxCenter.r, Is.EqualTo(0.5f).Within(0.08f), $"Center pixel ScreenPosition.x / 32 must be ~0.5, got {pxCenter}");
            Assert.That(pxCenter.g, Is.EqualTo(0.5f).Within(0.08f), $"Center pixel ScreenPosition.y / 32 must be ~0.5, got {pxCenter}");
        }

        [Test]
        public void V7_LitSubTarget_ForwardPlusApvLegacyLightmapsDotsPragmas_GpuRender()
        {
            const string litGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_lit_v7"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_col"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_col"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorNode"", ""m_ObjectId"": ""n_col"", ""m_Color"": { ""color"": { ""r"": 0.25, ""g"": 0.85, ""b"": 0.45, ""a"": 1.0 } }, ""m_Slots"": [ { ""m_Id"": ""sc0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_LitKeywords", litGraph);
            StringAssert.Contains("_MAIN_LIGHT_SHADOWS_SCREEN", src);
            StringAssert.Contains("#pragma multi_compile _ _FORWARD_PLUS", src);
            StringAssert.Contains("#pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2", src);
            StringAssert.Contains("#pragma multi_compile _ USE_LEGACY_LIGHTMAPS", src);
            StringAssert.Contains("#pragma multi_compile _ DOTS_INSTANCING_ON", src);
            StringAssert.Contains("#pragma multi_compile_fragment _ _RENDER_PASS_ENABLED", src);
            StringAssert.Contains("#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

            var mat = Track(new Material(shader));
            mat.EnableKeyword("_FORWARD_PLUS");
            mat.EnableKeyword("PROBE_VOLUMES_L1");
            mat.EnableKeyword("USE_LEGACY_LIGHTMAPS");
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.Greater(px.g, 0.45f, $"Lit shader with _FORWARD_PLUS + PROBE_VOLUMES_L1 + USE_LEGACY_LIGHTMAPS must compile and render green on GPU, got {px}");

            // Also verify Pass 1 (UniversalGBuffer) compiles and renders cleanly with _RENDER_PASS_ENABLED + _GBUFFER_NORMALS_OCT.
            var gMat = Track(new Material(shader));
            gMat.EnableKeyword("_RENDER_PASS_ENABLED");
            gMat.EnableKeyword("_GBUFFER_NORMALS_OCT");
            gMat.EnableKeyword("PROBE_VOLUMES_L1");
            var gb0 = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            var gb1 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            var gb2 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            var gb3 = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32));
            gb0.Create(); gb1.Create(); gb2.Create(); gb3.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1f));
                cmd.SetRenderTarget(new RenderTargetIdentifier[] { gb0, gb1, gb2, gb3 }, gb0.depthBuffer);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, gMat, 0, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color gbAlbedo = ReadCenterPixel(gb0);
            Assert.Greater(gbAlbedo.g, 0.45f, $"UniversalGBuffer pass with _RENDER_PASS_ENABLED + _GBUFFER_NORMALS_OCT must output green albedo to GBuffer0, got {gbAlbedo}");
        }

        [Test]
        public void V7_SimpleNoiseOctaveWeights_AndGradientNoiseFmod_GpuMatchesAnalytical()
        {
            const string noiseGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_noise_v7"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_uv1"" }, { ""m_Id"": ""p_uv2"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uvp1"" }, { ""m_Id"": ""n_uvp2"" }, { ""m_Id"": ""n_sn1"" }, { ""m_Id"": ""n_sn2"" }, { ""m_Id"": ""n_gn"" }, { ""m_Id"": ""n_comb"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uvp1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sn1"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uvp2"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sn2"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uvp1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_gn"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sn1"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sn2"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_gn"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 4 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector2ShaderProperty"", ""m_ObjectId"": ""p_uv1"", ""m_Name"": ""TestUV1"", ""m_DefaultReferenceName"": ""_TestUV1"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""x"": 0.20, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_uvp1"", ""m_Property"": { ""m_Id"": ""p_uv1"" }, ""m_Slots"": [ { ""m_Id"": ""suvp1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector2MaterialSlot"", ""m_ObjectId"": ""suvp1"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector2ShaderProperty"", ""m_ObjectId"": ""p_uv2"", ""m_Name"": ""TestUV2"", ""m_DefaultReferenceName"": ""_TestUV2"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""x"": 0.10, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_uvp2"", ""m_Property"": { ""m_Id"": ""p_uv2"" }, ""m_Slots"": [ { ""m_Id"": ""suvp2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector2MaterialSlot"", ""m_ObjectId"": ""suvp2"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NoiseNode"", ""m_ObjectId"": ""n_sn1"", ""m_Slots"": [ { ""m_Id"": ""snuv1"" }, { ""m_Id"": ""snsc1"" }, { ""m_Id"": ""snout1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""snuv1"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""snsc1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 4.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""snout1"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NoiseNode"", ""m_ObjectId"": ""n_sn2"", ""m_Slots"": [ { ""m_Id"": ""snuv2"" }, { ""m_Id"": ""snsc2"" }, { ""m_Id"": ""snout2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""snuv2"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""snsc2"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 4.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""snout2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientNoiseNode"", ""m_ObjectId"": ""n_gn"", ""m_Slots"": [ { ""m_Id"": ""gnuv"" }, { ""m_Id"": ""gnsc"" }, { ""m_Id"": ""gnout"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""gnuv"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""gnsc"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 8.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""gnout"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_comb"", ""m_Slots"": [ { ""m_Id"": ""scr"" }, { ""m_Id"": ""scg"" }, { ""m_Id"": ""scb"" }, { ""m_Id"": ""sca"" }, { ""m_Id"": ""sco"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scr"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scg"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""scb"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sca"", ""m_Id"": 3, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sco"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V7_Noise", noiseGraph);
            StringAssert.Contains("SG_ValueNoise_Legacy(uv * scale) * 0.125", src);
            StringAssert.Contains("SG_ValueNoise_Legacy(uv * scale * 0.5) * 0.25", src);
            StringAssert.Contains("SG_ValueNoise_Legacy(uv * scale * 0.25) * 0.5", src);
            StringAssert.DoesNotContain("/ 0.875", src, "Simple Noise must NOT divide by 0.875.");
            StringAssert.Contains("fmod(p, 289.0)", src, "Gradient Noise direction helper must use fmod(..., 289.0).");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

            var mat = Track(new Material(shader));
            mat.SetVector("_TestUV1", new Vector4(0.20f, 0.0f, 0f, 0f));
            mat.SetVector("_TestUV2", new Vector4(0.10f, 0.0f, 0f, 0f));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);

            // Along y=0 inside [0,1]x[0,1], SG_NoiseRand(0,0)=0 so SG_NoiseRand(1,0) cancels exactly in the ratio:
            // SimpleNoise((0.20,0), 4) / SimpleNoise((0.10,0), 4) = 0.252 / 0.084 = 3.000 (invariant to GPU sin() SFU rounding;
            // inverted weights 0.5/0.25/0.125 produce 2.6715 and /0.875 inflates px.r to ~0.59).
            Assert.Greater(px.g, 0.04f, $"SimpleNoise((0.10,0),4) must be positive non-zero on GPU, got {px}");
            float ratio = px.r / px.g;
            Assert.That(ratio, Is.EqualTo(3.0f).Within(0.08f), $"SimpleNoise octave weight ratio must equal 3.000 (not 2.67), got ratio={ratio:F4}, px={px}");
            Assert.That(px.r, Is.InRange(0.16f, 0.28f), $"SimpleNoise((0.20,0),4) must not be inflated by inverted weights or /0.875, got {px}");
            Assert.Greater(px.b, 0.0f, $"GradientNoise GPU output must be valid non-zero float in [0,1], got {px}");
            Assert.Less(px.b, 1.0f, $"GradientNoise GPU output must be valid float in [0,1], got {px}");
        }

        [Test]
        public void V8_TimeNode_EmitsDeterministicTimeParameters_AndGpuRendersFromTimeParameters()
        {
            const string timeGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_time_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_time"" }, { ""m_Id"": ""n_comb"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 3 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 4 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TimeNode"", ""m_ObjectId"": ""n_time"", ""m_Slots"": [ { ""m_Id"": ""st0"" }, { ""m_Id"": ""st1"" }, { ""m_Id"": ""st2"" }, { ""m_Id"": ""st3"" }, { ""m_Id"": ""st4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st1"", ""m_Id"": 1, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_comb"", ""m_Slots"": [ { ""m_Id"": ""sc0"" }, { ""m_Id"": ""sc1"" }, { ""m_Id"": ""sc2"" }, { ""m_Id"": ""sc3"" }, { ""m_Id"": ""sc4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc3"", ""m_Id"": 3, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_Time", timeGraph);
            Assert.IsNotNull(src);
            StringAssert.Contains("_TimeParameters.x", src);
            StringAssert.Contains("_TimeParameters.y", src);
            StringAssert.Contains("_TimeParameters.z", src);
            StringAssert.Contains("unity_DeltaTime.x", src);
            StringAssert.DoesNotContain("_Time.y", src);
            StringAssert.DoesNotContain("_SinTime.w", src);
            StringAssert.DoesNotContain("_CosTime.w", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                // Deliberately set _Time.y/_SinTime.w/_CosTime.w to conflicting values as a control!
                cmd.SetGlobalVector("_Time", new Vector4(0f, 0.99f, 0f, 0f));
                cmd.SetGlobalVector("_SinTime", new Vector4(0f, 0f, 0f, 0.11f));
                cmd.SetGlobalVector("_CosTime", new Vector4(0f, 0f, 0f, 0.12f));
                cmd.SetGlobalVector("_TimeParameters", new Vector4(0.35f, 0.75f, 0.55f, 0f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.That(px.r, Is.EqualTo(0.35f).Within(0.02f), $"Time slot 0 must read _TimeParameters.x=0.35 (not _Time.y=0.99), got {px}");
            Assert.That(px.g, Is.EqualTo(0.75f).Within(0.02f), $"Sine Time slot 1 must read _TimeParameters.y=0.75, got {px}");
            Assert.That(px.b, Is.EqualTo(0.55f).Within(0.02f), $"Cosine Time slot 2 must read _TimeParameters.z=0.55, got {px}");
        }

        [Test]
        public void V8_ProceduralNoise_HashTypeDeterministicVsLegacy_GpuPixelParity()
        {
            const string noiseHashGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_nhash_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_uv"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_uv"" }, { ""m_Id"": ""n_vdet"" }, { ""m_Id"": ""n_vleg"" }, { ""m_Id"": ""n_gdet"" }, { ""m_Id"": ""n_comb"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_vdet"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_vleg"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_uv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_gdet"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vdet"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vleg"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_gdet"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_comb"" }, ""m_SlotId"": 4 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector2ShaderProperty"", ""m_ObjectId"": ""p_uv"", ""m_Name"": ""UVIn"", ""m_DefaultReferenceName"": ""_UVIn"", ""m_GeneratePropertyBlock"": true, ""m_Value"": { ""x"": 0.37, ""y"": 0.61, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_uv"", ""m_Property"": { ""m_Id"": ""p_uv"" }, ""m_Slots"": [ { ""m_Id"": ""suvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector2MaterialSlot"", ""m_ObjectId"": ""suvp"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_SGVersion"": 1, ""m_HashType"": 0, ""m_Type"": ""UnityEditor.ShaderGraph.VoronoiNode"", ""m_ObjectId"": ""n_vdet"", ""m_Slots"": [ { ""m_Id"": ""vd0"" }, { ""m_Id"": ""vd1"" }, { ""m_Id"": ""vd2"" }, { ""m_Id"": ""vd3"" }, { ""m_Id"": ""vd4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""vd0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vd1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 2.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vd2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 5.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vd3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vd4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_SGVersion"": 1, ""m_HashType"": 1, ""m_Type"": ""UnityEditor.ShaderGraph.VoronoiNode"", ""m_ObjectId"": ""n_vleg"", ""m_Slots"": [ { ""m_Id"": ""vl0"" }, { ""m_Id"": ""vl1"" }, { ""m_Id"": ""vl2"" }, { ""m_Id"": ""vl3"" }, { ""m_Id"": ""vl4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""vl0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vl1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 2.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vl2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 5.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vl3"", ""m_Id"": 3, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""vl4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_SGVersion"": 1, ""m_HashType"": 0, ""m_Type"": ""UnityEditor.ShaderGraph.GradientNoiseNode"", ""m_ObjectId"": ""n_gdet"", ""m_Slots"": [ { ""m_Id"": ""gd0"" }, { ""m_Id"": ""gd1"" }, { ""m_Id"": ""gd2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""gd0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""gd1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 4.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""gd2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_comb"", ""m_Slots"": [ { ""m_Id"": ""c0"" }, { ""m_Id"": ""c1"" }, { ""m_Id"": ""c2"" }, { ""m_Id"": ""c3"" }, { ""m_Id"": ""c4"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""c0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""c1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""c2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""c3"", ""m_Id"": 3, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""c4"", ""m_Id"": 4, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_NoiseHash", noiseHashGraph);
            Assert.IsNotNull(src);
            StringAssert.Contains("SG_Voronoi_Det(", src);
            StringAssert.Contains("SG_Voronoi_Legacy(", src);
            StringAssert.Contains("SG_GradientNoise_Det(", src);
            StringAssert.Contains("1103515245u", src);
            StringAssert.Contains("0x27d4eb2du", src);
            StringAssert.DoesNotContain("46839.32", src, "LegacySine Voronoi must NOT multiply sin(angles) by 46839.32.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            // Analytical CPU reference matching SPEC_V8_2D.md §2.2
            Vector2 uv = new Vector2(0.37f, 0.61f);
            float expectedVorDet = ComputeExpectedVoronoi(uv, 2.0f, 5.0f, deterministic: true);
            float expectedVorLeg = ComputeExpectedVoronoi(uv, 2.0f, 5.0f, deterministic: false);
            float expectedGradDet = ComputeExpectedGradNoiseDet(uv, 4.0f);

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var mat = Track(new Material(shader));
            mat.SetVector("_UVIn", new Vector4(uv.x, uv.y, 0f, 0f));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.That(px.r, Is.EqualTo(expectedVorDet).Within(0.015f), $"Voronoi Deterministic GPU mismatch: got {px.r}, expected {expectedVorDet}");
            Assert.That(px.g, Is.EqualTo(expectedVorLeg).Within(0.015f), $"Voronoi LegacySine (without *46839.32) GPU mismatch: got {px.g}, expected {expectedVorLeg}");
            Assert.That(px.b, Is.EqualTo(expectedGradDet).Within(0.015f), $"GradientNoise Deterministic GPU mismatch: got {px.b}, expected {expectedGradDet}");
            Assert.Greater(Mathf.Abs(px.r - px.g), 0.02f, "Control: Deterministic and LegacySine Voronoi must produce distinct values.");
        }

        private static float Hash2D1DDet(float px, float py)
        {
            uint vx = unchecked((uint)(int)Mathf.Round(px));
            uint vy = unchecked((uint)(int)Mathf.Round(py));
            vy ^= 1103515245u;
            vx = unchecked(vx + vy);
            vx = unchecked(vx * vy);
            vx ^= vx >> 5;
            vx = unchecked(vx * 0x27d4eb2du);
            return (vx >> 8) * (1.0f / 16777215.0f);
        }

        private static Vector2 Hash2D2DDet(float px, float py)
        {
            uint vx = unchecked((uint)(int)Mathf.Round(px));
            uint vy = unchecked((uint)(int)Mathf.Round(py));
            vy ^= 1103515245u;
            vx = unchecked(vx + vy);
            vx = unchecked(vx * vy);
            vx ^= vx >> 5;
            vx = unchecked(vx * 0x27d4eb2du);
            vy ^= vx << 3;
            return new Vector2((vx >> 8) * (1.0f / 16777215.0f), (vy >> 8) * (1.0f / 16777215.0f));
        }

        private static float ComputeExpectedVoronoi(Vector2 uv, float angleOffset, float density, bool deterministic)
        {
            Vector2 p = uv * density;
            Vector2 g = new Vector2(Mathf.Floor(p.x), Mathf.Floor(p.y));
            Vector2 f = p - g;
            float md = 8.0f;
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Vector2 lat = new Vector2(x, y);
                    Vector2 cell = lat + g;
                    Vector2 h;
                    if (deterministic)
                    {
                        h = Hash2D2DDet(cell.x, cell.y);
                    }
                    else
                    {
                        // mul(cell, float2x2(15.27, 47.63, 99.41, 89.98)) row-major
                        float ax = cell.x * 15.27f + cell.y * 99.41f;
                        float ay = cell.x * 47.63f + cell.y * 89.98f;
                        float sx = Mathf.Sin(ax);
                        float sy = Mathf.Sin(ay);
                        h = new Vector2(sx - Mathf.Floor(sx), sy - Mathf.Floor(sy));
                    }
                    Vector2 off = new Vector2(Mathf.Sin(h.y * angleOffset) * 0.5f + 0.5f, Mathf.Cos(h.x * angleOffset) * 0.5f + 0.5f);
                    float d = Vector2.Distance(lat + off, f);
                    if (d < md) md = d;
                }
            }
            return md;
        }

        private static float ComputeExpectedGradNoiseDet(Vector2 uv, float scale)
        {
            Vector2 p = uv * scale;
            Vector2 ip = new Vector2(Mathf.Floor(p.x), Mathf.Floor(p.y));
            Vector2 fp = p - ip;
            Vector2 Dir(float x, float y)
            {
                float h = Hash2D1DDet(x, y);
                return new Vector2(h - Mathf.Floor(h + 0.5f), Mathf.Abs(h) - 0.5f).normalized;
            }
            float d00 = Vector2.Dot(Dir(ip.x, ip.y), fp);
            float d01 = Vector2.Dot(Dir(ip.x, ip.y + 1f), fp - new Vector2(0f, 1f));
            float d10 = Vector2.Dot(Dir(ip.x + 1f, ip.y), fp - new Vector2(1f, 0f));
            float d11 = Vector2.Dot(Dir(ip.x + 1f, ip.y + 1f), fp - new Vector2(1f, 1f));
            float ux = fp.x * fp.x * fp.x * (fp.x * (fp.x * 6f - 15f) + 10f);
            float uy = fp.y * fp.y * fp.y * (fp.y * (fp.y * 6f - 15f) + 10f);
            return Mathf.Lerp(Mathf.Lerp(d00, d01, uy), Mathf.Lerp(d10, d11, uy), ux) + 0.5f;
        }

        [Test]
        public void V8_BlendNode_OpacitySlot3_SoftLightMode18_AndLinearLightAddSub12_GpuReadback()
        {
            const string blendGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_blend_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_base"" }, { ""m_Id"": ""n_src"" }, { ""m_Id"": ""n_blend"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_base"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_blend"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_src"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_blend"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_blend"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3Node"", ""m_ObjectId"": ""n_base"", ""m_Value"": { ""x"": 0.4, ""y"": 0.6, ""z"": 0.2 }, ""m_Slots"": [ { ""m_Id"": ""sb0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sb0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3Node"", ""m_ObjectId"": ""n_src"", ""m_Value"": { ""x"": 0.8, ""y"": 0.3, ""z"": 0.7 }, ""m_Slots"": [ { ""m_Id"": ""ss0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""ss0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlendNode"", ""m_ObjectId"": ""n_blend"", ""m_BlendMode"": 18, ""m_Slots"": [ { ""m_Id"": ""bl0"" }, { ""m_Id"": ""bl1"" }, { ""m_Id"": ""bl3"" }, { ""m_Id"": ""bl2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""bl0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""bl1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""bl3"", ""m_Id"": 3, ""m_DisplayName"": ""Opacity"", ""m_ShaderOutputName"": ""Opacity"", ""m_SlotType"": 0, ""m_Value"": 1.24 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""bl2"", ""m_Id"": 2, ""m_DisplayName"": ""Out"", ""m_ShaderOutputName"": ""Out"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_BlendSoftLight", blendGraph);
            Assert.IsNotNull(src);
            StringAssert.Contains("1.24", src, "BlendNode must read Opacity from input slot 3 (1.24), NOT output slot 2.");
            StringAssert.Contains("sqrt(", src, "BlendMode 18 must emit SoftLight (sqrt branch), NOT Screen.");

            // Also verify BlendMode 12 = LinearLightAddSub (s + 2*b - 1) and 17 = Screen
            string srcMode12 = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_Blend12", blendGraph.Replace("\"m_BlendMode\": 18", "\"m_BlendMode\": 12"));
            StringAssert.Contains("+ 2.0 *", srcMode12, "BlendMode 12 must emit LinearLightAddSub.");
            string srcMode17 = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_Blend17", blendGraph.Replace("\"m_BlendMode\": 18", "\"m_BlendMode\": 17"));
            StringAssert.DoesNotContain("sqrt(", srcMode17, "BlendMode 17 must emit Screen, not SoftLight.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            float SoftLight(float b, float s, float op)
            {
                float r1 = 2f * b * s + b * b * (1f - 2f * s);
                float r2 = Mathf.Sqrt(b) * (2f * s - 1f) + 2f * b * (1f - s);
                float r = s >= 0.5f ? r2 : r1;
                return b + (r - b) * op; // unclamped lerp!
            }
            float expR = SoftLight(0.4f, 0.8f, 1.24f);
            float expG = SoftLight(0.6f, 0.3f, 1.24f);
            float expB = SoftLight(0.2f, 0.7f, 1.24f);

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGBFloat));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.That(px.r, Is.EqualTo(expR).Within(0.02f), $"SoftLight Opacity=1.24 R mismatch (got {px.r}, expected {expR}; base=0.4, screen~0.88)");
            Assert.That(px.g, Is.EqualTo(expG).Within(0.02f), $"SoftLight Opacity=1.24 G mismatch (got {px.g}, expected {expG})");
            Assert.That(px.b, Is.EqualTo(expB).Within(0.02f), $"SoftLight Opacity=1.24 B mismatch (got {px.b}, expected {expB})");
        }

        [Test]
        public void V8_SampleGradientFixedStep001_AndScreenPositionFragmentDerivation()
        {
            const string graphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_grad_sp_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_sp"" }, { ""m_Id"": ""n_grad"" }, { ""m_Id"": ""n_sgrad"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_grad"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sgrad"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ScreenPositionNode"", ""m_ObjectId"": ""n_sp"", ""m_ScreenSpaceType"": 3, ""m_Slots"": [ { ""m_Id"": ""ssp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientNode"", ""m_ObjectId"": ""n_grad"", ""m_SerializableMode"": 1, ""m_SerializableColorKeys"": [ { ""x"": 1.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.5 }, { ""x"": 0.0, ""y"": 1.0, ""z"": 0.0, ""w"": 1.0 } ], ""m_SerializableAlphaKeys"": [ { ""x"": 1.0, ""y"": 0.0 }, { ""x"": 1.0, ""y"": 1.0 } ], ""m_Slots"": [ { ""m_Id"": ""sg0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientMaterialSlot"", ""m_ObjectId"": ""sg0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleGradient"", ""m_ObjectId"": ""n_sgrad"", ""m_Slots"": [ { ""m_Id"": ""ssg0"" }, { ""m_Id"": ""ssg1"" }, { ""m_Id"": ""ssg2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.GradientInputMaterialSlot"", ""m_ObjectId"": ""ssg0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssg1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ssg2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_GradSP", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("step(0.01, pos)", src, "Fixed-mode SampleGradient must use step(0.01, pos).");
            StringAssert.DoesNotContain("step(0.00001, pos)", src);
            StringAssert.Contains("_ScaledScreenParams.y", src);
            StringAssert.Contains("sg_ScaledScreenSize.y - input.positionCS.y", src);
            StringAssert.Contains("sg_NDCPos = sg_PixelPos / sg_ScaledScreenSize", src);
            StringAssert.Contains("_ScreenParams.x / _ScreenParams.y", src, "Tiled ScreenPosition must multiply X by screen aspect ratio.");
        }

        private sealed class SyntheticVfxTestTarget : Target
        {
            public override bool IsActive() => true;
            public override bool WorksWithSRP(RenderPipelineAsset scriptableRenderPipeline) => true;
            public override void GetActiveBlocks(ref TargetActiveBlockContext context)
            {
                context.AddBlock(BlockFields.VertexDescription.Position);
                context.AddBlock(BlockFields.SurfaceDescription.BaseColor);
                context.AddBlock(BlockFields.SurfaceDescription.Alpha);
            }
            public override void GetFields(ref TargetFieldContext context)
            {
                context.AddField(Fields.GraphVFX);
                context.AddField(Fields.GraphVertex);
                context.AddField(Fields.GraphPixel);
            }
            public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }
            public override void Setup(ref TargetSetupContext context)
            {
                var vfxVaryings = new StructDescriptor
                {
                    name = StructFields.Varyings.name,
                    packFields = true,
                    fields = new[]
                    {
                        StructFields.Varyings.positionCS,
                        StructFields.Varyings.positionWS,
                        StructFields.Varyings.normalWS,
                        StructFields.Varyings.tangentWS,
                        StructFields.Varyings.texCoord0,
                        StructFields.Varyings.texCoord1,
                        StructFields.Varyings.color,
                        StructFields.Varyings.screenPosition,
                        new FieldDescriptor("Varyings", "vfxColor", "", ShaderValueType.Float4, "", "", StructFieldOptions.Static, "nointerpolation"),
                    },
                };

                var additional = new AdditionalCommandCollection();
                additional.Add(new AdditionalCommandDescriptor("VFXDefines", "#define VFX_PARTICLE_PLANAR_PRIMITIVE 1"));
                additional.Add(new AdditionalCommandDescriptor("VFXParameterBuffer", "float _VfxIntensity;"));
                additional.Add(new AdditionalCommandDescriptor("VFXLoadPositionAttribute", "// VFX_TEST_LOAD_POS"));
                additional.Add(new AdditionalCommandDescriptor("VFXSetFragInputs", "// VFX_TEST_SET_FRAG"));
                additional.Add(new AdditionalCommandDescriptor("VFXPixelPropertiesAssign", "// VFX_TEST_PIXEL_ASSIGN"));

                var pass = new PassDescriptor
                {
                    displayName = "Sprite Unlit",
                    referenceName = "SHADERPASS_SPRITEUNLIT",
                    lightMode = "Universal2D",
                    structs = new StructCollection { Structs.Attributes, vfxVaryings, Structs.VertexDescriptionInputs, Structs.SurfaceDescriptionInputs },
                    renderStates = new RenderStateCollection
                    {
                        RenderState.Cull(Cull.Off),
                        RenderState.ZWrite(ZWrite.Off),
                        RenderState.Blend(Blend.SrcAlpha, Blend.OneMinusSrcAlpha),
                    },
                    pragmas = new PragmaCollection
                    {
                        Pragma.Target(ShaderModel.Target45),
                        Pragma.Vertex("vert"),
                        Pragma.Fragment("frag"),
                        Pragma.MultiCompileInstancing,
                    },
                    additionalCommands = additional,
                    validVertexBlocks = new[] { BlockFields.VertexDescription.Position },
                    validPixelBlocks = new[] { BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha },
                };

                context.AddSubShader(new SubShaderDescriptor
                {
                    pipelineTag = "UniversalPipeline",
                    renderType = "Transparent",
                    renderQueue = "Transparent",
                    passes = new PassCollection { pass },
                });
            }
        }

        [Test]
        public void V8_ShaderGraphImporter_GetShaderText_GenerationModeVfx_ProducesVertVfxAndHaveVfxModification()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sg_v8_vfx_" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tempDir);
            string graphPath = System.IO.Path.Combine(tempDir, "VfxFireTest.shadergraph");
            try
            {
                System.IO.File.WriteAllText(graphPath, BuildUrp2dSpriteLitDisplacedGraphJson());
                var assets = new AssetCollection();
                var vfxTarget = new SyntheticVfxTestTarget();

                string vfxSrc = ShaderGraphImporter.GetShaderText(
                    graphPath,
                    out var configuredTextures,
                    assets,
                    null,
                    GenerationMode.VFX,
                    new Target[] { vfxTarget });

                Assert.IsNotNull(vfxSrc);
                StringAssert.Contains("#define HAVE_VFX_MODIFICATION", vfxSrc);
                StringAssert.Contains("#pragma vertex VertVFX", vfxSrc);
                StringAssert.Contains("VisualEffectVertex.hlsl", vfxSrc);
                StringAssert.Contains("\"LightMode\" = \"Universal2D\"", vfxSrc);
                StringAssert.Contains("#define VFX_PARTICLE_PLANAR_PRIMITIVE 1", vfxSrc);
                StringAssert.Contains("nointerpolation float4 vfxColor", vfxSrc);
                StringAssert.Contains("VFX_SRP_ATTRIBUTES", vfxSrc);
                StringAssert.Contains("VFX_TEST_LOAD_POS", vfxSrc);
                StringAssert.Contains("VFX_TEST_SET_FRAG", vfxSrc);
                StringAssert.Contains("VFX_TEST_PIXEL_ASSIGN", vfxSrc);
                StringAssert.DoesNotContain("#pragma multi_compile_instancing", vfxSrc, "Conflicting general instancing pragma must be stripped in VFX mode.");
                Assert.IsNotNull(configuredTextures);
                Assert.IsTrue(configuredTextures.Exists(t => t.name == "_MainTex"), "GetShaderText must populate configuredTextures with graph Texture2D properties.");
            }
            finally
            {
                if (System.IO.Directory.Exists(tempDir))
                    System.IO.Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void V8_SpeedTree8And9NatureSubGraphs_NonNoopCodegenAndGpuCompilation()
        {
            const string speedTreeGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_st9_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_nrm"" }, { ""m_Id"": ""p_bb"" } ],
    ""m_Keywords"": [ { ""m_Id"": ""kw_bf"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" },
        { ""m_Id"": ""n_cfle"" },
        { ""m_Id"": ""n_wind"" },
        { ""m_Id"": ""n_kwbf"" },
        { ""m_Id"": ""n_bf_flip"" },
        { ""m_Id"": ""n_bf_mir"" },
        { ""m_Id"": ""n_bf_none"" },
        { ""m_Id"": ""n_pnrm"" },
        { ""m_Id"": ""n_pbb"" },
        { ""m_Id"": ""n_inorm"" },
        { ""m_Id"": ""n_billb"" },
        { ""m_Id"": ""n_ci_n"" },
        { ""m_Id"": ""n_ci_t"" },
        { ""m_Id"": ""n_ci_b"" },
        { ""m_Id"": ""n_vn"" },
        { ""m_Id"": ""n_vt"" },
        { ""m_Id"": ""n_vb"" },
        { ""m_Id"": ""b_vpos"" },
        { ""m_Id"": ""b_cin"" },
        { ""m_Id"": ""b_cit"" },
        { ""m_Id"": ""b_cib"" },
        { ""m_Id"": ""b_bc"" },
        { ""m_Id"": ""b_nws"" },
        { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vpos"" }, { ""m_Id"": ""b_cin"" }, { ""m_Id"": ""b_cit"" }, { ""m_Id"": ""b_cib"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nws"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cfle"" }, ""m_SlotId"": 115285942 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cfle"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_wind"" }, ""m_SlotId"": -848216056 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_wind"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vpos"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vn"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_cin"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vt"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_cit"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vb"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_cib"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_bf_flip"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_kwbf"" }, ""m_SlotId"": 3 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_bf_mir"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_kwbf"" }, ""m_SlotId"": 2 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_bf_none"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_kwbf"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pnrm"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": -2132036376 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ci_t"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": -1960380622 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ci_b"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": 2064554629 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ci_n"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": 2074262670 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_kwbf"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": -84633316 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_inorm"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_billb"" }, ""m_SlotId"": -536488307 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pbb"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_billb"" }, ""m_SlotId"": 1104155697 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_billb"" }, ""m_SlotId"": 3 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_nws"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_billb"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_nrm"", ""m_Name"": ""Normal Map"", ""m_DefaultReferenceName"": ""_Normal_Map"", ""m_DefaultType"": 3 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.BooleanShaderProperty"", ""m_ObjectId"": ""p_bb"", ""m_Name"": ""IsBillboard"", ""m_DefaultReferenceName"": ""_IsBillboard"", ""m_Value"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_bf"", ""m_Name"": ""Backface Normal Mode"", ""m_DefaultReferenceName"": ""_BACKFACE_NORMAL_MODE"", ""m_KeywordType"": 1, ""m_KeywordDefinition"": 0, ""m_KeywordScope"": 0, ""m_Value"": 1, ""m_Entries"": [ { ""id"": 3, ""displayName"": ""Flip"", ""referenceName"": ""FLIP"" }, { ""id"": 2, ""displayName"": ""Mirror"", ""referenceName"": ""MIRROR"" }, { ""id"": 1, ""displayName"": ""None"", ""referenceName"": ""NONE"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalVectorNode"", ""m_ObjectId"": ""n_vn"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""svn0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""svn0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TangentVectorNode"", ""m_ObjectId"": ""n_vt"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""svt0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""svt0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BitangentVectorNode"", ""m_ObjectId"": ""n_vb"", ""m_Space"": 2, ""m_Slots"": [ { ""m_Id"": ""svb0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""svb0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_cfle"", ""m_Name"": ""SpeedTree9CameraFacingLeafEffect"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""153b138ddd88e7b42a0c29bde1e7142c\""}}"", ""m_PropertyIds"": [ 115285942, 1676506751 ], ""m_PropertyGuids"": [ ""14cc25ba-b995-478e-9d66-13c304e58e96"", ""e666ebd7-9d99-4192-8bea-f431baeaedf5"" ], ""m_Slots"": [ { ""m_Id"": ""scfle_in0"" }, { ""m_Id"": ""scfle_in1"" }, { ""m_Id"": ""scfle_out1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scfle_in0"", ""m_Id"": 115285942, ""m_DisplayName"": ""ObjectSpacePosition"", ""m_ShaderOutputName"": ""Vector3_DF61F3B"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""scfle_in1"", ""m_Id"": 1676506751, ""m_DisplayName"": ""IsBillboard"", ""m_ShaderOutputName"": ""_IsBillboard"", ""m_SlotType"": 0, ""m_Value"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scfle_out1"", ""m_Id"": 1, ""m_DisplayName"": ""ObjectSpacePositionOut"", ""m_ShaderOutputName"": ""ObjectSpacePositionOut"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_wind"", ""m_Name"": ""SpeedTree9Wind"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""e8af7a3452f45f542a042fef4a52065a\""}}"", ""m_PropertyIds"": [ -848216056 ], ""m_PropertyGuids"": [ ""e817b56d-47f3-4894-b70a-ce5d21b83c30"" ], ""m_Slots"": [ { ""m_Id"": ""swind_in0"" }, { ""m_Id"": ""swind_out1"" }, { ""m_Id"": ""swind_out2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""swind_in0"", ""m_Id"": -848216056, ""m_DisplayName"": ""ObjectSpaceVertexPosition"", ""m_ShaderOutputName"": ""_ObjectSpaceVertexPosition"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""swind_out1"", ""m_Id"": 1, ""m_DisplayName"": ""AnimatedVertexObjectSpacePosition"", ""m_ShaderOutputName"": ""AnimatedVertexObjectSpacePosition"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""swind_out2"", ""m_Id"": 2, ""m_DisplayName"": ""ObjectSpaceMotionVector"", ""m_ShaderOutputName"": ""ObjectSpaceMotionVector"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4Node"", ""m_ObjectId"": ""n_bf_flip"", ""m_Value"": { ""x"": -1.0, ""y"": -1.0, ""z"": -1.0, ""w"": 1.0 }, ""m_Slots"": [ { ""m_Id"": ""sbf1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sbf1"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4Node"", ""m_ObjectId"": ""n_bf_mir"", ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": -1.0, ""w"": 1.0 }, ""m_Slots"": [ { ""m_Id"": ""sbf2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sbf2"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4Node"", ""m_ObjectId"": ""n_bf_none"", ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0, ""w"": 1.0 }, ""m_Slots"": [ { ""m_Id"": ""sbf3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sbf3"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.KeywordNode"", ""m_ObjectId"": ""n_kwbf"", ""m_Keyword"": { ""m_Id"": ""kw_bf"" }, ""m_Slots"": [ { ""m_Id"": ""skw0"" }, { ""m_Id"": ""skw3"" }, { ""m_Id"": ""skw2"" }, { ""m_Id"": ""skw1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw3"", ""m_Id"": 3, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pnrm"", ""m_Property"": { ""m_Id"": ""p_nrm"" }, ""m_Slots"": [ { ""m_Id"": ""spn0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""spn0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_pbb"", ""m_Property"": { ""m_Id"": ""p_bb"" }, ""m_Slots"": [ { ""m_Id"": ""spb0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""spb0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomInterpolatorNode"", ""m_ObjectId"": ""n_ci_n"", ""customBlockNodeName"": ""NormalWS"", ""m_Slots"": [ { ""m_Id"": ""scin0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scin0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomInterpolatorNode"", ""m_ObjectId"": ""n_ci_t"", ""customBlockNodeName"": ""TangentWS"", ""m_Slots"": [ { ""m_Id"": ""scit0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scit0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomInterpolatorNode"", ""m_ObjectId"": ""n_ci_b"", ""customBlockNodeName"": ""BitangentsWS"", ""m_Slots"": [ { ""m_Id"": ""scib0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scib0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_inorm"", ""m_Name"": ""SpeedTree8InterpolatedNormals"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""b04441f4a83ad224d92d547d170c366b\""}}"", ""m_PropertyIds"": [ 1032965081, -2132036376, -1960380622, 2064554629, 2074262670, -84633316, -192460265 ], ""m_PropertyGuids"": [ ""443a8276-ebab-492f-8944-92c7d0176480"", ""1819fe46-eaf2-4a0a-8410-726a791cf9a4"", ""bc51b4e9-7577-4362-b7e6-42b1a617f2b9"", ""bb51d5be-1c5f-4f70-987c-dccda73e1a4b"", ""f530f069-4b92-4c68-9e07-c51aba95e28f"", ""ed11de33-81e5-477a-9781-96cfb424ce55"", ""b6c0e362-24b8-4762-a71b-e3406a96c645"" ], ""m_Slots"": [ { ""m_Id"": ""sin_0"" }, { ""m_Id"": ""sin_1"" }, { ""m_Id"": ""sin_2"" }, { ""m_Id"": ""sin_3"" }, { ""m_Id"": ""sin_4"" }, { ""m_Id"": ""sin_5"" }, { ""m_Id"": ""sin_6"" }, { ""m_Id"": ""sin_o1"" }, { ""m_Id"": ""sin_o2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""sin_0"", ""m_Id"": 1032965081, ""m_ShaderOutputName"": ""Enable_Normal_Map"", ""m_SlotType"": 0, ""m_Value"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sin_1"", ""m_Id"": -2132036376, ""m_ShaderOutputName"": ""Normal_Map"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sin_2"", ""m_Id"": -1960380622, ""m_ShaderOutputName"": ""Interpolated_Tangent_WS"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sin_3"", ""m_Id"": 2064554629, ""m_ShaderOutputName"": ""Interpolated_Bitangent_WS"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sin_4"", ""m_Id"": 2074262670, ""m_ShaderOutputName"": ""Interpolated_Normal_WS"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sin_5"", ""m_Id"": -84633316, ""m_ShaderOutputName"": ""Backside_Normal_Transform_TS"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""sin_6"", ""m_Id"": -192460265, ""m_ShaderOutputName"": ""Transform_Backside_Normals"", ""m_SlotType"": 0, ""m_Value"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sin_o1"", ""m_Id"": 1, ""m_ShaderOutputName"": ""NormalWS"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sin_o2"", ""m_Id"": 2, ""m_ShaderOutputName"": ""NormalTS"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_billb"", ""m_Name"": ""SpeedTree8Billboard"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""89c32740b629abb41bf9b65e3a64c373\""}}"", ""m_PropertyIds"": [ 450955393, -536488307, -1260964465, 1104155697 ], ""m_PropertyGuids"": [ ""216f4550-278e-4d71-9e9a-1c0b9f01d7a0"", ""dc429218-0d47-4499-a598-313c6fb35a0c"", ""18597a1e-ce8e-4f3c-9807-62165cf4b0ad"", ""3ba953e7-b179-47dd-8997-cbca07eb0d0b"" ], ""m_Slots"": [ { ""m_Id"": ""sbb_0"" }, { ""m_Id"": ""sbb_1"" }, { ""m_Id"": ""sbb_2"" }, { ""m_Id"": ""sbb_3"" }, { ""m_Id"": ""sbb_o1"" }, { ""m_Id"": ""sbb_o2"" }, { ""m_Id"": ""sbb_o3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbb_0"", ""m_Id"": 450955393, ""m_ShaderOutputName"": ""Vector1_B7478AA2"", ""m_SlotType"": 0, ""m_Value"": 8.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbb_1"", ""m_Id"": -536488307, ""m_ShaderOutputName"": ""Vector3_F863C863"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbb_2"", ""m_Id"": -1260964465, ""m_ShaderOutputName"": ""Vector1_2E103E32"", ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""sbb_3"", ""m_Id"": 1104155697, ""m_ShaderOutputName"": ""Boolean_1A7045BA"", ""m_SlotType"": 0, ""m_Value"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbb_o1"", ""m_Id"": 1, ""m_ShaderOutputName"": ""Opacity"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbb_o2"", ""m_Id"": 2, ""m_ShaderOutputName"": ""NormalTangentSpace"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbb_o3"", ""m_Id"": 3, ""m_ShaderOutputName"": ""NormalWorldSpace"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vpos"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""sbvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sbvp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_cin"", ""m_SerializedDescriptor"": ""VertexDescription.NormalWS#3"", ""m_Slots"": [ { ""m_Id"": ""sbcin"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbcin"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_cit"", ""m_SerializedDescriptor"": ""VertexDescription.TangentWS#3"", ""m_Slots"": [ { ""m_Id"": ""sbcit"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbcit"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_cib"", ""m_SerializedDescriptor"": ""VertexDescription.BitangentsWS#3"", ""m_Slots"": [ { ""m_Id"": ""sbcib"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbcib"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.85, ""y"": 0.45, ""z"": 0.12 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nws"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalWS"", ""m_Slots"": [ { ""m_Id"": ""sbnws"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbnws"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_SpeedTree9", speedTreeGraph);
            Assert.IsNotNull(src);
            StringAssert.Contains("ST9CameraFacingLeaf", src, "SpeedTree9CameraFacingLeafEffect SubGraph must inline live leaf-card facing code.");
            StringAssert.Contains("#include_with_pragmas", src, "SpeedTree9Wind SubGraph must include SpeedTree9Wind.hlsl via #include_with_pragmas.");
            StringAssert.Contains("SpeedTree9ComputeWind_float", src, "SpeedTree9Wind SubGraph must invoke SpeedTree9ComputeWind_float.");
            StringAssert.Contains("ST8InterpolatedNormals", src, "SpeedTree8InterpolatedNormals SubGraph must inline normal map + backface transform.");
            StringAssert.Contains("SV_IsFrontFace", src, "SpeedTree8InterpolatedNormals/Billboard must wire SV_IsFrontFace.");
            StringAssert.Contains("ST8Billboard", src, "SpeedTree8Billboard SubGraph must inline billboard opacity/normal transform.");
            StringAssert.Contains("_BACKFACE_NORMAL_MODE_FLIP", src);
            StringAssert.Contains("sg_ci_NormalWS", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "SpeedTree9 combined SubGraph shader must compile with 0 errors.");

            var mat = Track(new Material(shader));
            mat.SetTexture("_Normal_Map", CreateSolidTexture(new Color(0.5f, 0.5f, 1.0f, 0.5f)));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                // Quad winding {0,1,2} viewed from +Z is back-facing, so ST8InterpolatedNormals with default
                // _BACKFACE_NORMAL_MODE_MIRROR flips normalTS.z -> normalWS = (0, 0, -1); lighting from -Z
                // verifies both normal map unpacking and SV_IsFrontFace backside normal mirroring on GPU.
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, -1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1f));
                cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px = ReadCenterPixel(rt);
            Assert.Greater(px.r, 0.40f, $"SpeedTree9 lit foliage must render warm autumn orange (not black), got {px}");
            Assert.Greater(px.r, px.b + 0.25f, $"SpeedTree9 lit foliage red channel must dominate blue, got {px}");
        }

        [Test]
        public void V8_CustomFunctionHygiene_IncludeWithPragmas_AndFloat3WorldPosPrecision()
        {
            // Verify CustomFunctionNode file include emits #include_with_pragmas and, on a _half-only HLSL function,
            // casts half3 params to (half3) while preserving float3 precision on float3 PositionWS without (half3) truncation.
            string hlslAssetPath = "Assets/__SG_TestV8HalfWorldPos.hlsl";
            bool createdHlsl = false;
            try
            {
                Assert.IsTrue(System.IO.Directory.Exists("Assets"), "Test project Assets/ directory must exist.");
                System.IO.File.WriteAllText(hlslAssetPath,
                    "void EvalWorldPosTint_half(float3 PositionWS, half3 Tint, out half3 OutCol)\n{\n    OutCol = saturate(Tint + (half3)(PositionWS * 0.0));\n}\n");
                AssetDatabase.ImportAsset(hlslAssetPath, ImportAssetOptions.ForceSynchronousImport);
                string hlslGuid = AssetDatabase.AssetPathToGUID(hlslAssetPath) ?? string.Empty;
                Assert.IsFalse(string.IsNullOrEmpty(hlslGuid), "Temp _half HLSL asset must have a valid GUID.");
                createdHlsl = true;

                string cfGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_cf_v8"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_pos"" }, { ""m_Id"": ""n_tint"" }, { ""m_Id"": ""n_cf"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_tint"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 2, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorNode"", ""m_ObjectId"": ""n_tint"", ""m_Color"": { ""color"": { ""r"": 0.15, ""g"": 0.85, ""b"": 0.30, ""a"": 1.0 } }, ""m_Slots"": [ { ""m_Id"": ""st0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""st0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CustomFunctionNode"", ""m_ObjectId"": ""n_cf"", ""m_SourceType"": 0, ""m_FunctionName"": ""EvalWorldPosTint"", ""m_FunctionSource"": """ + hlslGuid + @""", ""m_Slots"": [ { ""m_Id"": ""s0"" }, { ""m_Id"": ""s1"" }, { ""m_Id"": ""s2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""PositionWS"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""Tint"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""OutCol"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
                string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_CFHygiene", cfGraph);
                Assert.IsNotNull(src);
                StringAssert.Contains("#include_with_pragmas \"Assets/__SG_TestV8HalfWorldPos.hlsl\"", src, "CustomFunction file includes must emit #include_with_pragmas.");
                StringAssert.Contains("EvalWorldPosTint_half(sg_PositionWS, (half3)(", src, "Must resolve _half-only HLSL entry point, keep float3 sg_PositionWS uncast, and cast half3 Tint to (half3).");
                StringAssert.DoesNotContain("(half3)(sg_PositionWS)", src, "float3 PositionWS parameter in a _half function must retain float3 precision without (half3) truncation.");

                if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

                Shader.globalRenderPipeline = "UniversalPipeline";
                var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
                Assert.IsNotNull(shader);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Shader invoking _half CustomFunction with float3 PositionWS must compile cleanly.");
                var mat = Track(new Material(shader));
                var mesh = CreateQuadMesh(1.0f);
                var rt = Track(new RenderTexture(16, 16, 0, RenderTextureFormat.ARGB32));
                rt.Create();
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, Color.black);
                    cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color px = ReadCenterPixel(rt);
                Assert.Greater(px.g, 0.70f, $"_half CustomFunction output must render bright green on GPU, got {px}");
            }
            finally
            {
                if (createdHlsl)
                    AssetDatabase.DeleteAsset(hlslAssetPath);
            }
        }

        [Test]
        public void V8_Sprite2D_UnitySpriteColorTint_And_Lit3D_BakedGI_ShadowCaster_Target45_And_DynamicVectorDefaults()
        {
            // 1. 2D SpriteLit must apply unity_SpriteColor in vertex shader and pass sg_NDCPos.xy to InitializeInputData.
            const string sprite2DGraph = @"
{ ""m_SGVersion"": 3, ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"", ""m_ObjectId"": ""g_2d_tint"", ""m_Path"": ""Shader Graphs"", ""m_Properties"": [], ""m_Nodes"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ], ""m_VertexContext"": { ""m_Blocks"": [] }, ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] }, ""m_Edges"": [], ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ] }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_sl"" } }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteLitSubTarget"", ""m_ObjectId"": ""t_sl"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src2D = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_Sprite2DTint", sprite2DGraph);
            Assert.IsNotNull(src2D);
            StringAssert.Contains("input.color * unity_SpriteColor", src2D, "2D Sprite ShaderGraph must apply unity_SpriteColor in vertex stage so SpriteRenderer.color tints sprites.");
            StringAssert.Contains("SetUpSpriteInstanceProperties();", src2D, "2D Sprite ShaderGraph must call SetUpSpriteInstanceProperties().");
            StringAssert.Contains("InitializeInputData(input.uv0.xy, (half2)sg_NDCPos.xy, inputData);", src2D, "2D SpriteLit lighting UV must use sg_NDCPos.xy (not inverted sg_ScreenPosNorm.xy).");

            // 2. 3D Lit must handle LIGHTMAP_ON / PROBE_VOLUMES_L1 (single APV under Unbound URP) / SampleSH GI,
            //    declare _LightDirection in ShadowCaster, use #pragma target 4.5, and preserve all-unconnected KeywordNode 4D defaults.
            const string lit3DGraph = @"
{ ""m_SGVersion"": 3, ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"", ""m_ObjectId"": ""g_3d_gi"", ""m_Path"": ""Shader Graphs"", ""m_Properties"": [], ""m_Keywords"": [ { ""m_Id"": ""kw_bf"" } ], ""m_Nodes"": [ { ""m_Id"": ""n_kw"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ], ""m_VertexContext"": { ""m_Blocks"": [] }, ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] }, ""m_Edges"": [ { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_kw"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } } ], ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ] }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""t_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_CastShadows"": true }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""t_lit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_bf"", ""m_Name"": ""Mode"", ""m_DefaultReferenceName"": ""_TEST_MODE"", ""m_KeywordType"": 1, ""m_KeywordDefinition"": 0, ""m_KeywordScope"": 0, ""m_Entries"": [ { ""id"": 2, ""displayName"": ""Mirror"", ""referenceName"": ""MIRROR"" }, { ""id"": 1, ""displayName"": ""None"", ""referenceName"": ""NONE"" } ], ""m_Value"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.KeywordNode"", ""m_ObjectId"": ""n_kw"", ""m_Keyword"": { ""m_Id"": ""kw_bf"" }, ""m_Slots"": [ { ""m_Id"": ""skw0"" }, { ""m_Id"": ""skw2"" }, { ""m_Id"": ""skw1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": -1.0, ""w"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""skw1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.2, ""y"": 0.85, ""z"": 0.3, ""w"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src3D = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_Lit3DGI", lit3DGraph);
            Assert.IsNotNull(src3D);
            StringAssert.Contains("EvaluateAdaptiveProbeVolume(", src3D, "3D Lit ShaderGraph must evaluate APV when PROBE_VOLUMES_L1/L2 is active under Unity URP.");
            StringAssert.Contains("#if defined(UNBOUND_URP_LIGHTING_INCLUDED)", src3D, "3D Lit ShaderGraph must avoid redundant double APV evaluation under Unbound URP.");
            StringAssert.Contains("inputData.bakedGI = SampleSH(nWS);", src3D, "3D Lit ShaderGraph must fall back to SampleSH(nWS) on dynamic meshes without LIGHTMAP_ON.");
            StringAssert.Contains("float3 _LightDirection;", src3D, "3D ShadowCaster pass must declare _LightDirection when not defined by Shadows.hlsl.");
            StringAssert.Contains("#pragma target 4.5", src3D, "3D Lit passes with DOTS_INSTANCING_ON must emit #pragma target 4.5.");
            StringAssert.Contains("float4(1.0, 1.0, -1.0, 1.0)", src3D, "All-unconnected KeywordNode DynamicVectorMaterialSlot must preserve all 4 components.");

            // 3. Mixed connected/unconnected DynamicVectorMaterialSlot regression:
            //    - Multiply(connected Float1=0.40, unconnected {2,0,0,0}) must stay Float1 (splat to RGB 0.80, NOT zero G/B!).
            //    - Distance(connected Float3=(0.5,0.5,0.5), unconnected {0.5,0.5,0.5,0}) must stay Float3 (distance 0.0, NOT 1.0!).
            const string mixedMulGraph = @"
{ ""m_SGVersion"": 3, ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"", ""m_ObjectId"": ""g_mix_mul"", ""m_Path"": ""Shader Graphs"", ""m_Properties"": [], ""m_Nodes"": [ { ""m_Id"": ""n_v1"" }, { ""m_Id"": ""n_mul"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ], ""m_VertexContext"": { ""m_Blocks"": [] }, ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] }, ""m_Edges"": [ { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_v1"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 0 } }, { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_mul"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } } ], ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ] }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1Node"", ""m_ObjectId"": ""n_v1"", ""m_Value"": 0.4, ""m_Slots"": [ { ""m_Id"": ""sv0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sv0"", ""m_Id"": 0, ""m_SlotType"": 1, ""m_Value"": 0.4 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.MultiplyNode"", ""m_ObjectId"": ""n_mul"", ""m_Slots"": [ { ""m_Id"": ""sm0"" }, { ""m_Id"": ""sm1"" }, { ""m_Id"": ""sm2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sm0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sm1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""x"": 2.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sm2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            const string mixedDistGraph = @"
{ ""m_SGVersion"": 3, ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"", ""m_ObjectId"": ""g_mix_dist"", ""m_Path"": ""Shader Graphs"", ""m_Properties"": [], ""m_Nodes"": [ { ""m_Id"": ""n_v3"" }, { ""m_Id"": ""n_dist"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ], ""m_VertexContext"": { ""m_Blocks"": [] }, ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] }, ""m_Edges"": [ { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_v3"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_dist"" }, ""m_SlotId"": 0 } }, { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_dist"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } } ], ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ] }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3Node"", ""m_ObjectId"": ""n_v3"", ""m_Value"": { ""x"": 0.5, ""y"": 0.5, ""z"": 0.5 }, ""m_Slots"": [ { ""m_Id"": ""sv3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sv3"", ""m_Id"": 0, ""m_SlotType"": 1, ""m_Value"": { ""x"": 0.5, ""y"": 0.5, ""z"": 0.5 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DistanceNode"", ""m_ObjectId"": ""n_dist"", ""m_Slots"": [ { ""m_Id"": ""sd0"" }, { ""m_Id"": ""sd1"" }, { ""m_Id"": ""sd2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sd0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sd1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.5, ""y"": 0.5, ""z"": 0.5, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sd2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string srcMul = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_MixMul", mixedMulGraph);
            string srcDist = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_MixDist", mixedDistGraph);
            StringAssert.DoesNotContain("float4(2.0, 0.0, 0.0, 0.0)", srcMul, "Multiply(Float1, unconnected DynamicVector) must adopt connected Float1 width instead of promoting to Float4.");
            StringAssert.Contains("float3(0.5, 0.5, 0.5)", srcDist, "Distance(Float3, unconnected DynamicVector) must adopt connected Float3 width (never pad w=1.0).");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(16, 16, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            // GPU compile + render 2D SpriteLit with unity_SpriteColor tint
            var sh2D = Track(ShaderUtil.CreateShaderAsset(src2D, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(sh2D), "2D SpriteLit shader must compile cleanly.");
            var mat2D = Track(new Material(sh2D));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_ShapeLightActiveMask", Vector4.zero);
                cmd.SetGlobalFloat("_HDREmulationScale", 1.0f);
                cmd.SetGlobalVector("unity_SpriteColor", new Vector4(0.25f, 0.85f, 0.40f, 1.0f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat2D, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px2D = ReadCenterPixel(rt);
            Assert.Greater(px2D.g, 0.70f, $"2D SpriteLit tinted with unity_SpriteColor must render bright green, got {px2D}");

            // GPU compile + render 3D Lit with dynamic GI + angled directional light
            var sh3D = Track(ShaderUtil.CreateShaderAsset(src3D, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(sh3D), "3D Lit shader must compile cleanly.");
            var mat3D = Track(new Material(sh3D));
            mat3D.EnableKeyword("_TEST_MODE_NONE");
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0.6f, 0.6f, 0.529f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1.0f, 1.0f, 1.0f, 1.0f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1.0f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat3D, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color px3D = ReadCenterPixel(rt);
            Assert.Greater(px3D.g, 0.35f, $"3D Lit shader must render lit green on GPU (not pitch black), got {px3D}");
            Assert.Greater(px3D.g, px3D.r + 0.10f, $"3D Lit green channel must dominate red, got {px3D}");

            // GPU readback: Multiply(Float1=0.4, unconnected {2,0,0,0}) must output RGB=(0.8,0.8,0.8) (not zero G/B!)
            var shMul = Track(ShaderUtil.CreateShaderAsset(srcMul, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shMul));
            var matMul = Track(new Material(shMul));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, matMul, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxMul = ReadCenterPixel(rt);
            Assert.That(pxMul.r, Is.EqualTo(0.8f).Within(0.05f), $"Multiply(0.4, 2) R must be ~0.8, got {pxMul}");
            Assert.That(pxMul.g, Is.EqualTo(0.8f).Within(0.05f), $"Multiply(0.4, 2) G must NOT be zeroed by Float4 promotion, got {pxMul}");
            Assert.That(pxMul.b, Is.EqualTo(0.8f).Within(0.05f), $"Multiply(0.4, 2) B must NOT be zeroed by Float4 promotion, got {pxMul}");

            // GPU readback: Distance((0.5,0.5,0.5), unconnected {0.5,0.5,0.5,0}) must output 0.0 (not 1.0!)
            var shDist = Track(ShaderUtil.CreateShaderAsset(srcDist, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shDist));
            var matDist = Track(new Material(shDist));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.white);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, matDist, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxDist = ReadCenterPixel(rt);
            Assert.Less(pxDist.r, 0.05f, $"Distance(Float3(0.5), unconnected DynamicVector(0.5,0.5,0.5,0)) must be ~0.0 (never 1.0 from w=1 padding), got {pxDist}");
        }

        [Test]
        public void V8_AllEightBuiltInSpeedTreeSubGraphs_AreRealImplementations_ZeroStubs_And_ColorAlphaSamplesBaseMap()
        {
            string[] expectedSubGraphs = new[]
            {
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8Billboard.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8CameraFacingLeafEffect.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8ColorAlpha.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8InterpolatedNormals.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8LODTransition.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8Wind.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9CameraFacingLeafEffect.shadersubgraph",
                "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9Wind.shadersubgraph",
            };

            for (int i = 0; i < expectedSubGraphs.Length; i++)
            {
                string virtualPath = expectedSubGraphs[i];
                string diskPath = System.IO.Path.GetFullPath(virtualPath);
                if (!System.IO.File.Exists(diskPath))
                {
                    string alt = virtualPath.Replace("Packages/com.unity.shadergraph/", "Packages/com.unbound.shadergraph/");
                    diskPath = System.IO.Path.GetFullPath(alt);
                }
                Assert.IsTrue(System.IO.File.Exists(diskPath), $"Built-in SpeedTree SubGraph missing: {virtualPath}");
                string raw = System.IO.File.ReadAllText(diskPath);
                Assert.Greater(raw.Length, 1500, $"Built-in SpeedTree SubGraph {virtualPath} is too small ({raw.Length} bytes) and must not be an empty stub.");
                var parsed = UnityEditor.ShaderGraph.CodeGen.ParsedGraph.Parse(raw);
                Assert.IsTrue(parsed.IsValid, $"Built-in SpeedTree SubGraph {virtualPath} must parse validly.");
                Assert.IsFalse(string.IsNullOrEmpty(parsed.OutputNodeId), $"Built-in SpeedTree SubGraph {virtualPath} must define an m_OutputNode.");
                Assert.GreaterOrEqual(parsed.NodesById.Count, 4, $"Built-in SpeedTree SubGraph {virtualPath} must contain real graph nodes (not an empty stub).");

                if (virtualPath.EndsWith("SpeedTree9CameraFacingLeafEffect.shadersubgraph", StringComparison.Ordinal))
                {
                    StringAssert.Contains("UV3.w > 0.5", raw, "SpeedTree9CameraFacingLeafEffect must gate on SpeedTree 9 facing flag UV2.w/UV3.w, never on non-zero BranchWind2 UV2.xy.");
                }
                if (virtualPath.EndsWith("SpeedTree8ColorAlpha.shadersubgraph", StringComparison.Ordinal))
                {
                    StringAssert.Contains("SampleTexture2DNode", raw, "SpeedTree8ColorAlpha must sample BaseMap texture (never fall back to flat white).");
                    StringAssert.Contains("ST8ColorAlpha", raw, "SpeedTree8ColorAlpha must apply tint, hue variation, and seam alpha.");
                }
            }

            // Codegen + GPU compile & readback covering ALL 4 SpeedTree8 SubGraphs (Wind, ColorAlpha, CameraFacingLeafEffect, LODTransition)
            // plus SpeedTree9Wind in the same shader (verifying shared _ST_Wind* uniform guards prevent redefinition errors).
            const string st8FullGraph = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_st8_full"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_main"" } ],
    ""m_Nodes"": [
        { ""m_Id"": ""n_pos"" }, { ""m_Id"": ""n_nrm"" }, { ""m_Id"": ""n_tan"" },
        { ""m_Id"": ""n_cf"" }, { ""m_Id"": ""n_lod"" }, { ""m_Id"": ""n_w8"" }, { ""m_Id"": ""n_w9"" },
        { ""m_Id"": ""n_tex"" }, { ""m_Id"": ""n_ca"" },
        { ""m_Id"": ""b_vp"" }, { ""m_Id"": ""b_vn"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" }
    ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vp"" }, { ""m_Id"": ""b_vn"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_nrm"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 11 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_tan"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 12 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_lod"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_lod"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_w8"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cf"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_w8"" }, ""m_SlotId"": 11 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_w8"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_w9"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_w9"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vp"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_w8"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vn"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_tex"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_ca"" }, ""m_SlotId"": 10 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ca"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_ca"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_main"", ""m_Name"": ""BaseMap"", ""m_DefaultReferenceName"": ""_MainTex"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ { ""m_Id"": ""s_pos"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_pos"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalVectorNode"", ""m_ObjectId"": ""n_nrm"", ""m_Space"": 0, ""m_Slots"": [ { ""m_Id"": ""s_nrm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_nrm"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TangentVectorNode"", ""m_ObjectId"": ""n_tan"", ""m_Space"": 0, ""m_Slots"": [ { ""m_Id"": ""s_tan"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_tan"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_tex"", ""m_Property"": { ""m_Id"": ""p_main"" }, ""m_Slots"": [ { ""m_Id"": ""s_tex"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_tex"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_cf"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""a25ccbab939c2561910f647ec4caf9ce\""}}"", ""m_Slots"": [ { ""m_Id"": ""scf_in0"" }, { ""m_Id"": ""scf_in1"" }, { ""m_Id"": ""scf_in2"" }, { ""m_Id"": ""scf_o1"" }, { ""m_Id"": ""scf_o2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf_in0"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpacePosition"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf_in1"", ""m_Id"": 11, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpaceNormal"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf_in2"", ""m_Id"": 12, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpaceTangent"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""ObjectSpacePositionOut"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""scf_o2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""ObjectSpaceNormalOut"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_lod"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""3f802767de1c21db9cb634bed62fc4e0\""}}"", ""m_Slots"": [ { ""m_Id"": ""slod_in0"" }, { ""m_Id"": ""slod_o1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""slod_in0"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpacePosition"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""slod_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""ObjectSpacePositionOut"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_w8"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""6344e31d83058642b5edb0e12998cee7\""}}"", ""m_Slots"": [ { ""m_Id"": ""sw8_in0"" }, { ""m_Id"": ""sw8_in1"" }, { ""m_Id"": ""sw8_o1"" }, { ""m_Id"": ""sw8_o2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw8_in0"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpacePosition"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw8_in1"", ""m_Id"": 11, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpaceNormal"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw8_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""ObjectSpacePositionOut"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw8_o2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""ObjectSpaceNormalOut"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_w9"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""ddcb6299ac882d4f6c2d6afadaad9272\""}}"", ""m_Slots"": [ { ""m_Id"": ""sw9_in0"" }, { ""m_Id"": ""sw9_o1"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw9_in0"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_ObjectSpacePosition"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw9_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""PositionOS"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_ca"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""f254e29314775a8118cdb8b68389ddc9\""}}"", ""m_Slots"": [ { ""m_Id"": ""sca_in0"" }, { ""m_Id"": ""sca_o1"" }, { ""m_Id"": ""sca_o2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sca_in0"", ""m_Id"": 10, ""m_SlotType"": 0, ""m_ShaderOutputName"": ""_MainTex"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sca_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""Color"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sca_o2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_ShaderOutputName"": ""Alpha"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vp"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""sbvp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""sbvp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vn"", ""m_SerializedDescriptor"": ""VertexDescription.Normal"", ""m_Slots"": [ { ""m_Id"": ""sbvn"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""sbvn"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string srcSt8 = ShaderGraphImporter.GenerateShaderSourceFromText("SG_V8_SpeedTree8All", st8FullGraph);
            Assert.IsNotNull(srcSt8);
            StringAssert.Contains("#include_with_pragmas \"Packages/", srcSt8, "SpeedTree8Wind SubGraph must emit #include_with_pragmas.");
            StringAssert.Contains("/ShaderGraphLibrary/Nature/SpeedTree8Wind.hlsl\"", srcSt8, "SpeedTree8Wind SubGraph must resolve and include SpeedTree8Wind.hlsl via GUID.");
            StringAssert.Contains("SpeedTree8Wind_float(", srcSt8, "SpeedTree8Wind SubGraph must emit SpeedTree8Wind_float call (not collapse vertices to zero).");
            StringAssert.Contains("SpeedTree9ComputeWind_float(", srcSt8, "SpeedTree9Wind SubGraph must coexist cleanly with SpeedTree8Wind.hlsl.");
            StringAssert.Contains("SAMPLE_TEXTURE2D(_MainTex", srcSt8, "SpeedTree8ColorAlpha SubGraph must sample _MainTex.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shaderSt8 = Track(ShaderUtil.CreateShaderAsset(srcSt8, false));
            Assert.IsNotNull(shaderSt8);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shaderSt8), "Shader combining all 4 SpeedTree8 SubGraphs + SpeedTree9Wind must compile with 0 errors.");

            var matSt8 = Track(new Material(shaderSt8));
            matSt8.SetTexture("_MainTex", CreateSolidTexture(new Color(0.15f, 0.85f, 0.75f, 1.0f)));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0.6f, 0.6f, 0.529f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1.0f, 1.0f, 1.0f, 1.0f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.35f, 1.0f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0f, 0f, -2f)), Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f));
                cmd.DrawMesh(mesh, Matrix4x4.identity, matSt8, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color pxSt8 = ReadCenterPixel(rt);
            Assert.Greater(pxSt8.g, 0.35f, $"SpeedTree8 full pipeline (Wind+LOD+CameraFacing+ColorAlpha) must render visible teal foliage (not collapsed to zero), got {pxSt8}");
            Assert.Greater(pxSt8.b, 0.30f, $"SpeedTree8ColorAlpha must preserve bound teal blue channel, got {pxSt8}");
            Assert.Greater(pxSt8.g, pxSt8.r + 0.15f, $"SpeedTree8ColorAlpha green channel must dominate red (not flat white), got {pxSt8}");
        }

        private sealed class SyntheticVfx2DPreIncTarget : Target
        {
            private readonly bool m_WithPreIncludes;
            public SyntheticVfx2DPreIncTarget(bool withPreIncludes) => m_WithPreIncludes = withPreIncludes;
            public override bool IsActive() => true;
            public override bool WorksWithSRP(RenderPipelineAsset scriptableRenderPipeline) => true;
            public override void Setup(ref TargetSetupContext context)
            {
                var includes = new IncludeCollection();
                if (m_WithPreIncludes)
                {
                    includes.Add("Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl", IncludeLocation.Pregraph);
                    includes.Add("Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl", IncludeLocation.Pregraph);
                    includes.Add("Packages/com.unity.shadergraph/ShaderGraphLibrary/Functions.hlsl", IncludeLocation.Pregraph);
                    includes.Add("Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl", IncludeLocation.Postgraph);
                }
                var pass = new PassDescriptor
                {
                    displayName = "Sprite Unlit VFX",
                    lightMode = "Universal2D",
                    includes = includes,
                    pragmas = new PragmaCollection
                    {
                        Pragma.Target(ShaderModel.Target35),
                        Pragma.Vertex("VertVFX"),
                        Pragma.Fragment("Frag"),
                    },
                    validPixelBlocks = new[] { BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha },
                };
                context.AddSubShader(new SubShaderDescriptor
                {
                    pipelineTag = "UniversalPipeline",
                    renderType = "Transparent",
                    renderQueue = "Transparent",
                    passes = new PassCollection { pass },
                });
            }
            public override void GetFields(ref TargetFieldContext context) { }
            public override void GetActiveBlocks(ref TargetActiveBlockContext context) { }
            public override void GetPropertiesGUI(ref TargetPropertyGUIContext context, Action onChange, Action<string> registerUndo) { }
        }

        [Test]
        public void V8_Vfx2D_CameraSortingLayerTexture_IncludesLightingUtilityBeforeProperties_AndGuardsDeclaration()
        {
            const string vfxWaterJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_vfx_w2d"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_cslt"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_cslt"" }, { ""m_Id"": ""n_samp"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cslt"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 7 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_su"" } }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalSpriteUnlitSubTarget"", ""m_ObjectId"": ""st_su"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_cslt"", ""m_Name"": ""CameraSortingLayerTexture"", ""m_OverrideReferenceName"": ""_CameraSortingLayerTexture"", ""m_GeneratePropertyBlock"": false }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_cslt"", ""m_Property"": { ""m_Id"": ""p_cslt"" }, ""m_Slots"": [ { ""m_Id"": ""sw0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""sws0"" }, { ""m_Id"": ""sws1"" }, { ""m_Id"": ""sws2"" }, { ""m_Id"": ""sws7"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sws0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sws1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""sws2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sws7"", ""m_Id"": 7, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbbc"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sbal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sg_v8_vfx2d_" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tempDir);
            string graphPath = System.IO.Path.Combine(tempDir, "VfxWater2DTest.shadergraph");
            try
            {
                System.IO.File.WriteAllText(graphPath, vfxWaterJson);
                foreach (bool withPreInc in new[] { false, true })
                {
                    var assets = new AssetCollection();
                    string src = ShaderGraphImporter.GetShaderText(
                        graphPath, out _, assets, null, GenerationMode.VFX,
                        new Target[] { new SyntheticVfx2DPreIncTarget(withPreInc) });
                    Assert.IsNotNull(src, $"2D VFX shader generation failed (withPreInc={withPreInc}).");
                    int incIdx = src.IndexOf("Shaders/2D/Include/LightingUtility.hlsl", StringComparison.Ordinal);
                    int guardIdx = src.IndexOf("#if !defined(UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED)", StringComparison.Ordinal);
                    int texIdx = guardIdx >= 0 ? src.IndexOf("TEXTURE2D(_CameraSortingLayerTexture);", guardIdx, StringComparison.Ordinal) : -1;
                    Assert.Greater(incIdx, 0, $"2D VFX pass (withPreInc={withPreInc}) must include LightingUtility.hlsl.");
                    Assert.Greater(guardIdx, incIdx, $"LightingUtility.hlsl must appear BEFORE the UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED guard (withPreInc={withPreInc}).");
                    Assert.Greater(texIdx, guardIdx, $"TEXTURE2D(_CameraSortingLayerTexture) must appear inside the UNBOUND_URP_LIGHTING_UTILITY_2D_INCLUDED guard (withPreInc={withPreInc}).");
                }
            }
            finally
            {
                if (System.IO.Directory.Exists(tempDir))
                    System.IO.Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void V8R3_Urp3dLit_EmitsReflectionProbeBoxProjectionPragma_InForwardAndGBuffer()
        {
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_BoxProj", BuildUrp3dLitTriplanarGraphJson());
            Assert.IsNotNull(src);
            int fwdIdx = src.IndexOf("\"LightMode\" = \"UniversalForward\"", StringComparison.Ordinal);
            int gbufIdx = src.IndexOf("\"LightMode\" = \"UniversalGBuffer\"", StringComparison.Ordinal);
            Assert.Greater(fwdIdx, 0, "UniversalForward pass must be emitted");
            Assert.Greater(gbufIdx, fwdIdx, "UniversalGBuffer pass must be emitted after UniversalForward");

            string fwdSlice = src.Substring(fwdIdx, gbufIdx - fwdIdx);
            string gbufSlice = src.Substring(gbufIdx);
            StringAssert.Contains("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION", fwdSlice,
                "UniversalForward Lit pass must declare _REFLECTION_PROBE_BOX_PROJECTION for ShaderGraph/URP variant parity.");
            StringAssert.Contains("#pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION", gbufSlice,
                "UniversalGBuffer Lit pass must declare _REFLECTION_PROBE_BOX_PROJECTION for ShaderGraph/URP variant parity.");
        }

        [Test]
        public void V8R3_TriplanarNormal_UsesUnpackNormalAndWhiteoutBlend_GpuReadback()
        {
            const string triplanarNormalJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_trip_nrm"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_nrm"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_prop"" }, { ""m_Id"": ""n_trip"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nm"" }, { ""m_Id"": ""b_sm"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nm"" }, { ""m_Id"": ""b_sm"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_prop"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_trip"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_trip"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_nm"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1, ""m_NormalDropOffSpace"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_nrm"", ""m_Name"": ""NormalTex"", ""m_DefaultReferenceName"": ""_NormalTex"", ""m_OverrideReferenceName"": ""_NormalTex"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_prop"", ""m_Property"": { ""m_Id"": ""p_nrm"" }, ""m_Slots"": [ { ""m_Id"": ""s_p0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_p0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TriplanarNode"", ""m_ObjectId"": ""n_trip"", ""m_TextureType"": 1, ""m_Slots"": [ { ""m_Id"": ""st0"" }, { ""m_Id"": ""st1"" }, { ""m_Id"": ""st2"" }, { ""m_Id"": ""st3"" }, { ""m_Id"": ""st4"" }, { ""m_Id"": ""st5"" }, { ""m_Id"": ""st6"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""st0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""st1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SamplerStateMaterialSlot"", ""m_ObjectId"": ""st2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""st3"", ""m_Id"": 3, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""st4"", ""m_Id"": 4, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st5"", ""m_Id"": 5, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st6"", ""m_Id"": 6, ""m_SlotType"": 0, ""m_Value"": 2.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.8, ""y"": 0.8, ""z"": 0.8 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nm"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalTS"", ""m_Slots"": [ { ""m_Id"": ""snm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""snm"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_sm"", ""m_SerializedDescriptor"": ""SurfaceDescription.Smoothness"", ""m_Slots"": [ { ""m_Id"": ""ssm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssm"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_Regression_TriplanarNormal", triplanarNormalJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("UnpackNormal(", src,
                "Triplanar Normal mode must unpack via UnpackNormal so compressed normal map encodings (BC5/DXT5nm) match ShaderGraph.");
            StringAssert.DoesNotContain("UnpackNormalRGBNoScale(", src,
                "Triplanar Normal mode must not bypass platform normal-map unpacking with UnpackNormalRGBNoScale.");
            StringAssert.Contains("abs(", src,
                "Triplanar Normal whiteout blend must use abs(z) projection weights.");
            StringAssert.DoesNotContain("sign(nrm)", src,
                "Triplanar Normal whiteout blend must use geometric normal components directly, not sign(nrm).");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Triplanar Normal URP shader must compile with 0 errors.");

            // Create a flat tangent-space normal texture (0.5, 0.5, 1.0) in linear color space
            var flatNrm = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, true));
            var tiltedNrm = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, true));
            var flatPix = new Color[16];
            var tiltPix = new Color[16];
            for (int i = 0; i < 16; i++)
            {
                flatPix[i] = new Color(0.5f, 0.5f, 1.0f, 1.0f);
                // Strongly tilted tangent-space normal (+X/+Y tilt -> tilts world normal away from pure +Z)
                tiltPix[i] = new Color(0.95f, 0.5f, 0.7f, 1.0f);
            }
            flatNrm.SetPixels(flatPix); flatNrm.Apply(false, false);
            tiltedNrm.SetPixels(tiltPix); tiltedNrm.Apply(false, false);

            var mat = Track(new Material(shader));
            mat.SetTexture("_NormalTex", flatNrm);

            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            // CreateQuadMesh has world normal (0, 0, +1); shine directional light from +Z
            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", Vector4.zero);
                cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color flatCol = ReadCenterPixel(rt);
            Assert.Greater(flatCol.r, 0.45f, $"Flat Triplanar Normal quad must remain strongly lit along +Z normal, got {flatCol}");

            // Control: tilted normal texture changes NdotL and produces measurably lower luminance
            mat.SetTexture("_NormalTex", tiltedNrm);
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color tiltCol = ReadCenterPixel(rt);
            Assert.Less(tiltCol.r, flatCol.r - 0.05f,
                $"Tilted Triplanar Normal must measurably reduce head-on NdotL (flat={flatCol}, tilted={tiltCol})");
        }

        [Test]
        public void LegacyPre2020_PbrMasterNode_WaterStyleGraph_ParsesGeneratesAndRendersWithoutFallbackError()
        {
            // Legacy pre-2020.2 single-JSON format (no m_Type on root):
            // m_SerializedProperties, m_SerializableNodes (with m_SerializableSlots, DynamicValueMaterialSlot e00..e33),
            // m_SerializableEdges (m_NodeGUIDSerialized), PBRMasterNode + UniversalPBRSubShader + m_ActiveOutputNodeGuidSerialized.
            const string legacyPbrJson = @"{
    ""m_SerializedProperties"": [
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"" },
            ""JSONnodeData"": ""{\n    \""m_Guid\"": { \""m_GuidSerialized\"": \""59fb7bc6-4277-47e0-9d2a-288bb1d3b2d2\"" },\n    \""m_Name\"": \""Color\"",\n    \""m_DefaultReferenceName\"": \""Color_E79D78CE\"",\n    \""m_OverrideReferenceName\"": \""\"",\n    \""m_GeneratePropertyBlock\"": true,\n    \""m_Hidden\"": false,\n    \""m_Value\"": { \""r\"": 0.15, \""g\"": 0.75, \""b\"": 0.55, \""a\"": 1.0 },\n    \""m_ColorMode\"": 0\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty"" },
            ""JSONnodeData"": ""{\n    \""m_Guid\"": { \""m_GuidSerialized\"": \""aec91131-c205-45f6-afa6-d375ee753428\"" },\n    \""m_Name\"": \""Density\"",\n    \""m_DefaultReferenceName\"": \""Vector1_8C476FBD\"",\n    \""m_OverrideReferenceName\"": \""\"",\n    \""m_GeneratePropertyBlock\"": true,\n    \""m_Hidden\"": false,\n    \""m_Value\"": 5.0,\n    \""m_FloatType\"": 0\n}""
        }
    ],
    ""m_SerializedKeywords"": [],
    ""m_SerializableNodes"": [
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.PBRMasterNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""04a28530-e783-41dc-ad55-a107caa151ef\"",\n    \""m_Name\"": \""PBR Master\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.PositionMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 9, \\\""m_DisplayName\\\"": \\\""Vertex Position\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Vertex Position\\\"", \\\""m_Space\\\"": 0}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.ColorRGBMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_DisplayName\\\"": \\\""Albedo\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Albedo\\\"", \\\""m_Value\\\"": { \\\""x\\\"": 0.5, \\\""y\\\"": 0.5, \\\""z\\\"": 0.5 }}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.NormalMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 1, \\\""m_DisplayName\\\"": \\\""Normal\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Normal\\\"", \\\""m_Space\\\"": 3}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 2, \\\""m_DisplayName\\\"": \\\""Metallic\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Metallic\\\"", \\\""m_Value\\\"": 0.0}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 5, \\\""m_DisplayName\\\"": \\\""Smoothness\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Smoothness\\\"", \\\""m_Value\\\"": 0.5}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 6, \\\""m_DisplayName\\\"": \\\""Occlusion\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Occlusion\\\"", \\\""m_Value\\\"": 1.0}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 7, \\\""m_DisplayName\\\"": \\\""Alpha\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Alpha\\\"", \\\""m_Value\\\"": 1.0}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 8, \\\""m_DisplayName\\\"": \\\""AlphaClipThreshold\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""AlphaClipThreshold\\\"", \\\""m_Value\\\"": 0.5}\"" }\n    ],\n    \""m_SerializableSubShaders\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.Rendering.Universal.UniversalPBRSubShader\"" }, \""JSONnodeData\"": \""{}\"" }\n    ],\n    \""m_Model\"": 1,\n    \""m_SurfaceType\"": 0,\n    \""m_AlphaMode\"": 0,\n    \""m_TwoSided\"": true\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.PropertyNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""6dde8375-cb5b-4d42-820a-6b21ba86518f\"",\n    \""m_Name\"": \""Property\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector4MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_DisplayName\\\"": \\\""Color\\\"", \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ],\n    \""m_PropertyGuidSerialized\"": \""59fb7bc6-4277-47e0-9d2a-288bb1d3b2d2\""\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.MultiplyNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""70cbf1d9-1b8b-44ba-8277-341e2abac8e7\"",\n    \""m_Name\"": \""Multiply\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicValueMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_DisplayName\\\"": \\\""A\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""A\\\"", \\\""m_Value\\\"": { \\\""e00\\\"": 1.0, \\\""e01\\\"": 1.0, \\\""e02\\\"": 1.0, \\\""e03\\\"": 1.0 }}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicValueMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 1, \\\""m_DisplayName\\\"": \\\""B\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""B\\\"", \\\""m_Value\\\"": { \\\""e00\\\"": 1.0, \\\""e01\\\"": 1.0, \\\""e02\\\"": 1.0, \\\""e03\\\"": 1.0 }}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicValueMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 2, \\\""m_DisplayName\\\"": \\\""Out\\\"", \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ]\n}""
        }
    ],
    ""m_SerializableEdges"": [
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" },
            ""JSONnodeData"": ""{\n    \""m_OutputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""6dde8375-cb5b-4d42-820a-6b21ba86518f\"" },\n    \""m_InputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""70cbf1d9-1b8b-44ba-8277-341e2abac8e7\"" }\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" },
            ""JSONnodeData"": ""{\n    \""m_OutputSlot\"": { \""m_SlotId\"": 2, \""m_NodeGUIDSerialized\"": \""70cbf1d9-1b8b-44ba-8277-341e2abac8e7\"" },\n    \""m_InputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""04a28530-e783-41dc-ad55-a107caa151ef\"" }\n}""
        }
    ],
    ""m_Path"": ""Shader Graphs"",
    ""m_ActiveOutputNodeGuidSerialized"": ""04a28530-e783-41dc-ad55-a107caa151ef""
}";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("LegacyWaterPbr", legacyPbrJson);
            Assert.IsNotNull(src, "Legacy pre-2020.2 PBRMasterNode .shadergraph must generate valid HLSL.");
            StringAssert.Contains("\"RenderPipeline\" = \"UniversalPipeline\"", src,
                "UniversalPBRSubShader must map to UniversalPipeline SubShader.");
            StringAssert.Contains("Cull Off", src, "m_TwoSided=true must emit Cull Off.");
            StringAssert.Contains("Color_E79D78CE", src, "Legacy blackboard property reference name must be emitted.");
            StringAssert.DoesNotContain("INVALID SHADERGRAPH", src, "Legacy graph must not emit error fallback.");

            // Control: m_TwoSided=false emits Cull Back
            string singleSidedSrc = ShaderGraphImporter.GenerateShaderSourceFromText(
                "LegacyWaterPbrSingleSided",
                legacyPbrJson.Replace("\\\"m_TwoSided\\\": true", "\\\"m_TwoSided\\\": false"));
            Assert.IsNotNull(singleSidedSrc);
            StringAssert.Contains("Cull Back", singleSidedSrc, "m_TwoSided=false must emit Cull Back.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Legacy PBRMasterNode URP shader must compile with 0 errors.");

            var mat = Track(new Material(shader));
            mat.SetColor("Color_E79D78CE", new Color(0.1f, 0.85f, 0.65f, 1.0f));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            using (var cmd = new CommandBuffer())
            {
                cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.25f, 0.25f, 0.25f, 1f));
                cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color waterCol = ReadCenterPixel(rt);
            Assert.IsFalse(waterCol.r > 0.85f && waterCol.g < 0.15f && waterCol.b > 0.85f,
                $"Legacy PBRMasterNode must not render magenta fallback, got {waterCol}");
            Assert.Greater(waterCol.g, waterCol.r + 0.2f,
                $"Legacy PBRMasterNode should render teal/green albedo from Color_E79D78CE, got {waterCol}");

            // Control: change Color_E79D78CE to red and verify rendered pixel switches to red-dominant
            mat.SetColor("Color_E79D78CE", new Color(0.9f, 0.1f, 0.1f, 1.0f));
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color redCtrl = ReadCenterPixel(rt);
            Assert.Greater(redCtrl.r, redCtrl.g + 0.2f,
                $"Legacy PBRMasterNode control should respond to Color_E79D78CE change, got {redCtrl}");
        }

        [Test]
        public void LegacyPre2020_UnlitMasterNode_GradientStyleGraph_ParsesGeneratesAndRendersWithoutFallbackError()
        {
            const string legacyUnlitJson = @"{
    ""m_SerializedProperties"": [
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"" },
            ""JSONnodeData"": ""{\n    \""m_Guid\"": { \""m_GuidSerialized\"": \""fb960c29-fa89-4599-afac-6de8169c65c5\"" },\n    \""m_Name\"": \""Color Gradient 1\"",\n    \""m_DefaultReferenceName\"": \""Color_3CBDEDB4\"",\n    \""m_OverrideReferenceName\"": \""\"",\n    \""m_GeneratePropertyBlock\"": true,\n    \""m_Value\"": { \""r\"": 0.9, \""g\"": 0.1, \""b\"": 0.1, \""a\"": 1.0 }\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"" },
            ""JSONnodeData"": ""{\n    \""m_Guid\"": { \""m_GuidSerialized\"": \""2b9bd61b-6892-4fee-b28c-11db9a2bf580\"" },\n    \""m_Name\"": \""Color Gradient 2\"",\n    \""m_DefaultReferenceName\"": \""Color_8AE97437\"",\n    \""m_OverrideReferenceName\"": \""\"",\n    \""m_GeneratePropertyBlock\"": true,\n    \""m_Value\"": { \""r\"": 0.1, \""g\"": 0.2, \""b\"": 0.95, \""a\"": 1.0 }\n}""
        }
    ],
    ""m_SerializedKeywords"": [],
    ""m_SerializableNodes"": [
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.UVNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""f28a61b5-bca5-44a0-9b3c-cc219c25950c\"",\n    \""m_Name\"": \""UV\"",\n    \""m_OutputChannel\"": 0,\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector4MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ]\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.SplitNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""4f2353d7-e73d-4a45-b54e-ab4e0ebd6458\"",\n    \""m_Name\"": \""Split\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""In\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 1, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""R\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 2, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""G\\\""}\"" }\n    ]\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.PropertyNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""7ddaab71-6dcf-49c1-839c-5a37e384174d\"",\n    \""m_PropertyGuidSerialized\"": \""fb960c29-fa89-4599-afac-6de8169c65c5\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector4MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ]\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.PropertyNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""4a6eb9ca-5463-4434-bb63-fa12af80905b\"",\n    \""m_PropertyGuidSerialized\"": \""2b9bd61b-6892-4fee-b28c-11db9a2bf580\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector4MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ]\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.LerpNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""c7b40f0a-182c-4b82-81ca-44cf2e97f67d\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""A\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 1, \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""B\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 2, \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""T\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 3, \\\""m_SlotType\\\"": 1, \\\""m_ShaderOutputName\\\"": \\\""Out\\\""}\"" }\n    ]\n}""
        },
        {
            ""typeInfo"": { ""fullName"": ""UnityEditor.ShaderGraph.UnlitMasterNode"" },
            ""JSONnodeData"": ""{\n    \""m_GuidSerialized\"": \""d4d2cc1f-68a2-4beb-ad1c-7cd0521a4a84\"",\n    \""m_SerializableSlots\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.ColorRGBMaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 0, \\\""m_DisplayName\\\"": \\\""Color\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Color\\\""}\"" },\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.ShaderGraph.Vector1MaterialSlot\"" }, \""JSONnodeData\"": \""{\\\""m_Id\\\"": 7, \\\""m_DisplayName\\\"": \\\""Alpha\\\"", \\\""m_SlotType\\\"": 0, \\\""m_ShaderOutputName\\\"": \\\""Alpha\\\"", \\\""m_Value\\\"": 1.0}\"" }\n    ],\n    \""m_SerializableSubShaders\"": [\n        { \""typeInfo\"": { \""fullName\"": \""UnityEditor.Rendering.Universal.UniversalUnlitSubShader\"" }, \""JSONnodeData\"": \""{}\"" }\n    ],\n    \""m_SurfaceType\"": 0,\n    \""m_AlphaMode\"": 0,\n    \""m_TwoSided\"": true\n}""
        }
    ],
    ""m_SerializableEdges"": [
        { ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" }, ""JSONnodeData"": ""{ \""m_OutputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""f28a61b5-bca5-44a0-9b3c-cc219c25950c\"" }, \""m_InputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""4f2353d7-e73d-4a45-b54e-ab4e0ebd6458\"" } }"" },
        { ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" }, ""JSONnodeData"": ""{ \""m_OutputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""4a6eb9ca-5463-4434-bb63-fa12af80905b\"" }, \""m_InputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""c7b40f0a-182c-4b82-81ca-44cf2e97f67d\"" } }"" },
        { ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" }, ""JSONnodeData"": ""{ \""m_OutputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""7ddaab71-6dcf-49c1-839c-5a37e384174d\"" }, \""m_InputSlot\"": { \""m_SlotId\"": 1, \""m_NodeGUIDSerialized\"": \""c7b40f0a-182c-4b82-81ca-44cf2e97f67d\"" } }"" },
        { ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" }, ""JSONnodeData"": ""{ \""m_OutputSlot\"": { \""m_SlotId\"": 2, \""m_NodeGUIDSerialized\"": \""4f2353d7-e73d-4a45-b54e-ab4e0ebd6458\"" }, \""m_InputSlot\"": { \""m_SlotId\"": 2, \""m_NodeGUIDSerialized\"": \""c7b40f0a-182c-4b82-81ca-44cf2e97f67d\"" } }"" },
        { ""typeInfo"": { ""fullName"": ""UnityEditor.Graphing.Edge"" }, ""JSONnodeData"": ""{ \""m_OutputSlot\"": { \""m_SlotId\"": 3, \""m_NodeGUIDSerialized\"": \""c7b40f0a-182c-4b82-81ca-44cf2e97f67d\"" }, \""m_InputSlot\"": { \""m_SlotId\"": 0, \""m_NodeGUIDSerialized\"": \""d4d2cc1f-68a2-4beb-ad1c-7cd0521a4a84\"" } }"" }
    ],
    ""m_Path"": ""Shader Graphs"",
    ""m_ActiveOutputNodeGuidSerialized"": ""d4d2cc1f-68a2-4beb-ad1c-7cd0521a4a84""
}";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("LegacyGradientUnlit", legacyUnlitJson);
            Assert.IsNotNull(src, "Legacy pre-2020.2 UnlitMasterNode .shadergraph must generate valid HLSL.");
            StringAssert.Contains("\"RenderPipeline\" = \"UniversalPipeline\"", src);
            StringAssert.Contains("Color_3CBDEDB4", src);
            StringAssert.Contains("Color_8AE97437", src);

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Legacy UnlitMasterNode URP shader must compile with 0 errors.");

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color bottom = ReadCenterPixel(rt, 0.5f, 0.1f);
            Color top = ReadCenterPixel(rt, 0.5f, 0.9f);
            Assert.Greater(bottom.b, bottom.r + 0.3f, $"Bottom of gradient should be blue-dominant (Color_8AE97437), got {bottom}");
            Assert.Greater(top.r, top.b + 0.3f, $"Top of gradient should be red-dominant (Color_3CBDEDB4), got {top}");
        }

        [Test]
        public void V8R5_TriplanarNormal_UnpacksNormalMapFormats_AndRespectsSpaces_GpuReadback()
        {
            const string baseJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_trip_r5"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_nrm"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_prop"" }, { ""m_Id"": ""n_trip"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nm"" }, { ""m_Id"": ""b_sm"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_nm"" }, { ""m_Id"": ""b_sm"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_prop"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_trip"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_trip"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_nm"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1, ""m_NormalDropOffSpace"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_nrm"", ""m_Name"": ""NormalTex"", ""m_DefaultReferenceName"": ""_NormalTex"", ""m_OverrideReferenceName"": ""_NormalTex"", ""m_GeneratePropertyBlock"": true }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_prop"", ""m_Property"": { ""m_Id"": ""p_nrm"" }, ""m_Slots"": [ { ""m_Id"": ""s_p0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_p0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TriplanarNode"", ""m_ObjectId"": ""n_trip"", ""m_TextureType"": 1, ""m_InputSpace"": 2, ""m_NormalOutputSpace"": 3, ""m_Slots"": [ { ""m_Id"": ""st0"" }, { ""m_Id"": ""st1"" }, { ""m_Id"": ""st2"" }, { ""m_Id"": ""st3"" }, { ""m_Id"": ""st4"" }, { ""m_Id"": ""st5"" }, { ""m_Id"": ""st6"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""st0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""st1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SamplerStateMaterialSlot"", ""m_ObjectId"": ""st2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""st3"", ""m_Id"": 3, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""st4"", ""m_Id"": 4, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st5"", ""m_Id"": 5, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""st6"", ""m_Id"": 6, ""m_SlotType"": 0, ""m_Value"": 2.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.8, ""y"": 0.8, ""z"": 0.8 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nm"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalTS"", ""m_Slots"": [ { ""m_Id"": ""snm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""snm"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_sm"", ""m_SerializedDescriptor"": ""SurfaceDescription.Smoothness"", ""m_Slots"": [ { ""m_Id"": ""ssm"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ssm"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string tangentSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_TriplanarTangent", baseJson);
            Assert.IsNotNull(tangentSrc);
            StringAssert.Contains("UnpackNormal(", tangentSrc);
            StringAssert.DoesNotContain("UnpackNormalRGBNoScale(", tangentSrc);
            StringAssert.Contains("TransformWorldToTangent(", tangentSrc,
                "Tangent output space must transform blended world normal via 2-arg TransformWorldToTangent.");
            StringAssert.Contains("sg_TangentToWorld)", tangentSrc);

            // Control: World normal output space (m_NormalOutputSpace = 2) must not convert to tangent space.
            string worldOutSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_TriplanarWorldOut",
                baseJson.Replace("\"m_NormalOutputSpace\": 3", "\"m_NormalOutputSpace\": 2"));
            Assert.IsNotNull(worldOutSrc);
            StringAssert.DoesNotContain("TransformWorldToTangent(", worldOutSrc,
                "World output space must keep Triplanar normal in world space.");

            // Control: Object input space (m_InputSpace = 0) must bind Triplanar inputs to object space and transform blended normal to world space.
            string objInSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_TriplanarObjIn",
                baseJson.Replace("\"m_InputSpace\": 2", "\"m_InputSpace\": 0"));
            Assert.IsNotNull(objInSrc);
            StringAssert.Contains("_pos = sg_PositionOS;", objInSrc,
                "Object input space must bind Triplanar position directly to sg_PositionOS.");
            StringAssert.Contains("_nrm = SafeNormalize(sg_NormalOS);", objInSrc,
                "Object input space must bind Triplanar normal directly to sg_NormalOS.");
            StringAssert.Contains("TransformObjectToWorldNormal(", objInSrc,
                "Object input space must transform blended object-space normal back to world space.");
            StringAssert.DoesNotContain("_pos = sg_PositionOS;", tangentSrc,
                "World input space control must NOT bind Triplanar position to sg_PositionOS.");

            // Control: Omitted m_InputSpace falls back to slot 3 m_Space = 0 (Object).
            string slotSpaceSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_TriplanarSlotSpace",
                baseJson.Replace("\"m_InputSpace\": 2, ", "")
                        .Replace("\"m_ObjectId\": \"st3\", \"m_Id\": 3, \"m_SlotType\": 0", "\"m_ObjectId\": \"st3\", \"m_Id\": 3, \"m_SlotType\": 0, \"m_Space\": 0"));
            Assert.IsNotNull(slotSpaceSrc);
            StringAssert.Contains("_pos = sg_PositionOS;", slotSpaceSrc,
                "Omitted m_InputSpace must fall back to PositionMaterialSlot m_Space.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(tangentSrc, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Triplanar Normal URP shader must compile with 0 errors.");

            // Compare standard flat RGBA32 normal (0.5,0.5,1,1) vs BC5-like RG normal (0.5,0.5,0,1)
            // and DXT5nm-like AG normal (1.0,0.5,0,0.5). Under UnpackNormalRGBNoScale, BC5/DXT5nm fail badly.
            Texture2D MakeLinearTex(Color c)
            {
                var t = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, true));
                var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = c;
                t.SetPixels(px); t.Apply(false, false);
                return t;
            }

            var refFlat = MakeLinearTex(new Color(0.5f, 0.5f, 1.0f, 1.0f));
            var bc5Flat = MakeLinearTex(new Color(0.5f, 0.5f, 0.0f, 1.0f));
            var dxt5Flat = MakeLinearTex(new Color(1.0f, 0.5f, 0.0f, 0.5f));
            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            Color[] RenderWithTex(Texture2D tex)
            {
                mat.SetTexture("_NormalTex", tex);
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                    cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                    cmd.SetGlobalVector("unity_AmbientSky", Vector4.zero);
                    cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadAllPixels(rt);
            }

            Color[] pxRef = RenderWithTex(refFlat);
            Color[] pxBc5 = RenderWithTex(bc5Flat);
            Color[] pxDxt5 = RenderWithTex(dxt5Flat);
            Assert.Greater(pxRef[32 * 64 + 32].r, 0.45f, "Reference flat triplanar quad must be lit.");

            ComputeRgbMaeAndMaxTile32(pxRef, pxBc5, 64, 64, out float maeBc5, out float maxTileBc5);
            Assert.Less(maeBc5, 0.02f, $"BC5 RG flat normal MAE vs RGBA32 reference must be < 0.02, got {maeBc5}");
            Assert.Less(maxTileBc5, 0.02f, $"BC5 RG flat normal max 32x32 tile diff must be < 0.02, got {maxTileBc5}");

            ComputeRgbMaeAndMaxTile32(pxRef, pxDxt5, 64, 64, out float maeDxt5, out float maxTileDxt5);
            Assert.Less(maeDxt5, 0.02f, $"DXT5nm AG flat normal MAE vs RGBA32 reference must be < 0.02, got {maeDxt5}");
            Assert.Less(maxTileDxt5, 0.02f, $"DXT5nm AG flat normal max 32x32 tile diff must be < 0.02, got {maxTileDxt5}");
        }

        [Test]
        public void V8R5_UnlitOpaque_AppliesScreenSpaceOcclusion_WhileTransparentSkips_GpuReadback()
        {
            const string unlitTemplate = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_unlit_ssao"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": __SURFACE__, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string opaqueSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_UnlitOpaqueSSAO",
                unlitTemplate.Replace("__SURFACE__", "0"));
            string transpSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_UnlitTranspSSAO",
                unlitTemplate.Replace("__SURFACE__", "1"));
            string overrideSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_UnlitOverrideSSAO",
                unlitTemplate.Replace("\"m_SurfaceType\": __SURFACE__", "\"m_SurfaceType\": 1, \"m_AllowMaterialOverride\": true"));
            Assert.IsNotNull(opaqueSrc);
            Assert.IsNotNull(transpSrc);
            Assert.IsNotNull(overrideSrc);

            StringAssert.Contains("#if defined(_SCREEN_SPACE_OCCLUSION)", opaqueSrc,
                "Opaque Unlit UniversalForwardOnly pass must apply _SCREEN_SPACE_OCCLUSION.");
            StringAssert.Contains("directAmbientOcclusion", opaqueSrc,
                "Opaque Unlit pass must attenuate color by directAmbientOcclusion.");
            StringAssert.DoesNotContain("directAmbientOcclusion", transpSrc,
                "Transparent Unlit pass without AllowMaterialOverride must NOT apply opaque _SCREEN_SPACE_OCCLUSION.");
            StringAssert.Contains("#pragma shader_feature_local_fragment _ _SURFACE_TYPE_TRANSPARENT", overrideSrc,
                "AllowMaterialOverride=true Unlit pass must emit _SURFACE_TYPE_TRANSPARENT shader_feature_local_fragment.");
            StringAssert.Contains("directAmbientOcclusion", overrideSrc,
                "AllowMaterialOverride=true Transparent Unlit pass must emit SSAO gated by !defined(_SURFACE_TYPE_TRANSPARENT).");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var opaqueShader = Track(ShaderUtil.CreateShaderAsset(opaqueSrc, false));
            var transpShader = Track(ShaderUtil.CreateShaderAsset(transpSrc, false));
            var overrideShader = Track(ShaderUtil.CreateShaderAsset(overrideSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(opaqueShader), "Opaque Unlit SSAO shader must compile cleanly.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(transpShader), "Transparent Unlit shader must compile cleanly.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(overrideShader), "AllowMaterialOverride Unlit SSAO shader must compile cleanly.");

            var opaqueMat = Track(new Material(opaqueShader));
            var transpMat = Track(new Material(transpShader));
            var overrideMat = Track(new Material(overrideShader));
            var ssaoTex = CreateSolidTexture(new Color(0.5f, 0.5f, 0.5f, 1.0f));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            Color[] RenderUnlit(Material m, bool enableSsao)
            {
                if (enableSsao) m.EnableKeyword("_SCREEN_SPACE_OCCLUSION");
                else m.DisableKeyword("_SCREEN_SPACE_OCCLUSION");
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalTexture("_ScreenSpaceOcclusionTexture", ssaoTex);
                    cmd.SetGlobalVector("_AmbientOcclusionParam", new Vector4(1f, 0f, 0f, 1f));
                    cmd.SetGlobalVector("_ScaledScreenParams", new Vector4(64f, 64f, 1f + 1f / 64f, 1f + 1f / 64f));
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, m, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadAllPixels(rt);
            }

            Color[] pxNoSsao = RenderUnlit(opaqueMat, false);
            Color[] pxWithSsao = RenderUnlit(opaqueMat, true);
            Color[] pxTranspSsao = RenderUnlit(transpMat, true);

            Assert.Greater(pxNoSsao[32 * 64 + 32].r, 0.95f, "Opaque Unlit without SSAO must render full white.");
            Assert.Less(pxWithSsao[32 * 64 + 32].r, 0.78f,
                $"Opaque Unlit with _SCREEN_SPACE_OCCLUSION (0.5 AO) must visibly darken, got {pxWithSsao[32 * 64 + 32]}");
            ComputeRgbMaeAndMaxTile32(pxNoSsao, pxWithSsao, 64, 64, out float maeDelta, out float maxTileDelta);
            Assert.Greater(maeDelta, 0.20f, $"SSAO must produce >0.20 global MAE delta vs unoccluded, got {maeDelta}");
            Assert.Greater(maxTileDelta, 0.20f, $"SSAO must produce >0.20 32x32 tile delta vs unoccluded, got {maxTileDelta}");

            ComputeRgbMaeAndMaxTile32(pxNoSsao, pxTranspSsao, 64, 64, out float maeTransp, out float maxTileTransp);
            Assert.Less(maeTransp, 0.02f, $"Transparent Unlit control must ignore SSAO (MAE={maeTransp})");
            Assert.Less(maxTileTransp, 0.02f, $"Transparent Unlit control max 32x32 tile diff must be < 0.02, got {maxTileTransp}");

            // AllowMaterialOverride control: toggling _SURFACE_TYPE_TRANSPARENT ON skips SSAO, OFF applies SSAO
            overrideMat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Color[] pxOvrOpaque = RenderUnlit(overrideMat, true);
            overrideMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Color[] pxOvrTransp = RenderUnlit(overrideMat, true);
            Assert.Less(pxOvrOpaque[32 * 64 + 32].r, 0.78f,
                $"AllowMaterialOverride Unlit with _SURFACE_TYPE_TRANSPARENT off must apply SSAO, got {pxOvrOpaque[32 * 64 + 32]}");
            ComputeRgbMaeAndMaxTile32(pxNoSsao, pxOvrTransp, 64, 64, out float maeOvrTransp, out float maxTileOvrTransp);
            Assert.Less(maeOvrTransp, 0.02f, $"AllowMaterialOverride Unlit with _SURFACE_TYPE_TRANSPARENT on must skip SSAO (MAE={maeOvrTransp})");
            Assert.Less(maxTileOvrTransp, 0.02f, $"AllowMaterialOverride transparent max 32x32 tile diff must be < 0.02, got {maxTileOvrTransp}");
        }

        [Test]
        public void V8R5_SubGraphAndUnconnectedSlot_InlineTextureGuid_PreservedInCodegen_GpuReadback()
        {
            // Both a direct unconnected SampleTexture2D slot AND a SubGraphNode (SpeedTree8ColorAlpha)
            // unconnected Texture2DInputMaterialSlot carrying inline texture GUIDs must generate
            // _SGInlineTex_<prefix> properties and sample them instead of collapsing to float4(1,1,1,1).
            const string directInlineGuid = "ff223344556677889900aabbccddeeff";
            const string subGraphInlineGuid = "aabbccddeeff00112233445566778899";

            const string directInlineJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_inline_direct"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_samp"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_samp"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_TextureType"": 0, ""m_Slots"": [ { ""m_Id"": ""ss0"" }, { ""m_Id"": ""ss1"" }, { ""m_Id"": ""ss2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ss0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""ss1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Texture"": { ""m_SerializedTexture"": ""{\""texture\"":{\""guid\"":\""ff223344556677889900aabbccddeeff\""}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""ss2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Channel"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            const string subGraphInlineJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_inline_sub"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_sg"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_sg"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_sg"", ""m_Name"": ""SpeedTree8ColorAlpha"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""f254e29314775a8118cdb8b68389ddc9\""}}"", ""m_PropertyGuids"": [ ""5d293e0c-62d1-4a7b-9d1a-04a9f0c2e001"" ], ""m_Slots"": [ { ""m_Id"": ""sg_in0"" }, { ""m_Id"": ""sg_o1"" }, { ""m_Id"": ""sg_o2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""sg_in0"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_DisplayName"": ""Base Map"", ""m_ShaderOutputName"": ""_MainTex"", ""m_Texture"": { ""m_SerializedTexture"": ""{\""texture\"":{\""guid\"":\""aabbccddeeff00112233445566778899\""}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sg_o1"", ""m_Id"": 1, ""m_SlotType"": 1, ""m_DisplayName"": ""Color"", ""m_ShaderOutputName"": ""Color"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sg_o2"", ""m_Id"": 2, ""m_SlotType"": 1, ""m_DisplayName"": ""Alpha"", ""m_ShaderOutputName"": ""Alpha"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";

            string directProp = "_SGInlineTex_" + directInlineGuid.Substring(0, 12);
            string subProp = "_SGInlineTex_" + subGraphInlineGuid.Substring(0, 12);

            string directSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_DirectInlineTex", directInlineJson);
            Assert.IsNotNull(directSrc);
            StringAssert.Contains(directProp, directSrc, "Direct unconnected slot inline texture GUID must emit _SGInlineTex property.");
            StringAssert.Contains($"SAMPLE_TEXTURE2D({directProp},", directSrc, "Direct unconnected slot inline texture must be sampled.");

            string subSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_SubGraphInlineTex", subGraphInlineJson);
            Assert.IsNotNull(subSrc);
            StringAssert.Contains(subProp, subSrc, "SubGraph unconnected slot inline texture GUID must propagate into _SGInlineTex property.");
            StringAssert.Contains($"SAMPLE_TEXTURE2D({subProp},", subSrc, "SubGraph inline texture must be sampled inside the inlined SubGraph.");

            // Non-Texture2D inline slot coverage (Cubemap, Texture3D, Texture2DArray)
            const string non2dInlineJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_inline_non2d"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_cube"" }, { ""m_Id"": ""n_t3d"" }, { ""m_Id"": ""n_arr"" }, { ""m_Id"": ""n_add1"" }, { ""m_Id"": ""n_add2"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_cube"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add1"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_t3d"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add1"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add1"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add2"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_arr"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add2"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add2"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_bc"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleCubemapNode"", ""m_ObjectId"": ""n_cube"", ""m_Slots"": [ { ""m_Id"": ""sc0"" }, { ""m_Id"": ""sc1"" }, { ""m_Id"": ""sc2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sc0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CubemapInputMaterialSlot"", ""m_ObjectId"": ""sc1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Cubemap"": { ""m_SerializedCubemap"": ""{\""cubemap\"":{\""guid\"":\""cc11223344556677889900aabbccdd01\""}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sc2"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture3DNode"", ""m_ObjectId"": ""n_t3d"", ""m_Slots"": [ { ""m_Id"": ""s30"" }, { ""m_Id"": ""s31"" }, { ""m_Id"": ""s32"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s30"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture3DInputMaterialSlot"", ""m_ObjectId"": ""s31"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Texture"": { ""m_SerializedTexture"": ""{\""texture3D\"":{\""guid\"":\""dd11223344556677889900aabbccdd02\""}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s32"", ""m_Id"": 2, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DArrayNode"", ""m_ObjectId"": ""n_arr"", ""m_Slots"": [ { ""m_Id"": ""sa0"" }, { ""m_Id"": ""sa1"" }, { ""m_Id"": ""sa2"" }, { ""m_Id"": ""sa3"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""sa0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DArrayInputMaterialSlot"", ""m_ObjectId"": ""sa1"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_TextureArray"": { ""m_SerializedTextureArray"": ""{\""textureArray\"":{\""guid\"":\""ee11223344556677889900aabbccdd03\""}}"" } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.UVMaterialSlot"", ""m_ObjectId"": ""sa2"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Channel"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sa3"", ""m_Id"": 3, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add1"", ""m_Slots"": [ { ""m_Id"": ""a10"" }, { ""m_Id"": ""a11"" }, { ""m_Id"": ""a12"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a10"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a11"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a12"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add2"", ""m_Slots"": [ { ""m_Id"": ""a20"" }, { ""m_Id"": ""a21"" }, { ""m_Id"": ""a22"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a20"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a21"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""a22"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string non2dSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_Non2DInlineTex", non2dInlineJson);
            Assert.IsNotNull(non2dSrc);
            StringAssert.Contains("_SGInlineTex_cc1122334455", non2dSrc, "CubemapInputMaterialSlot inline GUID must emit _SGInlineTex property.");
            StringAssert.Contains("_SGInlineTex_dd1122334455", non2dSrc, "Texture3DInputMaterialSlot inline GUID must emit _SGInlineTex property.");
            StringAssert.Contains("_SGInlineTex_ee1122334455", non2dSrc, "Texture2DArrayInputMaterialSlot inline GUID must emit _SGInlineTex property.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var subShader = Track(ShaderUtil.CreateShaderAsset(subSrc, false));
            Assert.IsNotNull(subShader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(subShader), "SubGraph inline texture shader must compile with 0 errors.");

            var mat = Track(new Material(subShader));
            var greenTex = CreateSolidTexture(new Color(0.15f, 0.80f, 0.25f, 1.0f));
            mat.SetTexture(subProp, greenTex);

            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color[] rendered = ReadAllPixels(rt);
            Color[] expected = new Color[64 * 64];
            for (int i = 0; i < expected.Length; i++) expected[i] = new Color(0.15f, 0.80f, 0.25f, 1.0f);

            ComputeRgbMaeAndMaxTile32(rendered, expected, 64, 64, out float mae, out float maxTile32);
            Assert.Less(mae, 0.05f, $"SubGraph inline texture render MAE vs bound green texture must be < 0.05, got {mae} (center={rendered[32 * 64 + 32]})");
            Assert.Less(maxTile32, 0.05f, $"SubGraph inline texture max 32x32 tile diff must be < 0.05, got {maxTile32}");
        }

        [Test]
        public void V8R5_Universal3DPasses_DotsInstancingAndDepthNormalsOctEncoding_GpuReadback()
        {
            const string litJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_dots_dn"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1, ""m_NormalDropOffSpace"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 0.5, ""y"": 0.5, ""z"": 0.5 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_DotsAndDepthNormals", litJson);
            Assert.IsNotNull(src);

            int scIdx = src.IndexOf("\"LightMode\" = \"ShadowCaster\"", StringComparison.Ordinal);
            int doIdx = src.IndexOf("\"LightMode\" = \"DepthOnly\"", StringComparison.Ordinal);
            int dnIdx = src.IndexOf("\"LightMode\" = \"DepthNormals\"", StringComparison.Ordinal);
            Assert.Greater(scIdx, 0, "ShadowCaster pass must be emitted.");
            Assert.Greater(doIdx, scIdx, "DepthOnly pass must be emitted after ShadowCaster.");
            Assert.Greater(dnIdx, doIdx, "DepthNormals pass must be emitted after DepthOnly.");

            string scSlice = src.Substring(scIdx, doIdx - scIdx);
            string doSlice = src.Substring(doIdx, dnIdx - doIdx);
            string dnSlice = src.Substring(dnIdx);

            foreach (var pair in new[] { ("ShadowCaster", scSlice), ("DepthOnly", doSlice), ("DepthNormals", dnSlice) })
            {
                StringAssert.Contains("#pragma target 4.5", pair.Item2, $"{pair.Item1} must target 4.5 for DOTS instancing.");
                StringAssert.Contains("#pragma multi_compile _ DOTS_INSTANCING_ON", pair.Item2,
                    $"{pair.Item1} must declare DOTS_INSTANCING_ON for BatchRendererGroup/Hybrid compatibility.");
            }

            StringAssert.Contains("#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT", dnSlice,
                "DepthNormals pass must declare _GBUFFER_NORMALS_OCT multi_compile_fragment.");
            StringAssert.Contains("dot(dn, dn) > 1e-12", dnSlice,
                "DepthNormals pass must guard degenerate zero normals before encoding.");
            StringAssert.Contains("PackNormalOctQuadEncode(", dnSlice,
                "DepthNormals must support Unity URP octahedral packing under _GBUFFER_NORMALS_OCT.");
            StringAssert.Contains("NormalizeNormalPerPixel(", dnSlice,
                "DepthNormals must support Unity URP signed normal output when _GBUFFER_NORMALS_OCT is off.");

            // Unlit 3D must ALSO declare #pragma target 4.5 + DOTS_INSTANCING_ON across UniversalForwardOnly,
            // ShadowCaster, DepthOnly, and DepthNormals so BatchRendererGroup never drops Pass 1.
            string unlit3dSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_UnlitDots",
                litJson.Replace("UniversalLitSubTarget", "UniversalUnlitSubTarget")
                       .Replace(", \"m_WorkflowMode\": 1, \"m_NormalDropOffSpace\": 0", ""));
            Assert.IsNotNull(unlit3dSrc);
            int uFwdIdx = unlit3dSrc.IndexOf("\"LightMode\" = \"UniversalForwardOnly\"", StringComparison.Ordinal);
            int uScIdx = unlit3dSrc.IndexOf("\"LightMode\" = \"ShadowCaster\"", StringComparison.Ordinal);
            int uDoIdx = unlit3dSrc.IndexOf("\"LightMode\" = \"DepthOnly\"", StringComparison.Ordinal);
            int uDnIdx = unlit3dSrc.IndexOf("\"LightMode\" = \"DepthNormals\"", StringComparison.Ordinal);
            Assert.Greater(uFwdIdx, 0, "Unlit 3D UniversalForwardOnly pass must be emitted.");
            Assert.Greater(uScIdx, uFwdIdx, "Unlit 3D ShadowCaster pass must follow UniversalForwardOnly.");
            Assert.Greater(uDoIdx, uScIdx, "Unlit 3D DepthOnly pass must follow ShadowCaster.");
            Assert.Greater(uDnIdx, uDoIdx, "Unlit 3D DepthNormals pass must follow DepthOnly.");
            foreach (var pair in new[]
            {
                ("Unlit UniversalForwardOnly", unlit3dSrc.Substring(uFwdIdx, uScIdx - uFwdIdx)),
                ("Unlit ShadowCaster", unlit3dSrc.Substring(uScIdx, uDoIdx - uScIdx)),
                ("Unlit DepthOnly", unlit3dSrc.Substring(uDoIdx, uDnIdx - uDoIdx)),
                ("Unlit DepthNormals", unlit3dSrc.Substring(uDnIdx)),
            })
            {
                StringAssert.Contains("#pragma target 4.5", pair.Item2, $"{pair.Item1} must target 4.5 for DOTS instancing.");
                StringAssert.Contains("#pragma multi_compile _ DOTS_INSTANCING_ON", pair.Item2,
                    $"{pair.Item1} must declare DOTS_INSTANCING_ON so BatchRendererGroup never drops the pass.");
            }

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "DOTS + DepthNormals shader must compile cleanly.");

            int dnPass = shader.FindPassTagValue(0, new ShaderTagId("LightMode")).name == "DepthNormals" ? 0 : -1;
            for (int p = 0; p < 8 && dnPass < 0; p++)
            {
                if (shader.FindPassTagValue(p, new ShaderTagId("LightMode")).name == "DepthNormals")
                    dnPass = p;
            }
            Assert.GreaterOrEqual(dnPass, 0, "DepthNormals pass index must be discoverable on compiled shader.");

            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            Color[] DrawDn(bool oct)
            {
                if (oct) mat.EnableKeyword("_GBUFFER_NORMALS_OCT");
                else mat.DisableKeyword("_GBUFFER_NORMALS_OCT");
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, dnPass);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadAllPixels(rt);
            }

            Color[] dnRaw = DrawDn(false);
            Color[] dnOct = DrawDn(true);
            Color rawC = dnRaw[32 * 64 + 32];
            Color octC = dnOct[32 * 64 + 32];
            Assert.Greater(rawC.b, 0.85f, $"Flat +Z DepthNormals raw output must have strong B channel (~1.0), got {rawC}");
            Assert.Greater(Mathf.Abs(octC.r - 0.5f) + Mathf.Abs(octC.g - 0.5f) < 0.05f ? 1f : 0f, 0.5f,
                $"Flat +Z DepthNormals OCT output must center RG around (0.5, 0.5), got {octC}");
            ComputeRgbMaeAndMaxTile32(dnRaw, dnOct, 64, 64, out float maeModeDiff, out float maxTileModeDiff);
            Assert.Greater(maeModeDiff, 0.15f, $"_GBUFFER_NORMALS_OCT must visibly switch DepthNormals encoding (MAE={maeModeDiff})");
            Assert.Greater(maxTileModeDiff, 0.15f, $"_GBUFFER_NORMALS_OCT 32x32 tile diff must be > 0.15, got {maxTileModeDiff}");
        }

        [Test]
        public void V8R5_SpeedTree9Wind_GamesCbufferAndToggleableDisplacement_GpuReadback()
        {
            // Verify SpeedTree9Wind.hlsl defines SpeedTreeWind / SpeedTreeWindHistory cbuffers cleanly,
            // coexists with SpeedTree8Wind.hlsl, and displaces upper canopy vertices under _WIND_SHARED
            // while keeping calm/zero-wind control stationary and ShadowCaster vertex path in sync.
            string st9DiskPath = System.IO.Path.GetFullPath(
                UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                    "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9Wind.hlsl").resolvedPath
                + "/ShaderGraphLibrary/Nature/SpeedTree9Wind.hlsl");
            string st9Hlsl = System.IO.File.ReadAllText(st9DiskPath);
            string st8DiskPath = System.IO.Path.GetFullPath(
                UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
                    "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8Wind.hlsl").resolvedPath
                + "/ShaderGraphLibrary/Nature/SpeedTree8Wind.hlsl");
            string st8Hlsl = System.IO.File.ReadAllText(st8DiskPath);
            StringAssert.Contains("UNBOUND_ST_WIND_VECTOR_DEFINED", st8Hlsl,
                "SpeedTree8Wind.hlsl must guard _ST_WindVector with UNBOUND_ST_WIND_VECTOR_DEFINED for ST8+ST9 coexistence.");
            StringAssert.Contains("UNBOUND_ST_WIND_VECTOR_DEFINED", st9Hlsl,
                "SpeedTree9Wind.hlsl must guard _ST_WindVector with UNBOUND_ST_WIND_VECTOR_DEFINED for ST8+ST9 coexistence.");
            StringAssert.Contains("CBUFFER_START(SpeedTreeWind)", st9Hlsl);
            StringAssert.Contains("CBUFFER_START(SpeedTreeWindHistory)", st9Hlsl);
            StringAssert.Contains("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", st9Hlsl);
            StringAssert.Contains("_ST_TreeExtents_SharedHeightStart", st9Hlsl);
            StringAssert.DoesNotContain("#pragma shader_feature_local _WIND_NONE", st9Hlsl,
                "SpeedTree9Wind.hlsl must not declare conflicting SpeedTree 8 _WIND_NONE shader_feature pragmas.");

            const string st9GraphJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_st9_r5"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Keywords"": [ { ""m_Id"": ""kw_shared"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_pos"" }, { ""m_Id"": ""n_wind"" }, { ""m_Id"": ""b_vp"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vp"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_wind"" }, ""m_SlotId"": -848216056 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_wind"" }, ""m_SlotId"": 1 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vp"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_unlit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_shared"", ""m_Name"": ""WindShared"", ""m_DefaultReferenceName"": ""_WIND_SHARED"", ""m_KeywordType"": 0, ""m_KeywordDefinition"": 0, ""m_KeywordScope"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ { ""m_Id"": ""sp0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sp0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_wind"", ""m_Name"": ""SpeedTree9Wind"", ""m_SerializedSubGraph"": ""{\""subGraph\"":{\""guid\"":\""e8af7a3452f45f542a042fef4a52065a\""}}"", ""m_PropertyIds"": [ -848216056 ], ""m_PropertyGuids"": [ ""e817b56d-47f3-4894-b70a-ce5d21b83c30"" ], ""m_Slots"": [ { ""m_Id"": ""sw0"" }, { ""m_Id"": ""sw1"" }, { ""m_Id"": ""sw2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": -848216056, ""m_DisplayName"": ""ObjectSpaceVertexPosition"", ""m_ShaderOutputName"": ""_ObjectSpaceVertexPosition"", ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw1"", ""m_Id"": 1, ""m_DisplayName"": ""AnimatedVertexObjectSpacePosition"", ""m_ShaderOutputName"": ""AnimatedVertexObjectSpacePosition"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw2"", ""m_Id"": 2, ""m_DisplayName"": ""ObjectSpaceMotionVector"", ""m_ShaderOutputName"": ""ObjectSpaceMotionVector"", ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vp"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""svp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""svp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""sbc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""sbc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""sal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_R5_SpeedTree9Wind", st9GraphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("SpeedTree9ComputeWind_float", src);
            int scIdx = src.IndexOf("\"LightMode\" = \"ShadowCaster\"", StringComparison.Ordinal);
            Assert.Greater(scIdx, 0);
            StringAssert.Contains("SpeedTree9ComputeWind_float", src.Substring(scIdx),
                "ShadowCaster pass must run SpeedTree9ComputeWind_float so shadows move with displaced foliage.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "SpeedTree9Wind shader must compile with 0 errors.");

            // Vertical tree-like quad spanning x in [-1.5, +1.5], y in [0, 10]
            var mesh = Track(new Mesh());
            mesh.vertices = new[]
            {
                new Vector3(-1.5f, 0f, 0f),
                new Vector3( 1.5f, 0f, 0f),
                new Vector3( 1.5f, 10f, 0f),
                new Vector3(-1.5f, 10f, 0f),
            };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            var uvs = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.uv = uvs;
            mesh.uv2 = uvs;
            mesh.uv3 = uvs;
            mesh.uv4 = uvs;
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();

            var mat = Track(new Material(shader));
            var view = Matrix4x4.Translate(new Vector3(0f, -5f, -5f));
            var proj = Matrix4x4.Ortho(-6f, 6f, -5.5f, 5.5f, 0.1f, 20f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            Color[] RenderWind(bool sharedEnabled, Vector4 windVec, Vector4 bendParams)
            {
                if (sharedEnabled) mat.EnableKeyword("_WIND_SHARED");
                else mat.DisableKeyword("_WIND_SHARED");
                var mpb = new MaterialPropertyBlock();
                mpb.SetVector("_ST_WindVector", windVec);
                mpb.SetVector("_ST_TreeExtents_SharedHeightStart", new Vector4(5f, 10f, 5f, 0.05f));
                mpb.SetVector("_ST_BranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                mpb.SetVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.1f, 0f, 0.1f, 1f));
                mpb.SetVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", bendParams);
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_ST_WindVector", windVec);
                    cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(5f, 10f, 5f, 0.05f));
                    cmd.SetGlobalVector("_ST_BranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.1f, 0f, 0.1f, 1f));
                    cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", bendParams);
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0, mpb);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadAllPixels(rt);
            }

            Color[] pxCalm = RenderWind(false, new Vector4(1f, 0f, 0f, 0f), new Vector4(4.0f, 0.2f, 0.5f, 0.0f));
            Color[] pxZeroVec = RenderWind(true, Vector4.zero, new Vector4(4.0f, 0.2f, 0.5f, 0.0f));
            Color[] pxWindy = RenderWind(true, new Vector4(1f, 0f, 0f, 0f), new Vector4(4.0f, 0.2f, 0.5f, 0.0f));

            Assert.Greater(pxCalm[32 * 64 + 32].r, 0.9f, $"Calm vertical canopy quad must render visible white at center, got {pxCalm[32 * 64 + 32]}");

            // Control: zero wind vector produces identical output to disabled _WIND_SHARED
            ComputeRgbMaeAndMaxTile32(pxCalm, pxZeroVec, 64, 64, out float maeZero, out float maxTileZero);
            Assert.Less(maeZero, 0.01f, $"Zero wind vector must leave foliage stationary (MAE={maeZero})");
            Assert.Less(maxTileZero, 0.01f, $"Zero wind vector max 32x32 tile diff must be < 0.01 (got {maxTileZero})");

            // Active wind visibly displaces upper canopy tiles
            ComputeRgbMaeAndMaxTile32(pxCalm, pxWindy, 64, 64, out float maeWind, out float maxTileWind);
            Assert.Greater(maxTileWind, 0.05f,
                $"Active _WIND_SHARED must measurably displace upper canopy vertices in 32x32 tiles (maxTile32={maxTileWind}, mae={maeWind})");

            // Degenerate wind/extent inputs (treeHeight=0, startH=1.0, exact pivot-cancelling disp) must never produce NaN/black collapse
            Color[] pxDegen = RenderWind(true, new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 0f, 0f, 0f));
            Assert.Greater(pxDegen[32 * 64 + 32].r, 0.9f,
                $"Degenerate zero-bend _WIND_SHARED must remain finite and visible, got {pxDegen[32 * 64 + 32]}");

            // Verify ST8 + ST9 HLSL coexistence AND history outMotionVector compile & evaluate cleanly on GPU
            const string combinedSt8St9Shader = @"Shader ""Hidden/SG_R5_ST8_ST9_Coexist_And_MotionVec""
{
    Properties {}
    SubShader
    {
        Tags { ""RenderPipeline"" = ""UniversalPipeline"" ""RenderType"" = ""Opaque"" }
        Pass
        {
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _WIND_SHARED
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            #include ""Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8Wind.hlsl""
            #include ""Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9Wind.hlsl""
            struct Attributes { float4 positionOS : POSITION; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; float4 uv3 : TEXCOORD3; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 mv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 outPos, outMv;
                SpeedTree9ComputeWind_float(i.positionOS.xyz, i.uv0, i.uv1, i.uv2, i.uv3, outPos, outMv);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.mv = outMv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(saturate(abs(i.mv)), 1.0h);
            }
            ENDHLSL
        }
    }
}";
            var coexShader = Track(ShaderUtil.CreateShaderAsset(combinedSt8St9Shader, false));
            Assert.IsNotNull(coexShader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(coexShader),
                "Combined SpeedTree8Wind.hlsl + SpeedTree9Wind.hlsl shader must compile with 0 errors.");
            var coexMat = Track(new Material(coexShader));
            coexMat.EnableKeyword("_WIND_SHARED");
            var mvMpb = new MaterialPropertyBlock();
            mvMpb.SetVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0f));
            mvMpb.SetVector("_ST_TreeExtents_SharedHeightStart", new Vector4(5f, 10f, 5f, 0.05f));
            mvMpb.SetVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.1f, 0f, 0.1f, 1f));
            mvMpb.SetVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(3.0f, 0f, 0f, 0f));
            mvMpb.SetVector("_ST_HistoryWindVector", Vector4.zero);
            mvMpb.SetVector("_ST_HistoryTreeExtents_SharedHeightStart", new Vector4(5f, 10f, 5f, 0.05f));
            mvMpb.SetVector("_ST_HistoryShared_NoisePosTurbulence_Independence", Vector4.zero);
            mvMpb.SetVector("_ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.black);
                cmd.SetViewProjectionMatrices(view, proj);
                cmd.DrawMesh(mesh, Matrix4x4.identity, coexMat, 0, 0, mvMpb);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            Color mvTop = ReadCenterPixel(rt, 0.5f, 0.85f);
            Assert.Greater(mvTop.r, 0.1f,
                $"SpeedTree9ComputeWind_float must output non-zero history outMotionVector when current vs history wind differs, got {mvTop}");
        }

        private static float CpuSt9Hash21(float px, float py)
        {
            float v = 1e4f * MathF.Sin(17.0f * px + py * 0.1f) * (0.1f + MathF.Abs(MathF.Sin(py * 13.0f + px)));
            return v - MathF.Floor(v);
        }

        private static float CpuSt9ValueNoise2D(float px, float py)
        {
            float ix = Mathf.Floor(px);
            float iy = Mathf.Floor(py);
            float fx = px - ix;
            float fy = py - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            float a = CpuSt9Hash21(ix, iy);
            float b = CpuSt9Hash21(ix + 1f, iy);
            float c = CpuSt9Hash21(ix, iy + 1f);
            float d = CpuSt9Hash21(ix + 1f, iy + 1f);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy) - 0.5f;
        }

        private static Vector3 CpuSt9EvalSharedWind(
            Vector3 posOS,
            Vector3 windDir,
            float treeHeight,
            float startH,
            float noiseX,
            float noiseZ,
            float bend,
            float osc,
            float turb)
        {
            if (windDir.magnitude < 1e-5f || treeHeight <= 1e-4f)
                return posOS;
            Vector3 localWind = windDir.normalized;
            Vector3 perp = Vector3.Cross(localWind, Vector3.up);
            perp = perp.magnitude > 1e-5f ? perp.normalized : Vector3.forward;
            float h = Mathf.Max(0f, posOS.y / treeHeight - startH);
            float hWeight = h * h;
            float nAlong = CpuSt9ValueNoise2D(noiseX * 20f, noiseZ * 20f);
            float nPerp = CpuSt9ValueNoise2D(noiseZ * 10f, noiseX * 10f);
            float along = bend * (0.5f - nAlong - nPerp) + osc * nAlong;
            float across = osc * turb * nPerp;
            Vector3 disp = (localWind * along + perp * across) * hWeight;
            Vector3 moved = posOS + disp;
            float origLen = posOS.magnitude;
            float newLen = moved.magnitude;
            return (origLen > 1e-4f && newLen > 1e-5f) ? moved * (origLen / newLen) : moved;
        }

        private Color ReadFloatCenterPixel(RenderTexture rt, float u = 0.5f, float v = 0.5f)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
            readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readTex.Apply(false, false);
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (rt.width - 1)), 0, rt.width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(v * (rt.height - 1)), 0, rt.height - 1);
            Color c = readTex.GetPixel(x, y);
            UnityEngine.Object.DestroyImmediate(readTex);
            RenderTexture.active = prev;
            return c;
        }

        private Color[] ReadFloatAllPixels(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
            readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readTex.Apply(false, false);
            Color[] px = readTex.GetPixels();
            UnityEngine.Object.DestroyImmediate(readTex);
            RenderTexture.active = prev;
            return px;
        }

        [Test]
        public void ZeroGap_SpeedTree9Wind_SharedExactFormulaHashAndVariants_GpuReadback()
        {
            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            const string probeShaderSrc = @"Shader ""Hidden/SG_ZeroGap_ST9WindProbe""
{
    Properties
    {
        _ProbePosOS (""ProbePosOS"", Vector) = (0, 5, 0, 0)
        _OutputMode (""OutputMode"", Float) = 0
    }
    SubShader
    {
        Tags { ""RenderType"" = ""Opaque"" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _WIND_SHARED
            #pragma multi_compile_local _ _WIND_BRANCH1
            #pragma multi_compile_local _ _WIND_BRANCH2
            #pragma multi_compile_local _ _WIND_RIPPLE
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            #include ""Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9Wind.hlsl""
            float4 _ProbePosOS;
            float _OutputMode;
            struct Attributes { float4 positionOS : POSITION; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; float4 uv3 : TEXCOORD3; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 val : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 outPos, outMv;
                SpeedTree9ComputeWind_float(_ProbePosOS.xyz, i.uv0, i.uv1, i.uv2, i.uv3, outPos, outMv);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.val = (_OutputMode > 0.5) ? outMv : outPos;
                return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                return float4(i.val, 1.0);
            }
            ENDHLSL
        }
    }
}";
            var shader = Track(ShaderUtil.CreateShaderAsset(probeShaderSrc, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "SpeedTree9Wind probe shader must compile cleanly.");
            var mat = Track(new Material(shader));
            var rt = Track(new RenderTexture(32, 32, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();

            Mesh MakeWeightedQuad(Vector4 uv0, Vector4 uv1, Vector4 uv2, Vector4 uv3)
            {
                var m = Track(new Mesh());
                m.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
                m.SetUVs(0, new List<Vector4> { uv0, uv0, uv0, uv0 });
                m.SetUVs(1, new List<Vector4> { uv1, uv1, uv1, uv1 });
                m.SetUVs(2, new List<Vector4> { uv2, uv2, uv2, uv2 });
                m.SetUVs(3, new List<Vector4> { uv3, uv3, uv3, uv3 });
                m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.RecalculateBounds();
                return m;
            }

            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            Color RunProbe(Mesh m, Vector3 posOS, float outMode, string[] kws, Action<CommandBuffer> setup)
            {
                mat.DisableKeyword("_WIND_SHARED");
                mat.DisableKeyword("_WIND_BRANCH1");
                mat.DisableKeyword("_WIND_BRANCH2");
                mat.DisableKeyword("_WIND_RIPPLE");
                for (int i = 0; i < kws.Length; i++) mat.EnableKeyword(kws[i]);
                mat.SetVector("_ProbePosOS", new Vector4(posOS.x, posOS.y, posOS.z, 0f));
                mat.SetFloat("_OutputMode", outMode);
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_ST_WindVector", Vector4.zero);
                    cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0f));
                    cmd.SetGlobalVector("_ST_BranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Branch1_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Branch1_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Branch2_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Branch2_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Ripple_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_Ripple_Planar_Directional_Flexibility_Shimmer", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryWindVector", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryTreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0f));
                    cmd.SetGlobalVector("_ST_HistoryBranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_HistoryShared_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryBranch1_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryBranch1_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryBranch2_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryBranch2_Bend_Oscillation_Turbulence_Flexibility", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryRipple_NoisePosTurbulence_Independence", Vector4.zero);
                    cmd.SetGlobalVector("_ST_HistoryRipple_Planar_Directional_Flexibility_Shimmer", Vector4.zero);
                    setup(cmd);
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(false, true, new Color(-999f, -999f, -999f, 1f));
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(m, Matrix4x4.identity, mat, 0, 0);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadFloatCenterPixel(rt);
            }

            var quadZeroWeight = MakeWeightedQuad(Vector4.zero, Vector4.zero, Vector4.zero, Vector4.zero);
            var quadFullWeight = MakeWeightedQuad(new Vector4(0, 0, 1, 0.25f), new Vector4(0, 0, 0.25f, 1f), new Vector4(1, 0.25f, 0.25f, 0), Vector4.zero);

            // 1. Exact analytical verification of _WIND_SHARED at (0,0) where ST9_Hash21(0,0)=0 is exact across all GPUs (zero SFU sin-wrap sensitivity),
            // plus h^2 height-scaling ratio, origin-anchored length preservation, and GPU outMotionVector == posNow - posPrev across varied noise coordinates.
            var exactCases = new (Vector3 pos, float bend, float osc, float turb)[]
            {
                (new Vector3(0f, 5f, 0f), 2.0f, 0.4f, 0.6f),
                (new Vector3(0f, 10f, 0f), 1.5f, 0.8f, 0.5f),
                (new Vector3(0f, 2.5f, 0f), 3.0f, 0.2f, 0.8f),
            };
            for (int t = 0; t < exactCases.Length; t++)
            {
                var tc = exactCases[t];
                Vector3 expNow = CpuSt9EvalSharedWind(tc.pos, Vector3.right, 10f, 0.05f, 0f, 0f, tc.bend, tc.osc, tc.turb);
                Vector3 expPrev = CpuSt9EvalSharedWind(tc.pos, Vector3.right, 10f, 0.05f, 0f, 0f, tc.bend * 0.5f, tc.osc * 0.5f, tc.turb);
                Vector3 expMv = expNow - expPrev;

                Action<CommandBuffer> setupShared = cmd =>
                {
                    cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0.5f));
                    cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                    cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0f, 0f, 0f, 1f));
                    cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(tc.bend, tc.osc, tc.turb, 0f));
                    cmd.SetGlobalVector("_ST_HistoryWindVector", new Vector4(1f, 0f, 0f, 0.5f));
                    cmd.SetGlobalVector("_ST_HistoryTreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                    cmd.SetGlobalVector("_ST_HistoryShared_NoisePosTurbulence_Independence", new Vector4(0f, 0f, 0f, 1f));
                    cmd.SetGlobalVector("_ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(tc.bend * 0.5f, tc.osc * 0.5f, tc.turb, 0f));
                };

                Color gotPos = RunProbe(quadZeroWeight, tc.pos, 0f, new[] { "_WIND_SHARED" }, setupShared);
                Color gotMv = RunProbe(quadZeroWeight, tc.pos, 1f, new[] { "_WIND_SHARED" }, setupShared);

                Assert.AreEqual(expNow.x, gotPos.r, 0.01f, $"Case {t} Shared wind X must match exact analytical formula (exp={expNow}, got={gotPos})");
                Assert.AreEqual(expNow.y, gotPos.g, 0.01f, $"Case {t} Shared wind Y must match spherical length preservation (exp={expNow}, got={gotPos})");
                Assert.AreEqual(expNow.z, gotPos.b, 0.01f, $"Case {t} Shared wind Z must match exact analytical formula (exp={expNow}, got={gotPos})");
                Assert.AreEqual(tc.pos.magnitude, new Vector3(gotPos.r, gotPos.g, gotPos.b).magnitude, 0.01f,
                    $"Case {t} Shared wind must preserve origin-anchored vertex distance.");
                Assert.AreEqual(expMv.x, gotMv.r, 0.01f, $"Case {t} Shared MV X must equal posNow - posPrev (exp={expMv}, got={gotMv})");
                Assert.AreEqual(expMv.y, gotMv.g, 0.01f, $"Case {t} Shared MV Y must equal posNow - posPrev (exp={expMv}, got={gotMv})");
                Assert.AreEqual(expMv.z, gotMv.b, 0.01f, $"Case {t} Shared MV Z must equal posNow - posPrev (exp={expMv}, got={gotMv})");
            }

            // Verify non-zero spatial hash noise varies across noisePos and GPU outMotionVector == posNow - posPrev exactly
            Color pNowA = RunProbe(quadZeroWeight, new Vector3(0f, 5f, 0f), 0f, new[] { "_WIND_SHARED" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0.5f));
                cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.17f, 0f, 0.31f, 1f));
                cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(2.0f, 0.6f, 0.6f, 0f));
            });
            Color pPrevA = RunProbe(quadZeroWeight, new Vector3(0f, 5f, 0f), 0f, new[] { "_WIND_SHARED" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0.5f));
                cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.29f, 0f, 0.43f, 1f));
                cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.6f, 0.5f, 0.6f, 0f));
            });
            Color mvA = RunProbe(quadZeroWeight, new Vector3(0f, 5f, 0f), 1f, new[] { "_WIND_SHARED" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0.5f));
                cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.17f, 0f, 0.31f, 1f));
                cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(2.0f, 0.6f, 0.6f, 0f));
                cmd.SetGlobalVector("_ST_HistoryWindVector", new Vector4(1f, 0f, 0f, 0.5f));
                cmd.SetGlobalVector("_ST_HistoryTreeExtents_SharedHeightStart", new Vector4(10f, 10f, 10f, 0.05f));
                cmd.SetGlobalVector("_ST_HistoryShared_NoisePosTurbulence_Independence", new Vector4(0.29f, 0f, 0.43f, 1f));
                cmd.SetGlobalVector("_ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.6f, 0.5f, 0.6f, 0f));
            });
            Vector3 gpuDiffA = new Vector3(pNowA.r - pPrevA.r, pNowA.g - pPrevA.g, pNowA.b - pPrevA.b);
            Assert.Greater(gpuDiffA.magnitude, 0.01f, "Different noisePos/bend must produce distinct wind positions.");
            Assert.AreEqual(gpuDiffA.x, mvA.r, 0.002f, $"GPU outMotionVector.x must equal posNow - posPrev (exp={gpuDiffA}, got={mvA})");
            Assert.AreEqual(gpuDiffA.y, mvA.g, 0.002f, $"GPU outMotionVector.y must equal posNow - posPrev (exp={gpuDiffA}, got={mvA})");
            Assert.AreEqual(gpuDiffA.z, mvA.b, 0.002f, $"GPU outMotionVector.z must equal posNow - posPrev (exp={gpuDiffA}, got={mvA})");

            // 2. Branch1, Branch2, Ripple independently: non-zero weight displaces, zero weight stays exact stationary
            Vector3 basePos = new Vector3(0f, 4f, 0f);
            Color b1Zero = RunProbe(quadZeroWeight, basePos, 0f, new[] { "_WIND_BRANCH1" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Branch1_NoisePosTurbulence_Independence", new Vector4(0.2f, 0f, 0.3f, 1f));
                cmd.SetGlobalVector("_ST_Branch1_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.2f, 0.5f, 0.5f, 0f));
            });
            Color b1Active = RunProbe(quadFullWeight, basePos, 0f, new[] { "_WIND_BRANCH1" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Branch1_NoisePosTurbulence_Independence", new Vector4(0.2f, 0f, 0.3f, 1f));
                cmd.SetGlobalVector("_ST_Branch1_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.2f, 0.5f, 0.5f, 0f));
            });
            Assert.Less(Vector3.Distance(new Vector3(b1Zero.r, b1Zero.g, b1Zero.b), basePos), 1e-4f, "Branch1 zero weight must be stationary.");
            Assert.Greater(Vector3.Distance(new Vector3(b1Active.r, b1Active.g, b1Active.b), basePos), 0.1f, "Branch1 active weight must displace vertex.");

            Color b2Zero = RunProbe(quadZeroWeight, basePos, 0f, new[] { "_WIND_BRANCH2" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Branch2_NoisePosTurbulence_Independence", new Vector4(0.2f, 0f, 0.3f, 1f));
                cmd.SetGlobalVector("_ST_Branch2_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.2f, 0.5f, 0.5f, 0f));
            });
            Color b2Active = RunProbe(quadFullWeight, basePos, 0f, new[] { "_WIND_BRANCH2" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Branch2_NoisePosTurbulence_Independence", new Vector4(0.2f, 0f, 0.3f, 1f));
                cmd.SetGlobalVector("_ST_Branch2_Bend_Oscillation_Turbulence_Flexibility", new Vector4(1.2f, 0.5f, 0.5f, 0f));
            });
            Assert.Less(Vector3.Distance(new Vector3(b2Zero.r, b2Zero.g, b2Zero.b), basePos), 1e-4f, "Branch2 zero weight must be stationary.");
            Assert.Greater(Vector3.Distance(new Vector3(b2Active.r, b2Active.g, b2Active.b), basePos), 0.1f, "Branch2 active weight must displace vertex.");

            Color ripZero = RunProbe(quadZeroWeight, basePos, 0f, new[] { "_WIND_RIPPLE" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Ripple_NoisePosTurbulence_Independence", new Vector4(0.15f, 0f, 0.25f, 1f));
                cmd.SetGlobalVector("_ST_Ripple_Planar_Directional_Flexibility_Shimmer", new Vector4(1.5f, 1.5f, 0f, 0f));
            });
            Color ripActive = RunProbe(quadFullWeight, basePos, 0f, new[] { "_WIND_RIPPLE" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 1f));
                cmd.SetGlobalVector("_ST_Ripple_NoisePosTurbulence_Independence", new Vector4(0.15f, 0f, 0.25f, 1f));
                cmd.SetGlobalVector("_ST_Ripple_Planar_Directional_Flexibility_Shimmer", new Vector4(1.5f, 1.5f, 0f, 0f));
            });
            Assert.Less(Vector3.Distance(new Vector3(ripZero.r, ripZero.g, ripZero.b), basePos), 1e-4f, "Ripple zero weight must be stationary.");
            Assert.Greater(Vector3.Distance(new Vector3(ripActive.r, ripActive.g, ripActive.b), basePos), 0.01f, "Ripple active weight must displace vertex.");

            // 3. Degenerate guards (zero height, vertical wind, zero origin) never produce NaN/Inf
            Color degenH = RunProbe(quadFullWeight, basePos, 0f, new[] { "_WIND_SHARED" }, cmd =>
            {
                cmd.SetGlobalVector("_ST_WindVector", new Vector4(0f, 1f, 0f, 1f));
                cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", Vector4.zero);
                cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(2f, 1f, 1f, 0f));
            });
            Assert.IsFalse(float.IsNaN(degenH.r) || float.IsNaN(degenH.g) || float.IsNaN(degenH.b), $"Degenerate extents/vertical wind must stay finite, got {degenH}");
            Assert.Less(Vector3.Distance(new Vector3(degenH.r, degenH.g, degenH.b), basePos), 1e-4f);
        }

        [Test]
        public void ZeroGap_SpeedTree8InterpolatedNormals_NonOrthogonalInverseBackfaceAndBillboard_GpuReadback()
        {
            string inormGuid = AssetDatabase.AssetPathToGUID("Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8InterpolatedNormals.shadersubgraph");
            if (string.IsNullOrEmpty(inormGuid))
                inormGuid = "76ea7aec12ca79ec1c2fcffaab4ed75f";
            string bbGuid = AssetDatabase.AssetPathToGUID("Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8Billboard.shadersubgraph");
            if (string.IsNullOrEmpty(bbGuid))
                bbGuid = "a461d9cd3afe8ffd80367e580f5045bc";

            // Non-orthogonal spherical-normal two-sided leaf card using SpeedTree8InterpolatedNormals -> NormalTS
            string graphJson = $@"
{{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_st8_inorm_zg"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [
        {{ ""m_Id"": ""p_en"" }},
        {{ ""m_Id"": ""p_map"" }},
        {{ ""m_Id"": ""p_bfx"" }},
        {{ ""m_Id"": ""p_bft"" }}
    ],
    ""m_Nodes"": [
        {{ ""m_Id"": ""n_en"" }}, {{ ""m_Id"": ""n_map"" }}, {{ ""m_Id"": ""n_bfx"" }}, {{ ""m_Id"": ""n_bft"" }},
        {{ ""m_Id"": ""n_tan"" }}, {{ ""m_Id"": ""n_bitan"" }}, {{ ""m_Id"": ""n_nrm"" }},
        {{ ""m_Id"": ""n_inorm"" }},
        {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_nts"" }}
    ],
    ""m_VertexContext"": {{ ""m_Blocks"": [] }},
    ""m_FragmentContext"": {{ ""m_Blocks"": [ {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_nts"" }} ] }},
    ""m_Edges"": [
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_en"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 10 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_map"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 11 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_tan"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 12 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bitan"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 13 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_nrm"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 14 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bfx"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 15 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bft"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 16 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 2 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_nts"" }}, ""m_SlotId"": 0 }} }}
    ],
    ""m_ActiveTargets"": [ {{ ""m_Id"": ""t_urp"" }} ]
}}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": {{ ""m_Id"": ""st_lit"" }}, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.BooleanShaderProperty"", ""m_ObjectId"": ""p_en"", ""m_Name"": ""EnableNormal"", ""m_DefaultReferenceName"": ""_EnableNormal"", ""m_Value"": false }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_map"", ""m_Name"": ""BumpMap"", ""m_DefaultReferenceName"": ""_BumpMap"", ""m_DefaultType"": 3 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector4ShaderProperty"", ""m_ObjectId"": ""p_bfx"", ""m_Name"": ""BacksideXform"", ""m_DefaultReferenceName"": ""_BacksideXform"", ""m_Value"": {{ ""x"": 1.0, ""y"": 1.0, ""z"": -1.0, ""w"": 1.0 }} }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.BooleanShaderProperty"", ""m_ObjectId"": ""p_bft"", ""m_Name"": ""TransformBack"", ""m_DefaultReferenceName"": ""_TransformBack"", ""m_Value"": true }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_en"", ""m_Property"": {{ ""m_Id"": ""p_en"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_en"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""s_en"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_map"", ""m_Property"": {{ ""m_Id"": ""p_map"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_map"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_map"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_bfx"", ""m_Property"": {{ ""m_Id"": ""p_bfx"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_bfx"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_bfx"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_bft"", ""m_Property"": {{ ""m_Id"": ""p_bft"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_bft"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""s_bft"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.TangentVectorNode"", ""m_ObjectId"": ""n_tan"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_tan"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_tan"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BitangentVectorNode"", ""m_ObjectId"": ""n_bitan"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_bitan"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_bitan"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalVectorNode"", ""m_ObjectId"": ""n_nrm"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_nrm"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_nrm"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{
    ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"",
    ""m_ObjectId"": ""n_inorm"",
    ""m_Name"": ""SpeedTree8InterpolatedNormals"",
    ""m_SerializedSubGraph"": ""{{\""subGraph\"":{{\""guid\"":\""{inormGuid}\""}}}}"",
    ""m_Slots"": [
        {{ ""m_Id"": ""si0"" }}, {{ ""m_Id"": ""si1"" }}, {{ ""m_Id"": ""si2"" }}, {{ ""m_Id"": ""si3"" }},
        {{ ""m_Id"": ""si4"" }}, {{ ""m_Id"": ""si5"" }}, {{ ""m_Id"": ""si6"" }}, {{ ""m_Id"": ""so1"" }}, {{ ""m_Id"": ""so2"" }}
    ]
}}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""si0"", ""m_Id"": 10, ""m_DisplayName"": ""Enable Normal Map"", ""m_ShaderOutputName"": ""Enable_Normal_Map"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""si1"", ""m_Id"": 11, ""m_DisplayName"": ""Normal Map"", ""m_ShaderOutputName"": ""Normal_Map"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si2"", ""m_Id"": 12, ""m_DisplayName"": ""Interpolated Tangent (WS)"", ""m_ShaderOutputName"": ""Interpolated_Tangent_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si3"", ""m_Id"": 13, ""m_DisplayName"": ""Interpolated Bitangent (WS)"", ""m_ShaderOutputName"": ""Interpolated_Bitangent_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si4"", ""m_Id"": 14, ""m_DisplayName"": ""Interpolated Normal (WS)"", ""m_ShaderOutputName"": ""Interpolated_Normal_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""si5"", ""m_Id"": 15, ""m_DisplayName"": ""Backside Normal Transform (TS)"", ""m_ShaderOutputName"": ""Backside_Normal_Transform_TS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""si6"", ""m_Id"": 16, ""m_DisplayName"": ""Transform Backside Normals"", ""m_ShaderOutputName"": ""Transform_Backside_Normals"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""so1"", ""m_Id"": 1, ""m_DisplayName"": ""NormalWS"", ""m_ShaderOutputName"": ""NormalWS"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""so2"", ""m_Id"": 2, ""m_DisplayName"": ""NormalTS"", ""m_ShaderOutputName"": ""NormalTS"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ {{ ""m_Id"": ""s_bc"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": {{ ""x"": 0.8, ""y"": 0.8, ""z"": 0.8 }} }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nts"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalTS"", ""m_Slots"": [ {{ ""m_Id"": ""s_nts"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""s_nts"", ""m_Id"": 0, ""m_SlotType"": 0 }}
";
            string src = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_ST8InterpNormals", graphJson);
            Assert.IsNotNull(src);
            StringAssert.Contains("float det = dot(tWS, c0)", src,
                "SpeedTree8InterpolatedNormals must use exact 3x3 adjugate/Cramer inverse for non-orthogonal SpeedTree TBN.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(src, false));
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "SpeedTree8InterpolatedNormals shader must compile cleanly.");
            var mat = Track(new Material(shader));
            int dnPass = mat.FindPass("DepthNormals");
            Assert.GreaterOrEqual(dnPass, 0, "Shader must have DepthNormals pass.");

            // Non-orthogonal spherical foliage normal: N tilted 45 deg toward +X/+Y while T=(1,0,0), B=(0,1,0)
            Vector3 sphericalN = new Vector3(0.5f, 0.5f, 0.70710678f).normalized;
            var mesh = Track(new Mesh());
            mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            mesh.normals = new[] { sphericalN, sphericalN, sphericalN, sphericalN };
            mesh.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            // Clockwise front-face winding in Unity left-handed clip space (front-facing on both Vulkan and OpenGL Core)
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();

            var tiltedBump = CreateSolidTexture(new Color(0.85f, 0.5f, 0.75f, 0.85f));
            mat.SetTexture("_BumpMap", tiltedBump);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            Color[] RenderDepthNormal(Matrix4x4 model, bool enableNormalMap, Vector4 backsideXform, bool transformBack)
            {
                mat.SetFloat("_EnableNormal", enableNormalMap ? 1f : 0f);
                mat.SetVector("_BacksideXform", backsideXform);
                mat.SetFloat("_TransformBack", transformBack ? 1f : 0f);
                using (var cmd = new CommandBuffer())
                {
                    cmd.DisableShaderKeyword("_GBUFFER_NORMALS_OCT");
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, model, mat, 0, dnPass);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadFloatAllPixels(rt);
            }

            Color[] pxFrontFlat = RenderDepthNormal(Matrix4x4.identity, false, new Vector4(1, 1, -1, 1), true);
            Color[] pxFrontMapped = RenderDepthNormal(Matrix4x4.identity, true, new Vector4(1, 1, -1, 1), true);
            Matrix4x4 backModel = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
            Color[] pxBackMirror = RenderDepthNormal(backModel, false, new Vector4(1, 1, -1, 1), true);
            Color[] pxBackNone = RenderDepthNormal(backModel, false, new Vector4(1, 1, -1, 1), false);

            // Decode world normal (Unbound URP DepthNormals encodes dn*0.5+0.5; Unity URP writes raw dn)
            Vector3 DecodeN(Color c)
            {
                Vector3 raw = new Vector3(c.r, c.g, c.b);
                if (raw.x >= 0f && raw.y >= 0f && raw.z >= 0f && Mathf.Abs(raw.magnitude - 1f) > 0.15f)
                    return (raw * 2f - Vector3.one).normalized;
                return raw.normalized;
            }

            Vector3 gotFrontN = DecodeN(pxFrontFlat[32 * 64 + 32]);
            Assert.Greater(Vector3.Dot(gotFrontN, sphericalN), 0.995f,
                $"Non-orthogonal spherical normal must round-trip accurately via exact 3x3 TBN inverse (expected={sphericalN}, got={gotFrontN}, dot={Vector3.Dot(gotFrontN, sphericalN)})");

            ComputeRgbMaeAndMaxTile32(pxFrontFlat, pxFrontMapped, 64, 64, out float maeMap, out float maxTileMap);
            Assert.Greater(maxTileMap, 0.05f, $"Enabling tilted normal map must visibly perturb world normal (mae={maeMap}, maxTile32={maxTileMap})");

            ComputeRgbMaeAndMaxTile32(pxBackMirror, pxBackNone, 64, 64, out float maeBack, out float maxTileBack);
            Assert.Greater(maxTileBack, 0.25f, $"Mirrored backface normal transform must differ strongly from untransformed backface (mae={maeBack}, maxTile32={maxTileBack})");

            // Also verify SpeedTree8Billboard IsBillboard branch compiles and distinguishes billboard vs non-billboard
            string bbGraphJson = $@"
{{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_st8_bb_zg"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ {{ ""m_Id"": ""p_isb"" }} ],
    ""m_Nodes"": [ {{ ""m_Id"": ""n_isb"" }}, {{ ""m_Id"": ""n_bb"" }}, {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_al"" }} ],
    ""m_VertexContext"": {{ ""m_Blocks"": [] }},
    ""m_FragmentContext"": {{ ""m_Blocks"": [ {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_al"" }} ] }},
    ""m_Edges"": [
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_isb"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bb"" }}, ""m_SlotId"": 13 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bb"" }}, ""m_SlotId"": 3 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_bc"" }}, ""m_SlotId"": 0 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bb"" }}, ""m_SlotId"": 1 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_al"" }}, ""m_SlotId"": 0 }} }}
    ],
    ""m_ActiveTargets"": [ {{ ""m_Id"": ""t_urp"" }} ]
}}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": {{ ""m_Id"": ""st_unlit"" }}, ""m_SurfaceType"": 0, ""m_RenderFace"": 0 }}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalUnlitSubTarget"", ""m_ObjectId"": ""st_unlit"" }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.BooleanShaderProperty"", ""m_ObjectId"": ""p_isb"", ""m_Name"": ""IsBillboard"", ""m_DefaultReferenceName"": ""_IsBillboard"", ""m_Value"": false }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_isb"", ""m_Property"": {{ ""m_Id"": ""p_isb"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_isb"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""s_isb"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{
    ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"",
    ""m_ObjectId"": ""n_bb"",
    ""m_Name"": ""SpeedTree8Billboard"",
    ""m_SerializedSubGraph"": ""{{\""subGraph\"":{{\""guid\"":\""{bbGuid}\""}}}}"",
    ""m_Slots"": [ {{ ""m_Id"": ""sbb0"" }}, {{ ""m_Id"": ""sbb1"" }}, {{ ""m_Id"": ""sbb2"" }}, {{ ""m_Id"": ""sbb3"" }}, {{ ""m_Id"": ""sbbo1"" }}, {{ ""m_Id"": ""sbbo2"" }}, {{ ""m_Id"": ""sbbo3"" }} ]
}}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbb0"", ""m_Id"": 10, ""m_DisplayName"": ""BillboardCount"", ""m_SlotType"": 0, ""m_Value"": 8.0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbb1"", ""m_Id"": 11, ""m_DisplayName"": ""NormalTangentSpace"", ""m_SlotType"": 0, ""m_Value"": {{ ""x"": 0.0, ""y"": 0.0, ""z"": 1.0 }} }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbb2"", ""m_Id"": 12, ""m_DisplayName"": ""Alpha"", ""m_SlotType"": 0, ""m_Value"": 1.0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BooleanMaterialSlot"", ""m_ObjectId"": ""sbb3"", ""m_Id"": 13, ""m_DisplayName"": ""IsBillboard"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sbbo1"", ""m_Id"": 1, ""m_DisplayName"": ""Opacity"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbbo2"", ""m_Id"": 2, ""m_DisplayName"": ""NormalTangentSpace"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sbbo3"", ""m_Id"": 3, ""m_DisplayName"": ""NormalWorldSpace"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ {{ ""m_Id"": ""s_bc"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bc"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ {{ ""m_Id"": ""s_al"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_al"", ""m_Id"": 0, ""m_SlotType"": 0 }}
";
            string bbSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_ST8Billboard", bbGraphJson);
            Assert.IsNotNull(bbSrc);
            StringAssert.Contains("if (!IsBillboard)", bbSrc, "SpeedTree8Billboard must preserve IsBillboard conditional branch.");
            var bbShader = Track(ShaderUtil.CreateShaderAsset(bbSrc, false));
            Assert.IsNotNull(bbShader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(bbShader), "SpeedTree8Billboard shader must compile cleanly.");
        }

        [Test]
        public void ZeroGap_MotionVectorsPass_CustomTimeBasedAndNone_TwoHistoryFrames_GpuReadback()
        {
            // 1. Custom motion vector mode (m_AdditionalMotionVectorMode = 2) with AlphaClip
            const string customMvJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_mv_custom"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ { ""m_Id"": ""p_mv"" }, { ""m_Id"": ""p_al"" } ],
    ""m_Nodes"": [ { ""m_Id"": ""n_mv"" }, { ""m_Id"": ""n_al"" }, { ""m_Id"": ""b_vmv"" }, { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" }, { ""m_Id"": ""b_clip"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vmv"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" }, { ""m_Id"": ""b_al"" }, { ""m_Id"": ""b_clip"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_mv"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vmv"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_al"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_al"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_AlphaClip"": true, ""m_AdditionalMotionVectorMode"": 2 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector3ShaderProperty"", ""m_ObjectId"": ""p_mv"", ""m_Name"": ""CustomMV"", ""m_DefaultReferenceName"": ""_CustomMV"", ""m_Value"": { ""x"": 0.0, ""y"": 0.0, ""z"": 0.0, ""w"": 0.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty"", ""m_ObjectId"": ""p_al"", ""m_Name"": ""AlphaVal"", ""m_DefaultReferenceName"": ""_AlphaVal"", ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_mv"", ""m_Property"": { ""m_Id"": ""p_mv"" }, ""m_Slots"": [ { ""m_Id"": ""s_mv"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_mv"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_al"", ""m_Property"": { ""m_Id"": ""p_al"" }, ""m_Slots"": [ { ""m_Id"": ""s_al"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_al"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vmv"", ""m_SerializedDescriptor"": ""VertexDescription.MotionVector"", ""m_Slots"": [ { ""m_Id"": ""s_vmv"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_vmv"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""s_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ { ""m_Id"": ""s_bal"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_bal"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 1.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_clip"", ""m_SerializedDescriptor"": ""SurfaceDescription.AlphaClipThreshold"", ""m_Slots"": [ { ""m_Id"": ""s_bclip"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_bclip"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.5 }
";
            // 2. TimeBased motion vector mode (m_AdditionalMotionVectorMode = 1)
            const string timeMvJson = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_mv_time"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""n_pos"" }, { ""m_Id"": ""n_time"" }, { ""m_Id"": ""n_vec"" }, { ""m_Id"": ""n_add"" }, { ""m_Id"": ""b_vp"" }, { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_vp"" } ] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_time"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_vec"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_pos"" }, ""m_SlotId"": 0 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 0 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_vec"" }, ""m_SlotId"": 5 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 1 } },
        { ""m_OutputSlot"": { ""m_Node"": { ""m_Id"": ""n_add"" }, ""m_SlotId"": 2 }, ""m_InputSlot"": { ""m_Node"": { ""m_Id"": ""b_vp"" }, ""m_SlotId"": 0 } }
    ],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_AdditionalMotionVectorMode"": 1 }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ { ""m_Id"": ""s_pos"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_pos"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.TimeNode"", ""m_ObjectId"": ""n_time"", ""m_Slots"": [ { ""m_Id"": ""s_t0"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_t0"", ""m_Id"": 0, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.CombineNode"", ""m_ObjectId"": ""n_vec"", ""m_Slots"": [ { ""m_Id"": ""sc_out"" }, { ""m_Id"": ""sc_r"" }, { ""m_Id"": ""sc_g"" }, { ""m_Id"": ""sc_b"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sc_out"", ""m_Id"": 5, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc_r"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc_g"", ""m_Id"": 1, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""sc_b"", ""m_Id"": 2, ""m_SlotType"": 0, ""m_Value"": 0.0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.AddNode"", ""m_ObjectId"": ""n_add"", ""m_Slots"": [ { ""m_Id"": ""sa_0"" }, { ""m_Id"": ""sa_1"" }, { ""m_Id"": ""sa_2"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_0"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_1"", ""m_Id"": 1, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.DynamicVectorMaterialSlot"", ""m_ObjectId"": ""sa_2"", ""m_Id"": 2, ""m_SlotType"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vp"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ { ""m_Id"": ""s_vp"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""s_vp"", ""m_Id"": 0, ""m_SlotType"": 0 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""s_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
";
            // 3. None motion vector mode (m_AdditionalMotionVectorMode = 0)
            string noneMvJson = customMvJson.Replace("\"m_AdditionalMotionVectorMode\": 2", "\"m_AdditionalMotionVectorMode\": 0");

            string customSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_MV_Custom", customMvJson);
            string timeSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_MV_Time", timeMvJson);
            string noneSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_MV_None", noneMvJson);

            StringAssert.Contains("\"LightMode\" = \"MotionVectors\"", customSrc, "Custom MV shader must emit MotionVectors pass.");
            StringAssert.Contains("\"AlwaysRenderMotionVectors\" = \"true\"", customSrc, "Custom MV shader must set AlwaysRenderMotionVectors tag.");
            StringAssert.DoesNotContain("ApplyMotionVectorZBias(", customSrc, "MotionVectors pass must remain compatible with Unity URP void ApplyMotionVectorZBias.");
            StringAssert.Contains("sg_PrevPosOS = sg_BasePrevPosOS - sg_MotionVector", customSrc, "Custom MV pass must subtract object-space MotionVector to obtain previous position.");
            StringAssert.Contains("\"LightMode\" = \"MotionVectors\"", timeSrc, "TimeBased MV shader must emit MotionVectors pass.");
            StringAssert.Contains("\"AlwaysRenderMotionVectors\" = \"true\"", timeSrc, "TimeBased MV shader must set AlwaysRenderMotionVectors tag.");
            StringAssert.Contains("_LastTimeParameters", timeSrc, "TimeBased MV pass must evaluate previous vertex position with _LastTimeParameters.");
            StringAssert.Contains("\"LightMode\" = \"MotionVectors\"", noneSrc, "None MV shader must emit MotionVectors pass for rigid/skinned motion.");
            StringAssert.DoesNotContain("\"AlwaysRenderMotionVectors\" = \"true\"", noneSrc, "None MV shader must not force AlwaysRenderMotionVectors.");

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var customShader = Track(ShaderUtil.CreateShaderAsset(customSrc, false));
            var timeShader = Track(ShaderUtil.CreateShaderAsset(timeSrc, false));
            var noneShader = Track(ShaderUtil.CreateShaderAsset(noneSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(customShader), "Custom MV shader must compile cleanly.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(timeShader), "TimeBased MV shader must compile cleanly.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(noneShader), "None MV shader must compile cleanly.");

            var customMat = Track(new Material(customShader));
            var timeMat = Track(new Material(timeShader));
            var noneMat = Track(new Material(noneShader));
            int customPass = customMat.FindPass("MotionVectors");
            int timePass = timeMat.FindPass("MotionVectors");
            int nonePass = noneMat.FindPass("MotionVectors");
            Assert.GreaterOrEqual(customPass, 0);
            Assert.GreaterOrEqual(timePass, 0);
            Assert.GreaterOrEqual(nonePass, 0);

            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-2f, 2f, -2f, 2f, 0.1f, 10f);
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(proj, true) * view;

            Color RenderMv(Material m, int passIdx, Matrix4x4 curM, Matrix4x4 prevM, Vector4 mvParams, Vector4 curTime, Vector4 prevTime)
            {
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalMatrix("_NonJitteredViewProjMatrix", vp);
                    cmd.SetGlobalMatrix("_PrevViewProjMatrix", vp);
                    cmd.SetGlobalMatrix("unity_MatrixPreviousM", prevM);
                    cmd.SetGlobalVector("unity_MotionVectorsParams", mvParams);
                    cmd.SetGlobalVector("_TimeParameters", curTime);
                    cmd.SetGlobalVector("_LastTimeParameters", prevTime);
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, new Color(-9f, -9f, 0f, 1f));
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, curM, m, 0, passIdx);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                return ReadFloatCenterPixel(rt);
            }

            // Ortho [-2, 2] spans width 4 -> OS delta +0.4 produces NDC delta +0.2 -> UV velocity +0.1
            customMat.SetFloat("_AlphaVal", 1.0f);
            customMat.SetVector("_CustomMV", new Vector4(0.4f, 0f, 0f, 0f));
            Color cActive = RenderMv(customMat, customPass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), Vector4.zero, Vector4.zero);
            Assert.AreEqual(0.1f, cActive.r, 0.015f, $"Custom MV +0.4 in ortho width 4 must produce velocity.x=+0.1, got {cActive}");
            Assert.AreEqual(0.0f, cActive.g, 0.015f, $"Custom MV velocity.y must be 0, got {cActive}");

            // Force-no-motion (unity_MotionVectorsParams.y == 0) must output exact zero
            Color cNoMotion = RenderMv(customMat, customPass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 0f, 0f, 0f), Vector4.zero, Vector4.zero);
            Assert.AreEqual(0.0f, cNoMotion.r, 1e-4f, $"unity_MotionVectorsParams.y==0 must zero velocity, got {cNoMotion}");

            // AlphaClip discards clipped pixels (leaves clear sentinel -9)
            customMat.SetFloat("_AlphaVal", 0.1f);
            Color cClipped = RenderMv(customMat, customPass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), Vector4.zero, Vector4.zero);
            Assert.Less(cClipped.r, -5f, $"Alpha-clipped pixel in MotionVectors pass must be discarded, got {cClipped}");

            // TimeBased mode: advancing _TimeParameters.x from 0.0 to 0.4 produces velocity.x = +0.1; equal times produce 0.0
            Color tAdv = RenderMv(timeMat, timePass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), new Vector4(0.4f, 0f, 0f, 0f), new Vector4(0.0f, 0f, 0f, 0f));
            Color tSame = RenderMv(timeMat, timePass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), new Vector4(0.4f, 0f, 0f, 0f), new Vector4(0.4f, 0f, 0f, 0f));
            Assert.AreEqual(0.1f, tAdv.r, 0.015f, $"TimeBased MV advancing time by +0.4 must produce velocity.x=+0.1, got {tAdv}");
            Assert.AreEqual(0.0f, tSame.r, 0.005f, $"TimeBased MV with equal history time must produce velocity.x=0, got {tSame}");

            // None mode: rigid transform move +0.4 produces velocity.x = +0.1; stationary produces 0.0
            noneMat.SetFloat("_AlphaVal", 1.0f);
            Color nMove = RenderMv(noneMat, nonePass, Matrix4x4.Translate(new Vector3(0.4f, 0f, 0f)), Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), Vector4.zero, Vector4.zero);
            Color nStill = RenderMv(noneMat, nonePass, Matrix4x4.identity, Matrix4x4.identity, new Vector4(0f, 1f, 0f, 0f), Vector4.zero, Vector4.zero);
            Assert.AreEqual(0.1f, nMove.r, 0.015f, $"Rigid MotionVectors pass moving +0.4 must produce velocity.x=+0.1, got {nMove}");
            Assert.AreEqual(0.0f, nStill.r, 0.005f, $"Stationary rigid MotionVectors pass must produce velocity.x=0, got {nStill}");
        }

        [Test]
        public void ZeroGap_LodCrossFadeAndZeroInitializedSurfaceInput_CodegenAndGpuReadback()
        {
            const string lodGraphTemplate = @"
{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_lod_zg"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [],
    ""m_Nodes"": [ { ""m_Id"": ""b_bc"" } ],
    ""m_VertexContext"": { ""m_Blocks"": [] },
    ""m_FragmentContext"": { ""m_Blocks"": [ { ""m_Id"": ""b_bc"" } ] },
    ""m_Edges"": [],
    ""m_ActiveTargets"": [ { ""m_Id"": ""t_urp"" } ]
}
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": { ""m_Id"": ""st_lit"" }, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_SupportsLODCrossFade"": __LOD__ }
{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }
{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ { ""m_Id"": ""s_bc"" } ] }
{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bc"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": { ""x"": 1.0, ""y"": 1.0, ""z"": 1.0 } }
";
            string srcOn = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_LodOn", lodGraphTemplate.Replace("__LOD__", "true"));
            string srcOff = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_LodOff", lodGraphTemplate.Replace("__LOD__", "false"));

            StringAssert.Contains("SurfaceData surfaceData = (SurfaceData)0;", srcOn, "Lit passes must zero-initialize SurfaceData.");
            StringAssert.Contains("InputData inputData = (InputData)0;", srcOn, "Lit passes must zero-initialize InputData.");
            StringAssert.Contains("\"DisableBatching\" = \"LODFading\"", srcOn, "SupportsLODCrossFade=true must emit DisableBatching=LODFading SubShader tag.");
            StringAssert.DoesNotContain("\"DisableBatching\" = \"LODFading\"", srcOff, "SupportsLODCrossFade=false must omit DisableBatching=LODFading.");
            StringAssert.Contains("#pragma multi_compile _ LOD_FADE_CROSSFADE", srcOn);
            StringAssert.Contains("LODCrossFade.hlsl", srcOn);
            StringAssert.Contains("LODFadeCrossFade(input.positionCS);", srcOn);
            StringAssert.DoesNotContain("LODFadeCrossFade(input.positionCS);", srcOff, "SupportsLODCrossFade=false must omit LODFadeCrossFade.");

            // Verify ShadowCaster and DepthOnly call UNITY_SETUP_INSTANCE_ID(input) before LODFadeCrossFade
            foreach (string passName in new[] { "Name \"ShadowCaster\"", "Name \"DepthOnly\"" })
            {
                int passStart = srcOn.IndexOf(passName, StringComparison.Ordinal);
                Assert.Greater(passStart, 0, $"Generated shader must contain {passName}.");
                int fragStart = srcOn.IndexOf("half4 Frag(", passStart, StringComparison.Ordinal);
                int setupIdx = srcOn.IndexOf("UNITY_SETUP_INSTANCE_ID(input);", fragStart, StringComparison.Ordinal);
                int lodIdx = srcOn.IndexOf("LODFadeCrossFade(input.positionCS);", fragStart, StringComparison.Ordinal);
                Assert.Greater(setupIdx, fragStart, $"{passName} Frag must call UNITY_SETUP_INSTANCE_ID(input).");
                Assert.Greater(lodIdx, setupIdx, $"{passName} Frag must call UNITY_SETUP_INSTANCE_ID(input) before LODFadeCrossFade.");
            }

            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            var shader = Track(ShaderUtil.CreateShaderAsset(srcOn, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "LODCrossFade Lit shader must compile cleanly.");
            var mat = Track(new Material(shader));
            var mesh = CreateQuadMesh(1.0f);
            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -2f));
            var proj = Matrix4x4.Ortho(-1f, 1f, -1f, 1f, 0.1f, 10f);

            var bayerTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, true));
            bayerTex.filterMode = FilterMode.Point;
            bayerTex.wrapMode = TextureWrapMode.Repeat;
            int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            var bayerPixels = new Color[16];
            for (int i = 0; i < 16; i++)
            {
                float v = (bayer[i] + 0.5f) / 16f;
                bayerPixels[i] = new Color(v, v, v, v);
            }
            bayerTex.SetPixels(bayerPixels);
            bayerTex.Apply(false, false);

            float MeasureCoverage(bool enableCrossFade, Vector4 lodFade)
            {
                if (enableCrossFade) mat.EnableKeyword("LOD_FADE_CROSSFADE");
                else mat.DisableKeyword("LOD_FADE_CROSSFADE");
                var mpb = new MaterialPropertyBlock();
                mpb.SetVector("unity_LODFade", lodFade);
                using (var cmd = new CommandBuffer())
                {
                    cmd.SetGlobalVector("_MainLightPosition", new Vector4(0f, 0f, 1f, 0f));
                    cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 1f, 1f, 1f));
                    cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.5f, 0.5f, 0.5f, 1f));
                    cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 2f, 1f));
                    cmd.SetGlobalVector("_ScaledScreenParams", new Vector4(64f, 64f, 1f + 1f / 64f, 1f + 1f / 64f));
                    cmd.SetGlobalVector("_ScreenSize", new Vector4(64f, 64f, 1f / 64f, 1f / 64f));
                    cmd.SetGlobalTexture("_DitheringTexture", bayerTex);
                    cmd.SetGlobalFloat("_DitheringTextureInvSize", 0.25f);
                    cmd.SetGlobalVector("unity_LODFade", lodFade);
                    cmd.SetRenderTarget(rt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0, mpb);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color[] px = ReadAllPixels(rt);
                int lit = 0;
                for (int i = 0; i < px.Length; i++)
                    if (px[i].r > 0.05f || px[i].g > 0.05f || px[i].b > 0.05f) lit++;
                return (float)lit / px.Length;
            }

            float covSolid = MeasureCoverage(false, new Vector4(1f, 1f, 0f, 0f));
            float covDither = MeasureCoverage(true, new Vector4(0.5f, 0.5f, 0f, 0f));
            Assert.Greater(covSolid, 0.95f, $"Solid quad coverage without LOD_FADE_CROSSFADE must be > 0.95, got {covSolid}");
            Assert.Greater(covDither, 0.2f, $"Half-faded LOD_FADE_CROSSFADE must retain partial dither coverage (>0.2), got {covDither}");
            Assert.Less(covDither, 0.85f, $"Half-faded LOD_FADE_CROSSFADE must dither-clip a substantial fraction (<0.85), got {covDither}");
        }

        [Test]
        public void ZeroGap_FoliageCompositeScene_TwoSidedLeafTrunkGrassAndLitControl_BothScales_GpuReadback()
        {
            if (!HasUrpShaders() || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("URP shader library or GPU graphics device not active in this test host.");

            Shader.globalRenderPipeline = "UniversalPipeline";
            string st9Guid = AssetDatabase.AssetPathToGUID("Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree9Wind.shadersubgraph");
            if (string.IsNullOrEmpty(st9Guid)) st9Guid = "e8af7a3452f45f542a042fef4a52065a";
            string inormGuid = AssetDatabase.AssetPathToGUID("Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTree8InterpolatedNormals.shadersubgraph");
            if (string.IsNullOrEmpty(inormGuid)) inormGuid = "76ea7aec12ca79ec1c2fcffaab4ed75f";

            // Composite foliage graph: SpeedTree9Wind -> Position & Custom MotionVector + SpeedTree8InterpolatedNormals + AlphaClip
            string foliageJson = $@"
{{
    ""m_SGVersion"": 3,
    ""m_Type"": ""UnityEditor.ShaderGraph.GraphData"",
    ""m_ObjectId"": ""g_foliage_comp"",
    ""m_Path"": ""Shader Graphs"",
    ""m_Properties"": [ {{ ""m_Id"": ""p_col"" }}, {{ ""m_Id"": ""p_amap"" }} ],
    ""m_Keywords"": [ {{ ""m_Id"": ""kw_shared"" }} ],
    ""m_Nodes"": [
        {{ ""m_Id"": ""n_pos"" }}, {{ ""m_Id"": ""n_wind"" }},
        {{ ""m_Id"": ""n_tan"" }}, {{ ""m_Id"": ""n_bitan"" }}, {{ ""m_Id"": ""n_nrm"" }}, {{ ""m_Id"": ""n_inorm"" }},
        {{ ""m_Id"": ""n_col"" }}, {{ ""m_Id"": ""n_amap"" }}, {{ ""m_Id"": ""n_samp"" }},
        {{ ""m_Id"": ""b_vp"" }}, {{ ""m_Id"": ""b_vmv"" }}, {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_nts"" }}, {{ ""m_Id"": ""b_al"" }}, {{ ""m_Id"": ""b_clip"" }}
    ],
    ""m_VertexContext"": {{ ""m_Blocks"": [ {{ ""m_Id"": ""b_vp"" }}, {{ ""m_Id"": ""b_vmv"" }} ] }},
    ""m_FragmentContext"": {{ ""m_Blocks"": [ {{ ""m_Id"": ""b_bc"" }}, {{ ""m_Id"": ""b_nts"" }}, {{ ""m_Id"": ""b_al"" }}, {{ ""m_Id"": ""b_clip"" }} ] }},
    ""m_Edges"": [
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_pos"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_wind"" }}, ""m_SlotId"": -848216056 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_wind"" }}, ""m_SlotId"": 1 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_vp"" }}, ""m_SlotId"": 0 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_wind"" }}, ""m_SlotId"": 2 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_vmv"" }}, ""m_SlotId"": 0 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_tan"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 12 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_bitan"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 13 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_nrm"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 14 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_inorm"" }}, ""m_SlotId"": 2 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_nts"" }}, ""m_SlotId"": 0 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_col"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_bc"" }}, ""m_SlotId"": 0 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_amap"" }}, ""m_SlotId"": 0 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_samp"" }}, ""m_SlotId"": 1 }} }},
        {{ ""m_OutputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""n_samp"" }}, ""m_SlotId"": 7 }}, ""m_InputSlot"": {{ ""m_Node"": {{ ""m_Id"": ""b_al"" }}, ""m_SlotId"": 0 }} }}
    ],
    ""m_ActiveTargets"": [ {{ ""m_Id"": ""t_urp"" }} ]
}}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"", ""m_ObjectId"": ""t_urp"", ""m_ActiveSubTarget"": {{ ""m_Id"": ""st_lit"" }}, ""m_SurfaceType"": 0, ""m_RenderFace"": 0, ""m_AlphaClip"": true, ""m_SupportsLODCrossFade"": true, ""m_AdditionalMotionVectorMode"": 2 }}
{{ ""m_Type"": ""UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget"", ""m_ObjectId"": ""st_lit"", ""m_WorkflowMode"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.ShaderKeyword"", ""m_ObjectId"": ""kw_shared"", ""m_Name"": ""WindShared"", ""m_DefaultReferenceName"": ""_WIND_SHARED"", ""m_KeywordType"": 0, ""m_KeywordDefinition"": 0, ""m_KeywordScope"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.ColorShaderProperty"", ""m_ObjectId"": ""p_col"", ""m_Name"": ""Tint"", ""m_DefaultReferenceName"": ""_Tint"", ""m_Value"": {{ ""r"": 0.3, ""g"": 0.75, ""b"": 0.25, ""a"": 1.0 }} }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty"", ""m_ObjectId"": ""p_amap"", ""m_Name"": ""AlphaMap"", ""m_DefaultReferenceName"": ""_AlphaMap"" }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionNode"", ""m_ObjectId"": ""n_pos"", ""m_OutputSpace"": 0, ""m_Slots"": [ {{ ""m_Id"": ""s_p"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_p"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_wind"", ""m_Name"": ""SpeedTree9Wind"", ""m_SerializedSubGraph"": ""{{\""subGraph\"":{{\""guid\"":\""{st9Guid}\""}}}}"", ""m_PropertyIds"": [ -848216056 ], ""m_PropertyGuids"": [ ""e817b56d-47f3-4894-b70a-ce5d21b83c30"" ], ""m_Slots"": [ {{ ""m_Id"": ""sw0"" }}, {{ ""m_Id"": ""sw1"" }}, {{ ""m_Id"": ""sw2"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw0"", ""m_Id"": -848216056, ""m_DisplayName"": ""ObjectSpaceVertexPosition"", ""m_ShaderOutputName"": ""_ObjectSpaceVertexPosition"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw1"", ""m_Id"": 1, ""m_DisplayName"": ""AnimatedVertexObjectSpacePosition"", ""m_ShaderOutputName"": ""AnimatedVertexObjectSpacePosition"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""sw2"", ""m_Id"": 2, ""m_DisplayName"": ""ObjectSpaceMotionVector"", ""m_ShaderOutputName"": ""ObjectSpaceMotionVector"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.TangentVectorNode"", ""m_ObjectId"": ""n_tan"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_t"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_t"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BitangentVectorNode"", ""m_ObjectId"": ""n_bitan"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_b"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_b"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalVectorNode"", ""m_ObjectId"": ""n_nrm"", ""m_Space"": 2, ""m_Slots"": [ {{ ""m_Id"": ""s_n"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_n"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.SubGraphNode"", ""m_ObjectId"": ""n_inorm"", ""m_Name"": ""SpeedTree8InterpolatedNormals"", ""m_SerializedSubGraph"": ""{{\""subGraph\"":{{\""guid\"":\""{inormGuid}\""}}}}"", ""m_Slots"": [ {{ ""m_Id"": ""si2"" }}, {{ ""m_Id"": ""si3"" }}, {{ ""m_Id"": ""si4"" }}, {{ ""m_Id"": ""so2"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si2"", ""m_Id"": 12, ""m_DisplayName"": ""Interpolated Tangent (WS)"", ""m_ShaderOutputName"": ""Interpolated_Tangent_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si3"", ""m_Id"": 13, ""m_DisplayName"": ""Interpolated Bitangent (WS)"", ""m_ShaderOutputName"": ""Interpolated_Bitangent_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""si4"", ""m_Id"": 14, ""m_DisplayName"": ""Interpolated Normal (WS)"", ""m_ShaderOutputName"": ""Interpolated_Normal_WS"", ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""so2"", ""m_Id"": 2, ""m_DisplayName"": ""NormalTS"", ""m_ShaderOutputName"": ""NormalTS"", ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_col"", ""m_Property"": {{ ""m_Id"": ""p_col"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_col"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""s_col"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PropertyNode"", ""m_ObjectId"": ""n_amap"", ""m_Property"": {{ ""m_Id"": ""p_amap"" }}, ""m_Slots"": [ {{ ""m_Id"": ""s_amap"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DMaterialSlot"", ""m_ObjectId"": ""s_amap"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.SampleTexture2DNode"", ""m_ObjectId"": ""n_samp"", ""m_Slots"": [ {{ ""m_Id"": ""ss_0"" }}, {{ ""m_Id"": ""ss_1"" }}, {{ ""m_Id"": ""ss_7"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector4MaterialSlot"", ""m_ObjectId"": ""ss_0"", ""m_Id"": 0, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Texture2DInputMaterialSlot"", ""m_ObjectId"": ""ss_1"", ""m_Id"": 1, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""ss_7"", ""m_Id"": 7, ""m_SlotType"": 1 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vp"", ""m_SerializedDescriptor"": ""VertexDescription.Position"", ""m_Slots"": [ {{ ""m_Id"": ""s_bvp"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.PositionMaterialSlot"", ""m_ObjectId"": ""s_bvp"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_vmv"", ""m_SerializedDescriptor"": ""VertexDescription.MotionVector"", ""m_Slots"": [ {{ ""m_Id"": ""s_bvmv"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector3MaterialSlot"", ""m_ObjectId"": ""s_bvmv"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_bc"", ""m_SerializedDescriptor"": ""SurfaceDescription.BaseColor"", ""m_Slots"": [ {{ ""m_Id"": ""s_bbc"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.ColorRGBMaterialSlot"", ""m_ObjectId"": ""s_bbc"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_nts"", ""m_SerializedDescriptor"": ""SurfaceDescription.NormalTS"", ""m_Slots"": [ {{ ""m_Id"": ""s_bnts"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.NormalMaterialSlot"", ""m_ObjectId"": ""s_bnts"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_al"", ""m_SerializedDescriptor"": ""SurfaceDescription.Alpha"", ""m_Slots"": [ {{ ""m_Id"": ""s_bal"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_bal"", ""m_Id"": 0, ""m_SlotType"": 0 }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.BlockNode"", ""m_ObjectId"": ""b_clip"", ""m_SerializedDescriptor"": ""SurfaceDescription.AlphaClipThreshold"", ""m_Slots"": [ {{ ""m_Id"": ""s_bclip"" }} ] }}
{{ ""m_Type"": ""UnityEditor.ShaderGraph.Vector1MaterialSlot"", ""m_ObjectId"": ""s_bclip"", ""m_Id"": 0, ""m_SlotType"": 0, ""m_Value"": 0.5 }}
";
            string foliageSrc = ShaderGraphImporter.GenerateShaderSourceFromText("SG_ZeroGap_FoliageComposite", foliageJson);
            var foliageShader = Track(ShaderUtil.CreateShaderAsset(foliageSrc, false));
            Assert.IsFalse(ShaderUtil.ShaderHasError(foliageShader), "Composite foliage shader must compile cleanly.");

            var leafMat = Track(new Material(foliageShader));
            int fwdPass = leafMat.FindPass("Universal Forward");
            int mvPass = leafMat.FindPass("MotionVectors");
            int dnPass = leafMat.FindPass("DepthNormals");
            int scPass = leafMat.FindPass("ShadowCaster");
            Assert.GreaterOrEqual(fwdPass, 0);
            Assert.GreaterOrEqual(mvPass, 0);
            Assert.GreaterOrEqual(dnPass, 0);
            Assert.GreaterOrEqual(scPass, 0);

            var urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.IsNotNull(urpLitShader, "Ordinary URP Lit shader must be available as control.");

            // Alpha mask texture: solid center disk, transparent border
            var leafAlphaTex = Track(new Texture2D(16, 16, TextureFormat.RGBA32, false));
            var maskPx = new Color[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool inside = x >= 3 && x <= 12 && y >= 3 && y <= 12;
                    maskPx[y * 16 + x] = new Color(1f, 1f, 1f, inside ? 1f : 0f);
                }
            leafAlphaTex.SetPixels(maskPx);
            leafAlphaTex.Apply(false, false);
            var solidTex = CreateSolidTexture(Color.white);

            // Tall quad [y: 0..6] for wind-animated leaf card & trunk
            Mesh MakeTallCard(float w, float h, Vector3 nrm)
            {
                var m = Track(new Mesh());
                m.vertices = new[] { new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(w, h, 0f), new Vector3(-w, h, 0f) };
                m.normals = new[] { nrm, nrm, nrm, nrm };
                m.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
                var u = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                m.uv = u; m.uv2 = u; m.uv3 = u; m.uv4 = u;
                // Clockwise front-face winding in Unity left-handed clip space (front-facing on both Vulkan and OpenGL Core)
                m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                m.RecalculateBounds();
                return m;
            }

            var leafMesh = MakeTallCard(1.2f, 5.0f, new Vector3(0.35f, 0.35f, 0.868f).normalized);
            var trunkMesh = MakeTallCard(0.6f, 5.0f, Vector3.forward);
            var grassMesh = MakeTallCard(1.0f, 2.0f, Vector3.forward);
            var controlMesh = MakeTallCard(1.0f, 2.0f, Vector3.forward);

            leafMat.EnableKeyword("_WIND_SHARED");
            leafMat.SetColor("_Tint", new Color(0.25f, 0.8f, 0.25f, 1f));
            leafMat.SetTexture("_AlphaMap", leafAlphaTex);

            var trunkMat = Track(new Material(foliageShader));
            trunkMat.EnableKeyword("_WIND_SHARED");
            trunkMat.SetColor("_Tint", new Color(0.55f, 0.35f, 0.2f, 1f));
            trunkMat.SetTexture("_AlphaMap", solidTex);

            var grassMat = Track(new Material(foliageShader));
            grassMat.DisableKeyword("_WIND_SHARED");
            grassMat.SetColor("_Tint", new Color(0.35f, 0.65f, 0.2f, 1f));
            grassMat.SetTexture("_AlphaMap", solidTex);

            var litControlMat = Track(new Material(urpLitShader));
            litControlMat.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.85f, 1f));

            Matrix4x4 leafM = Matrix4x4.Translate(new Vector3(-3.5f, -2.5f, 0f));
            Matrix4x4 trunkM = Matrix4x4.Translate(new Vector3(-1.0f, -2.5f, 0f));
            Matrix4x4 grassM = Matrix4x4.Translate(new Vector3(1.5f, -2.5f, 0f));
            Matrix4x4 litM = Matrix4x4.Translate(new Vector3(4.0f, -1.0f, 0f));
            var view = Matrix4x4.Translate(new Vector3(0f, 0f, -8f));
            var proj = Matrix4x4.Ortho(-6f, 6f, -3.5f, 3.5f, 0.1f, 20f);
            Matrix4x4 vp = GL.GetGPUProjectionMatrix(proj, true) * view;

            // Test BOTH camera scales: 0.8x (104x58) and 1.0x (128x72)
            var scales = new (int w, int h, string label)[] { (104, 58, "0.8x"), (128, 72, "1.0x") };
            for (int s = 0; s < scales.Length; s++)
            {
                int w = scales[s].w, h = scales[s].h;
                string lbl = scales[s].label;
                var colorRt = Track(new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32));
                var mvRt = Track(new RenderTexture(w, h, 16, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
                var dnRt = Track(new RenderTexture(w, h, 16, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
                colorRt.Create(); mvRt.Create(); dnRt.Create();

                void SetWindHistory(CommandBuffer cmd, float bendNow, float bendPrev)
                {
                    cmd.SetGlobalVector("_MainLightPosition", new Vector4(0.3f, 0.6f, 0.74f, 0f));
                    cmd.SetGlobalVector("_MainLightColor", new Vector4(1f, 0.98f, 0.95f, 1f));
                    cmd.SetGlobalVector("unity_AmbientSky", new Vector4(0.35f, 0.35f, 0.4f, 1f));
                    cmd.SetGlobalVector("_WorldSpaceCameraPos", new Vector4(0f, 0f, 8f, 1f));
                    cmd.SetGlobalMatrix("_NonJitteredViewProjMatrix", vp);
                    cmd.SetGlobalMatrix("_PrevViewProjMatrix", vp);
                    cmd.SetGlobalMatrix("unity_MatrixPreviousM", Matrix4x4.identity);
                    cmd.SetGlobalVector("unity_MotionVectorsParams", new Vector4(0f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_WindVector", new Vector4(1f, 0f, 0f, 0.5f));
                    cmd.SetGlobalVector("_ST_TreeExtents_SharedHeightStart", new Vector4(5f, 5f, 5f, 0.05f));
                    cmd.SetGlobalVector("_ST_BranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_Shared_NoisePosTurbulence_Independence", new Vector4(0.1f, 0f, 0.1f, 1f));
                    cmd.SetGlobalVector("_ST_Shared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(bendNow, 0.2f, 0.5f, 0f));
                    cmd.SetGlobalVector("_ST_HistoryWindVector", new Vector4(1f, 0f, 0f, 0.5f));
                    cmd.SetGlobalVector("_ST_HistoryTreeExtents_SharedHeightStart", new Vector4(5f, 5f, 5f, 0.05f));
                    cmd.SetGlobalVector("_ST_HistoryBranchStretchLimits", new Vector4(1f, 1f, 0f, 0f));
                    cmd.SetGlobalVector("_ST_HistoryShared_NoisePosTurbulence_Independence", new Vector4(0.1f, 0f, 0.1f, 1f));
                    cmd.SetGlobalVector("_ST_HistoryShared_Bend_Oscillation_Turbulence_Flexibility", new Vector4(bendPrev, 0.2f, 0.5f, 0f));
                }

                // Frame 0 (calm) vs Frame 1 (windy): render Color, MotionVectors, DepthNormals, ShadowCaster
                Color[] RenderSceneColor(float bendNow, float bendPrev)
                {
                    using (var cmd = new CommandBuffer())
                    {
                        SetWindHistory(cmd, bendNow, bendPrev);
                        cmd.SetRenderTarget(colorRt);
                        cmd.ClearRenderTarget(true, true, Color.black);
                        cmd.SetViewProjectionMatrices(view, proj);
                        cmd.DrawMesh(leafMesh, leafM, leafMat, 0, fwdPass);
                        cmd.DrawMesh(trunkMesh, trunkM, trunkMat, 0, fwdPass);
                        cmd.DrawMesh(grassMesh, grassM, grassMat, 0, fwdPass);
                        cmd.DrawMesh(controlMesh, litM, litControlMat, 0, 0);
                        Graphics.ExecuteCommandBuffer(cmd);
                    }
                    return ReadAllPixels(colorRt);
                }

                Color[] frame0 = RenderSceneColor(0.0f, 0.0f);
                Color[] frame1 = RenderSceneColor(2.5f, 0.0f);

                // Left half (windy leaf + trunk) must move; right-most ordinary Lit control column must remain bit-identical!
                ComputeRgbMaeAndMaxTile32(frame0, frame1, w, h, out float maeScene, out float maxTileScene);
                Assert.Greater(maxTileScene, 0.03f, $"[{lbl}] Wind-active leaf/trunk tiles must visibly move between history frames (maxTile32={maxTileScene}, mae={maeScene})");

                // Verify stationary grass & ordinary Lit control pixels stayed bit-stationary
                int litX = Mathf.RoundToInt(0.83f * (w - 1));
                int litY = Mathf.RoundToInt(0.5f * (h - 1));
                Color lit0 = frame0[litY * w + litX];
                Color lit1 = frame1[litY * w + litX];
                Assert.Greater(lit0.b, 0.1f, $"[{lbl}] Ordinary Lit control mesh must render lit, got {lit0}");
                Assert.Less(Mathf.Abs(lit0.r - lit1.r) + Mathf.Abs(lit0.g - lit1.g) + Mathf.Abs(lit0.b - lit1.b), 0.002f,
                    $"[{lbl}] Ordinary Lit control mesh must remain unaffected by ShaderGraph wind (f0={lit0}, f1={lit1})");

                // MotionVectors pass: wind-active trunk outputs non-zero RG velocity, stationary grass outputs 0
                using (var cmd = new CommandBuffer())
                {
                    SetWindHistory(cmd, 2.5f, 0.0f);
                    cmd.SetRenderTarget(mvRt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.SetGlobalMatrix("unity_MatrixPreviousM", leafM);
                    cmd.DrawMesh(leafMesh, leafM, leafMat, 0, mvPass);
                    cmd.SetGlobalMatrix("unity_MatrixPreviousM", trunkM);
                    cmd.DrawMesh(trunkMesh, trunkM, trunkMat, 0, mvPass);
                    cmd.SetGlobalMatrix("unity_MatrixPreviousM", grassM);
                    cmd.DrawMesh(grassMesh, grassM, grassMat, 0, mvPass);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color[] mvPx = ReadFloatAllPixels(mvRt);
                float maxLeafTrunkMv = 0f;
                for (int y = h / 2; y < h; y++)
                    for (int x = 0; x < w / 2; x++)
                        maxLeafTrunkMv = Mathf.Max(maxLeafTrunkMv, Mathf.Abs(mvPx[y * w + x].r) + Mathf.Abs(mvPx[y * w + x].g));
                Assert.Greater(maxLeafTrunkMv, 0.01f, $"[{lbl}] Wind-active foliage must emit non-zero RG motion vectors (got {maxLeafTrunkMv})");

                int grassX = Mathf.RoundToInt(0.625f * (w - 1));
                int grassY = Mathf.RoundToInt(0.3f * (h - 1));
                Color grassMv = mvPx[grassY * w + grassX];
                Assert.Less(Mathf.Abs(grassMv.r) + Mathf.Abs(grassMv.g), 0.002f, $"[{lbl}] Stationary grass must emit zero motion vector, got {grassMv}");

                // DepthNormals pass executes cleanly without NaN/errors
                using (var cmd = new CommandBuffer())
                {
                    SetWindHistory(cmd, 2.5f, 0.0f);
                    cmd.DisableShaderKeyword("_GBUFFER_NORMALS_OCT");
                    cmd.SetRenderTarget(dnRt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(leafMesh, leafM, leafMat, 0, dnPass);
                    cmd.DrawMesh(trunkMesh, trunkM, trunkMat, 0, dnPass);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                Color[] dnPx = ReadFloatAllPixels(dnRt);
                int finiteNormPx = 0;
                for (int i = 0; i < dnPx.Length; i++)
                {
                    Assert.IsFalse(float.IsNaN(dnPx[i].r) || float.IsNaN(dnPx[i].g) || float.IsNaN(dnPx[i].b), $"[{lbl}] DepthNormals must contain zero NaNs.");
                    if (Mathf.Abs(dnPx[i].r) + Mathf.Abs(dnPx[i].g) + Mathf.Abs(dnPx[i].b) > 0.1f) finiteNormPx++;
                }
                Assert.Greater(finiteNormPx, 32, $"[{lbl}] DepthNormals pass must populate foliage normal pixels (got {finiteNormPx})");

                // ShadowCaster pass executes cleanly without clobbering DepthNormals readback
                using (var cmd = new CommandBuffer())
                {
                    SetWindHistory(cmd, 2.5f, 0.0f);
                    cmd.SetRenderTarget(dnRt);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.SetViewProjectionMatrices(view, proj);
                    cmd.DrawMesh(leafMesh, leafM, leafMat, 0, scPass);
                    cmd.DrawMesh(trunkMesh, trunkM, trunkMat, 0, scPass);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
            }
        }
    }
}
