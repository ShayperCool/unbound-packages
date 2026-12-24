using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.ProBuilder
{
    public static class BuiltinMaterials
    {
        public const string faceShader = "Hidden/ProBuilder/FaceHighlight";
        public const string lineShader = "Hidden/ProBuilder/LineBillboard";
        public const string lineShaderMetal = "Hidden/ProBuilder/LineBillboardMetal";
        public const string pointShader = "Hidden/ProBuilder/PointBillboard";
        public const string wireShader = "Hidden/ProBuilder/FaceHighlight";
        public const string dotShader = "Hidden/ProBuilder/VertexShader";

        private static bool s_IsInitialized;
        private static Material s_DefaultMaterial;
        private static Material s_ColliderMaterial;
        private static Material s_TriggerMaterial;
        private static Material s_NoDrawMaterial;
        private static Material s_UnlitVertexColor;
        private static bool s_GeometryShadersSupported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticCaches()
        {
            s_IsInitialized = false;
            s_DefaultMaterial = null;
            s_ColliderMaterial = null;
            s_TriggerMaterial = null;
            s_NoDrawMaterial = null;
            s_UnlitVertexColor = null;
        }

        public static bool geometryShadersSupported
        {
            get
            {
                Init();
                return s_GeometryShadersSupported;
            }
        }

        public static Material defaultMaterial
        {
            get
            {
                Init();
                if (s_DefaultMaterial == null)
                    s_DefaultMaterial = ResolveDefaultMaterial();
                return s_DefaultMaterial;
            }
        }

        internal static Material colliderMaterial
        {
            get
            {
                Init();
                if (s_ColliderMaterial == null)
                    s_ColliderMaterial = Resources.Load<Material>("Materials/Collider") ?? defaultMaterial;
                return s_ColliderMaterial;
            }
        }

        internal static Material triggerMaterial
        {
            get
            {
                Init();
                if (s_TriggerMaterial == null)
                    s_TriggerMaterial = Resources.Load<Material>("Materials/Trigger") ?? defaultMaterial;
                return s_TriggerMaterial;
            }
        }

        internal static Material noDrawMaterial
        {
            get
            {
                Init();
                if (s_NoDrawMaterial == null)
                    s_NoDrawMaterial = Resources.Load<Material>("Materials/NoDraw") ?? defaultMaterial;
                return s_NoDrawMaterial;
            }
        }

        internal static Material unlitVertexColor
        {
            get
            {
                Init();
                if (s_UnlitVertexColor == null)
                {
                    var sh = Shader.Find("ProBuilder/UnlitVertexColor") ?? FindSafeFallbackShader();
                    s_UnlitVertexColor = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                }
                return s_UnlitVertexColor;
            }
        }

        private static void Init()
        {
            if (s_IsInitialized) return;
            s_IsInitialized = true;
            s_GeometryShadersSupported = SystemInfo.supportsGeometryShaders;
            s_DefaultMaterial = ResolveDefaultMaterial();
        }

        private static Material ResolveDefaultMaterial()
        {
            var mat = Resources.Load<Material>("Materials/ProBuilderDefault");
            var pbShader = Shader.Find("ProBuilder6/Standard Vertex Color")
                           ?? Shader.Find("ProBuilder/Standard Vertex Color")
                           ?? Shader.Find("ProBuilder/Diffuse Vertex Color");

            if (mat != null)
            {
                if (mat.shader == null || !mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader")
                {
                    var fallback = pbShader ?? FindSafeFallbackShader();
                    if (fallback != null)
                        mat.shader = fallback;
                }
                if (mat.HasProperty("_MainTex") && mat.mainTexture == null)
                {
                    var grid = Resources.Load<Texture2D>("Textures/GridBox_Default");
                    if (grid != null)
                        mat.mainTexture = grid;
                }
                return mat;
            }

            var shader = pbShader ?? FindSafeFallbackShader();
            var created = new Material(shader)
            {
                name = "ProBuilderDefault",
                hideFlags = HideFlags.HideAndDontSave
            };
            var gridTex = Resources.Load<Texture2D>("Textures/GridBox_Default");
            if (gridTex != null && created.HasProperty("_MainTex"))
                created.mainTexture = gridTex;
            return created;
        }

        private static Shader FindSafeFallbackShader()
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                var rpMat = GraphicsSettings.currentRenderPipeline.defaultMaterial;
                if (rpMat != null && rpMat.shader != null)
                    return rpMat.shader;
            }
            return Shader.Find("Universal Render Pipeline/Lit")
                   ?? Shader.Find("Standard")
                   ?? Shader.Find("Diffuse")
                   ?? Shader.Find("Unlit/Color")
                   ?? Shader.Find("Sprites/Default");
        }
    }
}
