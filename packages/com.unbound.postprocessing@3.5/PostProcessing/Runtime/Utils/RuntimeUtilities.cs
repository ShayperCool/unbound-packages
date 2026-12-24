using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using UnityEngine.SceneManagement;

namespace UnityEngine.Rendering.PostProcessing
{
    public static class RuntimeUtilities
    {
        static Texture2D s_WhiteTexture;
        public static Texture2D whiteTexture
        {
            get
            {
                if (s_WhiteTexture == null)
                {
                    s_WhiteTexture = new Texture2D(1, 1, TextureFormat.ARGB32, false) { name = "White Texture", hideFlags = HideFlags.DontSave };
                    s_WhiteTexture.SetPixel(0, 0, Color.white);
                    s_WhiteTexture.Apply();
                }
                return s_WhiteTexture;
            }
        }

        static Texture3D s_WhiteTexture3D;
        public static Texture3D whiteTexture3D
        {
            get
            {
                if (s_WhiteTexture3D == null)
                {
                    s_WhiteTexture3D = new Texture3D(1, 1, 1, TextureFormat.ARGB32, false) { name = "White Texture 3D", hideFlags = HideFlags.DontSave };
                    s_WhiteTexture3D.SetPixels(new[] { Color.white });
                    s_WhiteTexture3D.Apply();
                }
                return s_WhiteTexture3D;
            }
        }

        static Texture2D s_BlackTexture;
        public static Texture2D blackTexture
        {
            get
            {
                if (s_BlackTexture == null)
                {
                    s_BlackTexture = new Texture2D(1, 1, TextureFormat.ARGB32, false) { name = "Black Texture", hideFlags = HideFlags.DontSave };
                    s_BlackTexture.SetPixel(0, 0, Color.black);
                    s_BlackTexture.Apply();
                }
                return s_BlackTexture;
            }
        }

        static Texture3D s_BlackTexture3D;
        public static Texture3D blackTexture3D
        {
            get
            {
                if (s_BlackTexture3D == null)
                {
                    s_BlackTexture3D = new Texture3D(1, 1, 1, TextureFormat.ARGB32, false) { name = "Black Texture 3D", hideFlags = HideFlags.DontSave };
                    s_BlackTexture3D.SetPixels(new[] { Color.black });
                    s_BlackTexture3D.Apply();
                }
                return s_BlackTexture3D;
            }
        }

        static Texture2D s_TransparentTexture;
        public static Texture2D transparentTexture
        {
            get
            {
                if (s_TransparentTexture == null)
                {
                    s_TransparentTexture = new Texture2D(1, 1, TextureFormat.ARGB32, false) { name = "Transparent Texture", hideFlags = HideFlags.DontSave };
                    s_TransparentTexture.SetPixel(0, 0, Color.clear);
                    s_TransparentTexture.Apply();
                }
                return s_TransparentTexture;
            }
        }

        static Texture3D s_TransparentTexture3D;
        public static Texture3D transparentTexture3D
        {
            get
            {
                if (s_TransparentTexture3D == null)
                {
                    s_TransparentTexture3D = new Texture3D(1, 1, 1, TextureFormat.ARGB32, false) { name = "Transparent Texture 3D", hideFlags = HideFlags.DontSave };
                    s_TransparentTexture3D.SetPixels(new[] { Color.clear });
                    s_TransparentTexture3D.Apply();
                }
                return s_TransparentTexture3D;
            }
        }

        static readonly Dictionary<int, Texture2D> s_LutStrips = new Dictionary<int, Texture2D>();

        public static Texture2D GetLutStrip(int size)
        {
            if (size <= 0)
                size = 16;

            if (!s_LutStrips.TryGetValue(size, out var texture) || texture == null)
            {
                int width = size * size;
                int height = size;
                var pixels = new Color[width * height];
                float inv = 1f / (size - 1f);

                for (int z = 0; z < size; z++)
                {
                    int zOffset = z * size;
                    float b = z * inv;
                    for (int y = 0; y < size; y++)
                    {
                        float g = y * inv;
                        int rowOffset = y * width + zOffset;
                        for (int x = 0; x < size; x++)
                        {
                            pixels[rowOffset + x] = new Color(x * inv, g, b, 1f);
                        }
                    }
                }

                texture = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
                {
                    name = "Strip Lut" + size,
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 0
                };
                texture.SetPixels(pixels);
                texture.Apply(false, false);
                s_LutStrips[size] = texture;
            }

            return texture;
        }

        static Mesh s_FullscreenTriangle;
        public static Mesh fullscreenTriangle
        {
            get
            {
                if (s_FullscreenTriangle != null)
                    return s_FullscreenTriangle;

                s_FullscreenTriangle = new Mesh { name = "Fullscreen Triangle", hideFlags = HideFlags.DontSave };
                s_FullscreenTriangle.SetVertices(new List<Vector3>
                {
                    new Vector3(-1f, -1f, 0f),
                    new Vector3(-1f,  3f, 0f),
                    new Vector3( 3f, -1f, 0f)
                });
                s_FullscreenTriangle.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Triangles, 0, false);
                s_FullscreenTriangle.UploadMeshData(false);
                return s_FullscreenTriangle;
            }
        }

        static Material s_CopyStdMaterial;
        public static Material copyStdMaterial
        {
            get
            {
                if (s_CopyStdMaterial == null)
                {
                    var shader = Shader.Find("Hidden/PostProcessing/CopyStd");
                    if (shader != null)
                        s_CopyStdMaterial = new Material(shader) { name = "PostProcess - CopyStd", hideFlags = HideFlags.HideAndDontSave };
                }
                return s_CopyStdMaterial;
            }
        }

        static Material s_CopyStdFromDoubleWideMaterial;
        public static Material copyStdFromDoubleWideMaterial
        {
            get
            {
                if (s_CopyStdFromDoubleWideMaterial == null)
                {
                    var shader = Shader.Find("Hidden/PostProcessing/CopyStdFromDoubleWide");
                    if (shader != null)
                        s_CopyStdFromDoubleWideMaterial = new Material(shader) { name = "PostProcess - CopyStdFromDoubleWide", hideFlags = HideFlags.HideAndDontSave };
                }
                return s_CopyStdFromDoubleWideMaterial;
            }
        }

        static Material s_CopyMaterial;
        public static Material copyMaterial
        {
            get
            {
                if (s_CopyMaterial == null)
                {
                    var shader = Shader.Find("Hidden/PostProcessing/Copy");
                    if (shader != null)
                        s_CopyMaterial = new Material(shader) { name = "PostProcess - Copy", hideFlags = HideFlags.HideAndDontSave };
                }
                return s_CopyMaterial;
            }
        }

        static Material s_CopyFromTexArrayMaterial;
        public static Material copyFromTexArrayMaterial
        {
            get
            {
                if (s_CopyFromTexArrayMaterial == null)
                {
                    var shader = Shader.Find("Hidden/PostProcessing/CopyStdFromTexArray");
                    if (shader != null)
                        s_CopyFromTexArrayMaterial = new Material(shader) { name = "PostProcess - CopyFromTexArray", hideFlags = HideFlags.HideAndDontSave };
                }
                return s_CopyFromTexArrayMaterial;
            }
        }

        static PropertySheet s_CopySheet;
        public static PropertySheet copySheet
        {
            get
            {
                if (s_CopySheet == null && copyMaterial != null)
                    s_CopySheet = new PropertySheet(copyMaterial);
                return s_CopySheet;
            }
        }

        static PropertySheet s_CopyFromTexArraySheet;
        public static PropertySheet copyFromTexArraySheet
        {
            get
            {
                if (s_CopyFromTexArraySheet == null && copyFromTexArrayMaterial != null)
                    s_CopyFromTexArraySheet = new PropertySheet(copyFromTexArrayMaterial);
                return s_CopyFromTexArraySheet;
            }
        }

        public static bool scriptableRenderPipelineActive => GraphicsSettings.currentRenderPipeline != null;

        public static bool supportsDeferredShading => SystemInfo.graphicsShaderLevel >= 30;

        public static bool supportsDepthNormals => SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth);

        public static bool isSinglePassStereoEnabled => false;

        public static bool isVREnabled => XRSettingsHelper.enabled;

        public static bool isAndroidOpenGL => Application.platform == RuntimePlatform.Android && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Vulkan;

        public static bool isWebNonWebGPU => Application.platform == RuntimePlatform.WebGLPlayer && SystemInfo.graphicsDeviceType != GraphicsDeviceType.WebGPU;

        public static RenderTextureFormat defaultHDRRenderTextureFormat
        {
            get
            {
                if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float))
                    return RenderTextureFormat.RGB111110Float;
                if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf))
                    return RenderTextureFormat.ARGBHalf;
                return RenderTextureFormat.DefaultHDR;
            }
        }

        public static bool isFloatingPointFormat(RenderTextureFormat format)
        {
            return format == RenderTextureFormat.DefaultHDR
                || format == RenderTextureFormat.ARGBHalf
                || format == RenderTextureFormat.ARGBFloat
                || format == RenderTextureFormat.RGFloat
                || format == RenderTextureFormat.RGHalf
                || format == RenderTextureFormat.RFloat
                || format == RenderTextureFormat.RHalf
                || format == RenderTextureFormat.RGB111110Float;
        }

        public static bool isLinearColorSpace => QualitySettings.activeColorSpace == ColorSpace.Linear;

        public static bool isOpenGLES
        {
            get
            {
                var t = SystemInfo.graphicsDeviceType;
                return t == GraphicsDeviceType.OpenGLES3;
            }
        }

        public static bool isSinglePassStereoSelected => false;

        public static void Destroy(Object obj)
        {
            if (obj != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(obj);
                else
                    Object.DestroyImmediate(obj);
            }
        }

        public static bool IsPostProcessingActive(PostProcessLayer layer)
        {
            return layer != null && layer.enabled;
        }

        public static bool IsTemporalAntialiasingActive(PostProcessLayer layer)
        {
            return IsPostProcessingActive(layer)
                && layer.antialiasingMode == PostProcessLayer.Antialiasing.TemporalAntialiasing
                && layer.temporalAntialiasing.IsSupported();
        }

        public static IEnumerable<T> GetAllSceneObjects<T>() where T : Component
        {
            var queue = new Queue<Transform>();
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
                yield break;

            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                queue.Enqueue(roots[i].transform);
                var comp = roots[i].GetComponent<T>();
                if (comp != null)
                    yield return comp;
            }

            while (queue.Count > 0)
            {
                var t = queue.Dequeue();
                for (int i = 0; i < t.childCount; i++)
                {
                    var child = t.GetChild(i);
                    queue.Enqueue(child);
                    var comp = child.GetComponent<T>();
                    if (comp != null)
                        yield return comp;
                }
            }
        }

        public static void CreateIfNull<T>(ref T obj) where T : class, new()
        {
            if (obj == null)
                obj = new T();
        }

        public static float Exp2(float x)
        {
            return Mathf.Pow(2f, x);
        }

        public static Matrix4x4 GetJitteredPerspectiveProjectionMatrix(Camera camera, Vector2 offset)
        {
            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;
            float vertical = Mathf.Tan(0.5f * Mathf.Deg2Rad * camera.fieldOfView) * near;
            float horizontal = vertical * camera.aspect;

            offset.x *= horizontal / (0.5f * Mathf.Max(1, camera.pixelWidth));
            offset.y *= vertical / (0.5f * Mathf.Max(1, camera.pixelHeight));

            var matrix = camera.projectionMatrix;
            matrix[0, 2] += offset.x / horizontal;
            matrix[1, 2] += offset.y / vertical;
            return matrix;
        }

        public static Matrix4x4 GetJitteredOrthographicProjectionMatrix(Camera camera, Vector2 offset)
        {
            float vertical = camera.orthographicSize;
            float horizontal = vertical * camera.aspect;

            offset.x *= horizontal / (0.5f * Mathf.Max(1, camera.pixelWidth));
            offset.y *= vertical / (0.5f * Mathf.Max(1, camera.pixelHeight));

            float left = offset.x - horizontal;
            float right = offset.x + horizontal;
            float top = offset.y + vertical;
            float bottom = offset.y - vertical;

            return Matrix4x4.Ortho(left, right, bottom, top, camera.nearClipPlane, camera.farClipPlane);
        }

        public static Matrix4x4 GenerateJitteredProjectionMatrixFromOriginal(PostProcessRenderContext context, Matrix4x4 origProj, Vector2 jitter)
        {
            var planes = origProj.decomposeProjection;
            float vertFov = Math.Abs(planes.top) + Math.Abs(planes.bottom);
            float horizFov = Math.Abs(planes.left) + Math.Abs(planes.right);

            var planeJitter = new Vector2(jitter.x * horizFov / Mathf.Max(1, context.screenWidth),
                                          jitter.y * vertFov / Mathf.Max(1, context.screenHeight));

            planes.left += planeJitter.x;
            planes.right += planeJitter.x;
            planes.top += planeJitter.y;
            planes.bottom += planeJitter.y;

            return Matrix4x4.Frustum(planes);
        }

        static List<Type> s_AssemblyTypes;
        public static IEnumerable<Type> GetAllAssemblyTypes()
        {
            if (s_AssemblyTypes == null)
            {
                s_AssemblyTypes = new List<Type>();
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    var asm = assemblies[i];
                    if (asm.IsDynamic)
                        continue;
                    try
                    {
                        var types = asm.GetTypes();
                        for (int j = 0; j < types.Length; j++)
                            s_AssemblyTypes.Add(types[j]);
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        if (ex.Types != null)
                        {
                            for (int j = 0; j < ex.Types.Length; j++)
                                if (ex.Types[j] != null)
                                    s_AssemblyTypes.Add(ex.Types[j]);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return s_AssemblyTypes;
        }

        public static IEnumerable<Type> GetAllTypesDerivedFrom<T>()
        {
            var baseType = typeof(T);
            var result = new List<Type>();
            foreach (var type in GetAllAssemblyTypes())
            {
                if (type != null && type.IsSubclassOf(baseType))
                    result.Add(type);
            }
            return result;
        }

        public static T GetAttribute<T>(this Type type) where T : Attribute
        {
            var attrs = type.GetCustomAttributes(typeof(T), false);
            return attrs != null && attrs.Length > 0 ? (T)attrs[0] : null;
        }

        public static Attribute[] GetMemberAttributes<TType, TValue>(Expression<Func<TType, TValue>> expr)
        {
            Expression body = expr;
            if (body is LambdaExpression lambda)
                body = lambda.Body;

            if (body is MemberExpression me)
            {
                var fi = me.Member as FieldInfo;
                if (fi != null)
                    return (Attribute[])fi.GetCustomAttributes(typeof(Attribute), false);
                var pi = me.Member as PropertyInfo;
                if (pi != null)
                    return (Attribute[])pi.GetCustomAttributes(typeof(Attribute), false);
            }

            return Array.Empty<Attribute>();
        }

        public static string GetFieldPath<TType, TValue>(Expression<Func<TType, TValue>> expr)
        {
            MemberExpression me;
            switch (expr.Body.NodeType)
            {
                case ExpressionType.MemberAccess:
                    me = expr.Body as MemberExpression;
                    break;
                case ExpressionType.Convert:
                case ExpressionType.ConvertChecked:
                    me = (expr.Body as UnaryExpression)?.Operand as MemberExpression;
                    break;
                default:
                    throw new InvalidOperationException();
            }

            var members = new List<string>();
            while (me != null)
            {
                members.Add(me.Member.Name);
                me = me.Expression as MemberExpression;
            }

            var sb = new StringBuilder();
            for (int i = members.Count - 1; i >= 0; i--)
            {
                sb.Append(members[i]);
                if (i > 0)
                    sb.Append('.');
            }
            return sb.ToString();
        }

        public static void SetRenderTargetWithLoadStoreAction(this CommandBuffer cmd, RenderTargetIdentifier rt, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction)
        {
            cmd.SetRenderTarget(rt, loadAction, storeAction);
        }

        public static void SetRenderTargetWithLoadStoreAction(this CommandBuffer cmd, RenderTargetIdentifier rt, RenderBufferLoadAction loadAction, RenderBufferStoreAction storeAction, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction)
        {
            cmd.SetRenderTarget(rt, loadAction, storeAction, depthLoadAction, depthStoreAction);
        }

        public static void SetRenderTargetWithLoadStoreAction(this CommandBuffer cmd, RenderTargetIdentifier color, RenderBufferLoadAction colorLoadAction, RenderBufferStoreAction colorStoreAction, RenderTargetIdentifier depth, RenderBufferLoadAction depthLoadAction, RenderBufferStoreAction depthStoreAction)
        {
            cmd.SetRenderTarget(color, colorLoadAction, colorStoreAction, depth, depthLoadAction, depthStoreAction);
        }

        public static void BlitFullscreenTriangle(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, bool clear = false, Rect? viewport = null, bool preserveDepth = false)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            var loadAction = viewport == null ? RenderBufferLoadAction.DontCare : RenderBufferLoadAction.Load;
            cmd.SetRenderTargetWithLoadStoreAction(destination, loadAction, RenderBufferStoreAction.Store,
                preserveDepth ? RenderBufferLoadAction.Load : loadAction,
                preserveDepth ? RenderBufferStoreAction.Store : RenderBufferStoreAction.DontCare);

            if (viewport != null)
                cmd.SetViewport(viewport.Value);

            if (clear)
                cmd.ClearRenderTarget(true, true, Color.clear);

            var sheet = copySheet;
            if (sheet != null)
                cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, sheet.material, 0, 0, sheet.properties);
        }

        public static void BlitFullscreenTriangle(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, PropertySheet propertySheet, int pass, RenderBufferLoadAction loadAction, Rect? viewport = null, bool preserveDepth = false)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            bool clear = loadAction == RenderBufferLoadAction.Clear;
            if (clear)
                loadAction = RenderBufferLoadAction.DontCare;
            if (viewport != null)
                loadAction = RenderBufferLoadAction.Load;

            cmd.SetRenderTargetWithLoadStoreAction(destination, loadAction, RenderBufferStoreAction.Store,
                preserveDepth ? RenderBufferLoadAction.Load : loadAction,
                preserveDepth ? RenderBufferStoreAction.Store : RenderBufferStoreAction.DontCare);

            if (viewport != null)
                cmd.SetViewport(viewport.Value);

            if (clear)
                cmd.ClearRenderTarget(true, true, Color.clear);

            cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, propertySheet.material, 0, pass, propertySheet.properties);
        }

        public static void BlitFullscreenTriangle(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, PropertySheet propertySheet, int pass, bool clear = false, Rect? viewport = null, bool preserveDepth = false)
        {
            BlitFullscreenTriangle(cmd, source, destination, propertySheet, pass, clear ? RenderBufferLoadAction.Clear : RenderBufferLoadAction.DontCare, viewport, preserveDepth);
        }

        public static void BlitFullscreenTriangleFromDoubleWide(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, Material material, int pass, int eye)
        {
            var uvScaleOffset = new Vector4(0.5f, 1f, eye == 0 ? 0f : 0.5f, 0f);
            cmd.SetGlobalVector(ShaderIDs.UVScaleOffset, uvScaleOffset);
            cmd.BuiltinBlit(source, destination, material, pass);
        }

        public static void BlitFullscreenTriangleToDoubleWide(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, PropertySheet propertySheet, int pass, int eye)
        {
            var posScaleOffset = new Vector4(0.5f, 1f, eye == 0 ? -0.5f : 0.5f, 0f);
            propertySheet.EnableKeyword("STEREO_DOUBLEWIDE_TARGET");
            propertySheet.properties.SetVector(ShaderIDs.PosScaleOffset, posScaleOffset);
            cmd.BlitFullscreenTriangle(source, destination, propertySheet, pass, false);
        }

        public static void BlitFullscreenTriangleFromTexArray(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, PropertySheet propertySheet, int pass, bool clear = false, int depthSlice = -1)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            cmd.SetGlobalFloat(ShaderIDs.DepthSlice, depthSlice);
            cmd.SetRenderTargetWithLoadStoreAction(destination, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            if (clear)
                cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, propertySheet.material, 0, pass, propertySheet.properties);
        }

        public static void BlitFullscreenTriangleToTexArray(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, PropertySheet propertySheet, int pass, bool clear = false, int depthSlice = -1)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            cmd.SetGlobalFloat(ShaderIDs.DepthSlice, depthSlice);
            cmd.SetRenderTarget(destination, 0, CubemapFace.Unknown, depthSlice);
            if (clear)
                cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, propertySheet.material, 0, pass, propertySheet.properties);
        }

        public static void BlitFullscreenTriangle(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, RenderTargetIdentifier depth, PropertySheet propertySheet, int pass, bool clear = false, Rect? viewport = null)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            var loadAction = viewport == null ? RenderBufferLoadAction.DontCare : RenderBufferLoadAction.Load;
            if (clear)
            {
                cmd.SetRenderTargetWithLoadStoreAction(destination, loadAction, RenderBufferStoreAction.Store, depth, loadAction, RenderBufferStoreAction.Store);
                cmd.ClearRenderTarget(true, true, Color.clear);
            }
            else
            {
                cmd.SetRenderTargetWithLoadStoreAction(destination, loadAction, RenderBufferStoreAction.Store, depth, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
            }

            if (viewport != null)
                cmd.SetViewport(viewport.Value);

            cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, propertySheet.material, 0, pass, propertySheet.properties);
        }

        public static void BlitFullscreenTriangle(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier[] destinations, RenderTargetIdentifier depth, PropertySheet propertySheet, int pass, bool clear = false, Rect? viewport = null)
        {
            cmd.SetGlobalTexture(ShaderIDs.MainTex, source);
            cmd.SetRenderTarget(destinations, depth);
            if (viewport != null)
                cmd.SetViewport(viewport.Value);
            if (clear)
                cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.DrawMesh(fullscreenTriangle, Matrix4x4.identity, propertySheet.material, 0, pass, propertySheet.properties);
        }

        public static void BuiltinBlit(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination)
        {
            cmd.Blit(source, destination);
        }

        public static void BuiltinBlit(this CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, Material mat, int pass = 0)
        {
            cmd.Blit(source, destination, mat, pass);
        }

        public static void CopyTexture(CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination)
        {
            if (SystemInfo.copyTextureSupport > CopyTextureSupport.None)
                cmd.CopyTexture(source, destination);
            else
                cmd.BlitFullscreenTriangle(source, destination);
        }

        public static bool IsDynamicResolutionEnabled(Camera camera)
        {
            return camera != null && camera.allowDynamicResolution;
        }

        public static bool IsResolvedDepthAvailable(Camera camera)
        {
            return camera != null && camera.actualRenderingPath == RenderingPath.DeferredShading;
        }

        public static void DestroyProfile(PostProcessProfile profile, bool destroyEffects)
        {
            if (profile == null)
                return;

            if (destroyEffects && profile.settings != null)
            {
                for (int i = 0; i < profile.settings.Count; i++)
                    Destroy(profile.settings[i]);
            }

            Destroy(profile);
        }

        public static void DestroyVolume(PostProcessVolume volume, bool destroyProfile, bool destroyGameObject = false)
        {
            if (volume == null)
                return;

            if (destroyProfile)
                DestroyProfile(volume.profileRef, true);

            var gameObject = volume.gameObject;
            Destroy(volume);

            if (destroyGameObject)
                Destroy(gameObject);
        }
    }
}
