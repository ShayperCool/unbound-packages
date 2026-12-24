using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        [UnityTest]
        public IEnumerator VfxSharedIdentityMatrix()
        {
            const int n=64;
            var rt=Target(n,n);
            Graphics.Blit(Texture2D.whiteTexture,rt,Mat("Hidden/Universal Tests/Graph Payload"),1);
            yield return null;
            var image=Read(rt);
            Check("Shared identity",n,n,i=>Rgb(image[i],Color.green),.25f,.5f);
        }

        [UnityTest]
        public IEnumerator SpriteGraphElementInputs()
        {
            const int n=64;
            var rt=Target(n,n);
            var mat=Mat("Hidden/Universal Tests/Graph Payload");
            Graphics.Blit(Texture2D.whiteTexture,rt,mat,0);
            yield return null;
            var image=Read(rt);
            Check("Graph element UV",n,n,i=>Rgb(image[i],i%n<n/2 ? Color.red : Color.green),.25f,.5f);
        }

        [UnityTest]
        public IEnumerator SpriteGraphCombinedColor()
        {
            const int n=64;
            var rt=Target(n,n);
            var mat=Mat("Hidden/Universal Tests/Graph Payload");
            mat.EnableKeyword("URP_GRAPH_SPRITE_COLOR");
            Graphics.Blit(Texture2D.whiteTexture,rt,mat,0);
            yield return null;
            var image=Read(rt);
            Check("Graph combined RGBA",n,n,i=>{
                Color expected=i%n<n/2 ? new Color(0,0,1,.25f) : new Color(1,1,0,.75f);
                return Rgb(image[i],expected)+255*Mathf.Abs(image[i].a-expected.a);
            },.25f,.5f);
        }

        [UnityTest]
        public IEnumerator InstanceMetadataFallbacks()
        {
            const int n=64;
            var mat=Mat("Hidden/Universal Tests/Instance Metadata");
            mat.SetColor("_Tint",Color.blue);
            var target=Target(n,n);
            using var instances=new ComputeBuffer(24,4,ComputeBufferType.Raw);
            instances.SetData(new float[]{0,0,0,0, 1,0,0,1, 1,1,0,1,
                1,0,0, 0,1,0, 0,0,1, 0,0,0});
            using var transforms=new ComputeBuffer(1,16,ComputeBufferType.Constant);
            transforms.SetData(new uint[]{0x80000030u,0x80000030u,0x80000030u,0x80000030u});
            mat.SetConstantBuffer("BuiltinPropertyMetadata",transforms,0,16);
            mat.SetBuffer("unity_DOTSInstanceData",instances);
            Graphics.Blit(Texture2D.whiteTexture,target,mat,0);
            yield return null;
            var image=Read(target);
            Debug.Log($"Metadata left={image[0]} right={image[63]}");
            Check("DOTS defaults",n,n,i=>Rgb(image[i],i%n<32 ? Color.blue : Color.green),.2f,.4f);
            using var metadata=new ComputeBuffer(1,16,ComputeBufferType.Constant);
            metadata.SetData(new uint[]{0x80000010u,0,0,0});
            mat.SetConstantBuffer("UserPropertyMetadata",metadata,0,16);
            Graphics.Blit(Texture2D.whiteTexture,target,mat,0);
            yield return null;
            var overridden=Read(target);
            Debug.Log($"Overrides {overridden[0]} {overridden[63]}");
            Check("DOTS array",n,n,i=>Rgb(overridden[i],i%n<32 ? Color.red : new Color(1,1,0)),.2f,.4f);
        }

        [UnityTest]
        public IEnumerator InstancedLitEmission()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out _);
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor",Color.black);
            mat.SetColor("_EmissionColor",Color.red);
            mat.EnableKeyword("_EMISSION");
            mat.EnableKeyword("DOTS_INSTANCING_ON");
            // Packed affine columns match the 40-unit quad at z = 5.
            using var instances = new ComputeBuffer(32,4,ComputeBufferType.Raw);
            instances.SetData(new float[]{0,0,0,0, 0,1,0,1,
                40,0,0, 0,40,0, 0,0,40, 0,0,5,
                .025f,0,0, 0,.025f,0, 0,0,.025f, 0,0,-.125f});
            using var transforms=new ComputeBuffer(1,16,ComputeBufferType.Constant);
            transforms.SetData(new uint[]{0x80000020u,0x80000050u,0x80000020u,0x80000050u});
            mat.SetConstantBuffer("BuiltinPropertyMetadata",transforms,0,16);
            using var metadata = new ComputeBuffer(3,16,ComputeBufferType.Constant);
            metadata.SetData(new uint[]{0,0,0x80000010u,0, 0,0,0,0, 0,0,0,0});
            mat.SetConstantBuffer("MaterialPropertyMetadata",metadata,0,48);
            mat.SetBuffer("unity_DOTSInstanceData",instances);
            Quad(mat,5);
            cam.Render();
            yield return null;
            var pixels = Read(cam.targetTexture);
            Check("Instanced emission",n,n,i=>Rgb(pixels[i],Color.green),.25f,.5f);
        }

        [UnityTest]
        public IEnumerator HdrSpriteStackWithoutPost()
        {
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            data.lightBlendStyles[0] = new Light2DBlendStyle { blendMode = Light2DBlendStyle.BlendMode.Multiply };
            var cam = SetCamera(data,64,out var asset);
            cam.targetTexture = null;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            cam.orthographic = true;
            cam.orthographicSize = 1;
            cam.transform.position = Vector3.back * 10;
            var receiver = Own(new GameObject("Receiver")).AddComponent<SpriteRenderer>();
            receiver.sprite = Own(Sprite.Create(Pattern(8,8,i=>Color.white),new Rect(0,0,8,8),Vector2.one*.5f,8));
            receiver.transform.localScale = Vector3.one * 100;
            receiver.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            var fill = Own(new GameObject("Global")).AddComponent<Light2D>();
            fill.lightType = Light2D.LightType.Global;
            fill.intensity = 1.5f;
            fill.color = Color.white;
            var light = Own(new GameObject("Local")).AddComponent<Light2D>();
            light.overlapOperation = Light2D.OverlapOperation.Additive;
            light.lightType = Light2D.LightType.Sprite;
            light.lightCookieSprite = receiver.sprite;
            light.transform.localScale = Vector3.one * 100;
            light.intensity = .25f;
            light.color = Color.green;
            cam.Render();
            yield return null;
            var hdr = (RenderTexture)typeof(ScriptableRenderer).GetField("m_IntermediateColorRT",PrivateInstance)
                .GetValue(asset.GetRenderer(0));
            var pixels = Read(hdr);
            Check("HDR sprite additive",hdr.width,hdr.height,i=>Rgb(pixels[i],new Color(1.5f,1.75f,1.5f)),.25f,.5f);
        }

        [Test]
        public void SpriteLightCorners()
        {
            var quad = typeof(Renderer2D).GetMethod("ComputeSpriteLightQuadMatrix",BindingFlags.NonPublic|BindingFlags.Static);
            Assert.IsNotNull(quad);
            var owner = Own(new GameObject("Cookie")).transform;
            owner.position = new Vector3(4,-1,2);
            owner.localScale = new Vector3(2,3,1);
            foreach (var pivot in new[] {new Vector2(.5f,.5f), new Vector2(.125f,.75f)})
            {
                var sprite = Own(Sprite.Create(Pattern(20,12,i=>Color.white),new Rect(0,0,20,12),pivot,4));
                foreach (bool flip in new[] {false,true})
                foreach (var rect in new[] {sprite.textureRect, default(Rect)})
                {
                    var transform = (Matrix4x4)quad.Invoke(null,new object[]{ owner,sprite,rect,flip,!flip });
                    foreach (int corner in new[] {-1,1})
                    {
                        var local = sprite.bounds.center + corner * sprite.bounds.extents;
                        local.z = 0;
                        if (flip) local.x = -local.x;
                        else local.y = -local.y;
                        var actual = transform.MultiplyPoint3x4(new Vector3(corner,corner,0));
                        Assert.Less((owner.TransformPoint(local)-actual).magnitude,1e-5);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator RetainPrimedDepthAcrossFullscreenAndOverlay()
        {
            const int n = 64;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.depthPrimingMode = DepthPrimingMode.Forced;
            var fog = Own(ScriptableObject.CreateInstance<FullScreenPassRendererFeature>());
            fog.passMaterial = Mat("Hidden/Universal Tests/Camera Coverage");
            fog.passIndex = 2;
            fog.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            fog.fetchColorBuffer = true;
            fog.bindDepthStencilAttachment = false;
            data.rendererFeatures.Add(fog);
            var cam = SetCamera(data,n,out var asset);
            var second = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            asset.m_RendererDataList = new ScriptableRendererData[] {data,second};
            cam.allowMSAA = false;
            cam.cullingMask = 1;
            // Only the right half is covered by the depth priming pass.
            // The transparent receiver behind it must remain visible on the left.
            Quad(Mat("Hidden/Universal Tests/Camera Coverage"),3);
            var red = Mat("Universal Render Pipeline/Unlit");
            red.SetColor("_BaseColor",Color.red);
            red.renderQueue = (int)RenderQueue.Transparent;
            var behind = Quad(red,5);
            cam.Render();
            yield return null;
            var hidden = Read(cam.targetTexture);
            var shaded = new Color(0,.5f,.5f);
            Check("Transparent behind fog",n,n,i=>Rgb(hidden[i],i%n<n/2 ? Color.red : shaded),.5f,1);
            behind.gameObject.layer = 1;
            var overlay = Own(new GameObject("Overlay")).AddComponent<Camera>();
            overlay.nearClipPlane = cam.nearClipPlane;
            overlay.farClipPlane = cam.farClipPlane;
            overlay.targetTexture = cam.targetTexture;
            overlay.cullingMask = 2;
            var extra = overlay.GetUniversalAdditionalCameraData();
            extra.renderType = CameraRenderType.Overlay;
            extra.SetRenderer(1);
            cam.GetUniversalAdditionalCameraData().cameraStack.Add(overlay);
            foreach (bool clear in new[] {false,true})
            {
                typeof(UniversalAdditionalCameraData).GetField("m_ClearDepth",PrivateInstance).SetValue(extra,clear);
                cam.Render();
                yield return null;
                var pixels = Read(cam.targetTexture);
                Check("Overlay clear depth="+clear,n,n,i=>Rgb(pixels[i],clear || i%n<n/2 ? Color.red : shaded),.5f,1);
            }
        }

        [UnityTest]
        public IEnumerator TrimmedSpriteLightCoverage()
        {
            const int n = 256;
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            typeof(Renderer2DData).GetField("m_LightRenderTextureScale",PrivateInstance).SetValue(data,1f);
            data.lightBlendStyles[0] = new Light2DBlendStyle { blendMode = Light2DBlendStyle.BlendMode.Multiply };
            var cam = SetCamera(data,n,out _);
            cam.transform.position = Vector3.back*10;
            cam.orthographic = true;
            cam.orthographicSize = 2;
            var receiver = Own(new GameObject("Receiver")).AddComponent<SpriteRenderer>();
            receiver.sprite = Own(Sprite.Create(Pattern(8,8,i=>Color.white),new Rect(0,0,8,8),Vector2.one*0.5f,8));
            receiver.transform.localScale = Vector3.one*6;
            receiver.sharedMaterial = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            var fill = Own(new GameObject("Global")).AddComponent<Light2D>();
            fill.lightType = Light2D.LightType.Global;
            fill.color = Color.white;
            var cookie = Resources.Load<Sprite>("AsymmetricLight");
            Assert.IsNotNull(cookie);
            // The tight mesh may retain an antialiasing fringe. The opaque
            // footprint still has to line up with the authored source pixels.
            Assert.Less(cookie.textureRect.width,80);
            Assert.Greater(cookie.textureRectOffset.x,16);
            var light = Own(new GameObject("Cookie")).AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Sprite;
            light.lightCookieSprite = cookie;
            light.color = Color.green;
            light.lightOrder = 1;
            foreach (bool add in new[]{false,true})
            {
                light.overlapOperation = add ? Light2D.OverlapOperation.Additive : Light2D.OverlapOperation.AlphaBlend;
                fill.intensity = add ? 0 : 1;
                light.intensity = add ? 1 : 0;
                cam.Render();
                yield return null;
                var image = Read(cam.targetTexture);
                Check("Trimmed cookie additive="+add,n,n,i=>{
                    int x=i%n-64,y=i/n-64;
                    bool inside=x>=24 && x<88 && y>=16 && y<112;
                    Color expected=add ? (inside?Color.green:Color.black) : (inside?Color.black:Color.white);
                    return Rgb(image[i],expected);
                },1,2);
            }
        }

        [UnityTest]
        public IEnumerator PrimedOpaqueCoverage()
        {
            const int n=96;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.depthPrimingMode=DepthPrimingMode.Forced;
            var cam=SetCamera(data,n,out var asset);
            asset.msaaSampleCount=1;
            cam.allowMSAA=false;
            cam.orthographic=true;
            cam.orthographicSize=2;
            Quad(Mat("Hidden/Universal Tests/Camera Coverage"),10);
            foreach(var mode in new[]{DepthPrimingMode.Forced,DepthPrimingMode.Forced,DepthPrimingMode.Disabled,DepthPrimingMode.Auto})
            {
                data.depthPrimingMode=mode;
                asset.supportsCameraDepthTexture=mode==DepthPrimingMode.Auto;
                cam.Render();
                yield return null;
                var pixels=Read(cam.targetTexture);
                Debug.Log($"Depth {mode} left={pixels[n/4]} right={pixels[n*3/4]}");
                Check("Opaque "+mode,n,n,i=>Rgb(pixels[i], mode==DepthPrimingMode.Disabled||i%n>=n/2?Color.green:Color.black),0.5f,1);
            }
        }

        [UnityTest]
        public IEnumerator TemporalResolveKeepsStaticDetailRegistered()
        {
            const int n = 80;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            var mat = Mat("Universal Render Pipeline/Unlit");
            var stripes = Own(new Texture2D(n, n, TextureFormat.RGBA32, false, true));
            var samples = new Color[n * n];
            for (int i = 0; i < samples.Length; i++)
            {
                float x = 0.5f + 0.4f * Mathf.Cos(Mathf.PI * (i % n) / 8);
                float y = 0.5f + 0.4f * Mathf.Sin(Mathf.PI * (i / n) / 8);
                samples[i] = new Color(x, y, (x + y) / 2);
            }
            stripes.SetPixels(samples);
            stripes.Apply();
            mat.SetTexture("_BaseMap", stripes);
            mat.SetColor("_BaseColor", Color.white);
            Quad(mat, 4).transform.localScale = Vector3.one * 2.1f;
            foreach (float scale in new[] { 0.8f, 1f })
            {
                asset.renderScale = scale;
                var errors = new float[n * n];
                Color[] previous = null;
                for (int frame = 0; frame <= 24; ++frame)
                {
                    cam.Render();
                    yield return null;
                    if (frame < 8) continue;
                    var pixels = Read(cam.targetTexture);
                    Assert.Greater(Mathf.Abs(pixels[n*40+40].r - pixels[n*40+48].r), 0.4f);
                    if (previous != null)
                        for (int i = 0; i < errors.Length; i++)
                            errors[i] += Rgb(previous[i], pixels[i]) / 16f;
                    previous = pixels;
                }
                Check("Temporal stability " + scale, n, n, i => errors[i], 0.45f, 0.8f);
            }
        }

        [UnityTest]
        public IEnumerator IntermediateColorHasOneAspect()
        {
            const int n=64;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam=SetCamera(data,n,out var asset);
            asset.upscalingFilter=UpscalingFilterSelection.STP;
            var mat=Mat("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor",Color.green);
            Quad(mat,5);
            foreach(float scale in new[]{0.8f,1f})
            {
                asset.renderScale=scale;
                for(int f=0; f<60; ++f) { cam.Render(); yield return null; }
                var pixels=Read(cam.targetTexture);
                Check("Mono temporal "+scale,n,n,i=>Rgb(pixels[i],Color.green),1,3);
                var color=(RenderTexture)typeof(ScriptableRenderer).GetField("m_IntermediateColorRT",PrivateInstance).GetValue(asset.GetRenderer(0));
                Assert.IsNotNull(color);
                Assert.AreEqual(0,color.depth);
                var renderer=asset.GetRenderer(0);
                var noise=(Texture2D)typeof(UniversalRenderer).GetField("m_StpNoise",PrivateInstance).GetValue(renderer);
                Assert.AreEqual(64,noise.width);
                var states=(IDictionary)typeof(UniversalRenderer).GetField("m_StpHistories",PrivateInstance).GetValue(renderer);
                var state=states[cam.GetInstanceID()];
                var views=(Array)state.GetType().GetField("views",PrivateInstance).GetValue(state);
                Assert.AreEqual(1,views.Length);
                var view=views.GetValue(0);
                var value=(Matrix4x4)view.GetType().GetField("currentView").GetValue(view);
                Assert.AreEqual(cam.worldToCameraMatrix,value);
            }
        }

        [UnityTest]
        public IEnumerator OrderedFullscreenColorWithoutPost()
        {
            const int n=64;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            for(int i=0;i<2;i++)
            {
                var feature=Own(ScriptableObject.CreateInstance<FullScreenPassRendererFeature>());
                feature.passMaterial=Mat("Hidden/Universal Tests/Camera Coverage");
                feature.passMaterial.SetColor("_FogTint",i==0 ? Color.green : Color.blue);
                feature.passIndex=2;
                feature.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
                feature.fetchColorBuffer=true;
                data.rendererFeatures.Add(feature);
            }
            var cam=SetCamera(data,n,out var asset);
            cam.backgroundColor=Color.red;
            cam.orthographic=true;
            cam.orthographicSize=1;
            var split=Mat("Universal Render Pipeline/Unlit");
            split.SetColor("_BaseColor",Color.white);
            var halfScreen=Quad(split,5);
            halfScreen.transform.localScale=new Vector3(1,2,1);
            halfScreen.transform.position+=Vector3.right*.5f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            cam.Render();
            yield return null;
            var pixels=Read(cam.targetTexture);
            Check("Fullscreen fog",n,n,i=>Rgb(pixels[i],i%n<n/2
                ? new Color(.25f,.25f,.5f) : new Color(.25f,.5f,.75f)),1,2);
            Assert.IsNotNull(typeof(ScriptableRenderer).GetField("m_IntermediateColorRT",PrivateInstance).GetValue(asset.GetRenderer(0)));
        }

        [UnityTest]
        public IEnumerator ForwardHighlightsRespectMaterialFlags() => Highlights(RenderingMode.Forward);

        [UnityTest]
        public IEnumerator DeferredHighlightsRespectMaterialFlags() => Highlights(RenderingMode.Deferred);

        IEnumerator Highlights(RenderingMode mode)
        {
            const int n=64;
            var sun=Own(new GameObject("Sun")).AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.intensity=1;
            var mat=Mat("Universal Render Pipeline/Lit");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.SetColor("_BaseColor",Color.black);
            mat.SetFloat("_Smoothness",.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",Color.green);
            Quad(mat,5);
            {
                var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
                data.renderingMode=mode;
                var cam=SetCamera(data,n,out var asset);
                mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                cam.Render();
                yield return null;
                Assert.Greater(Read(cam.targetTexture)[n*n/2+n/2].r,.1f);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                cam.Render();
                yield return null;
                var pixels=Read(cam.targetTexture);
                Check("Emission with highlights off "+mode,n,n,i=>Rgb(pixels[i],Color.green),.5f,1);
            }
        }
        sealed class ConstantVisibility : ScriptableRenderPass
        {
            public Texture texture;
            public ConstantVisibility() => renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
            public override void RecordRenderGraph(RenderGraphModule.RenderGraph graph, ContextContainer frame)
            {
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture",texture);
                Shader.SetGlobalVector("_AmbientOcclusionParam",new Vector4(1,0,0,0));
                Shader.EnableKeyword("_SCREEN_SPACE_OCCLUSION");
            }
        }

        [UnityTest]
        public IEnumerator DeferredIndirectVisibility()
        {
            const int n=96;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode=RenderingMode.Deferred;
            var cam=SetCamera(data,n,out var asset);
            var mat=Mat("Universal Render Pipeline/Lit");
            mat.EnableKeyword("_EMISSION");
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetColor("_BaseColor",Color.black);
            mat.SetColor("_EmissionColor",Color.green);
            Quad(mat,5);
            var light=Own(new GameObject("Directional")).AddComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=.001f;
            var pass=new ConstantVisibility { texture=Pattern(n,n,i=>Color.white*((i%n+.5f)/n)) };
            var previous=Shader.GetGlobalTexture("_GBuffer1");
            var oldAO=Shader.GetGlobalTexture("_ScreenSpaceOcclusionTexture");
            var oldParams=Shader.GetGlobalVector("_AmbientOcclusionParam");
            bool oldKeyword=Shader.IsKeywordEnabled("_SCREEN_SPACE_OCCLUSION");
            try
            {
                foreach(float global in new[]{0f,.25f,1f})
                foreach(bool directional in new[]{false,true})
                {
                    light.enabled=directional;
                    Shader.SetGlobalTexture("_GBuffer1",global==0 ? null : Pattern(2,2,i=>Color.white*global));
                    asset.GetRenderer(0).EnqueuePass(pass);
                    cam.Render();
                    yield return null;
                    var image=Read(cam.targetTexture);
                    if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLCore)
                    {
                        // URP deliberately falls back to Forward. AO modulates
                        // indirect lighting there, never the emissive term.
                        Assert.AreEqual(RenderingMode.Forward,((UniversalRenderer)asset.GetRenderer(0)).renderingModeActual);
                        Check("Forward fallback emission",n,n,i=>Rgb(image[i],Color.green),.3f,.7f);
                        continue;
                    }
                    float material=directional ? 1 : global==0 ? .5f : global;
                    Check($"Indirect AO directional={directional} global={global}",n,n,
                        i=>Rgb(image[i],Color.green*Mathf.Min(1,(i%n+.5f)/(n*material))),.3f,.7f);
                }
            }
            finally
            {
                Shader.SetGlobalTexture("_GBuffer1",previous);
                Shader.SetGlobalTexture("_ScreenSpaceOcclusionTexture",oldAO);
                Shader.SetGlobalVector("_AmbientOcclusionParam",oldParams);
                if (!oldKeyword) Shader.DisableKeyword("_SCREEN_SPACE_OCCLUSION");
            }
        }

        [UnityTest]
        public IEnumerator DeferredSpotReflectivity()
        {
            const int n=96;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode=RenderingMode.Deferred;
            var cam=SetCamera(data,n,out var asset);
            cam.orthographic=true;
            // Unit intensity avoids the project-dependent conversion of
            // non-unit light power when linear light intensity is disabled.
            cam.orthographicSize=.75f;
            var mat=Mat("Universal Render Pipeline/Lit");
            var albedo=new Color(.68f,.37f,.15f);
            mat.SetColor("_BaseColor",albedo);
            mat.SetFloat("_Metallic",.5f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            Quad(mat,1);
            var lamp=Own(new GameObject("Spot")).AddComponent<Light>();
            lamp.type=LightType.Spot;
            lamp.range=2;
            lamp.enabled=false;
            cam.Render();
            yield return null;
            var unlit=Read(cam.targetTexture);
            lamp.enabled=true;
            lamp.intensity=1;
            lamp.spotAngle=70;
            lamp.innerSpotAngle=30;
            cam.Render();
            yield return null;
            var g=((UniversalRenderer)asset.GetRenderer(0)).GBufferTexturesForDiagnostics;
            var image=Read(cam.targetTexture);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLCore)
            {
                Assert.AreEqual(RenderingMode.Forward,((UniversalRenderer)asset.GetRenderer(0)).renderingModeActual);
                Assert.IsNull(g[1]);
            }
            else
            {
                var refl=Read(g[1]);
                Check("Metallic reflectivity",n,n,i=>Rgb(refl[i],new Color(.52f,0,0)),.25f,.4f);
            }
            var diffuse=QualitySettings.activeColorSpace==ColorSpace.Linear ? albedo.linear : albedo;
            Check("Spot cone",n,n,i=>{
                float x=(i%n+.5f)*1.5f/n-.75f, y=(i/n+.5f)*1.5f/n-.75f;
                float rr=x*x+y*y+1, cosine=1/Mathf.Sqrt(rr);
                float cone=Mathf.InverseLerp(Mathf.Cos(35*Mathf.Deg2Rad),Mathf.Cos(15*Mathf.Deg2Rad),cosine);
                float falloff=1-rr*rr/(4*4);
                return Rgb(image[i]-unlit[i],diffuse*(.48f*cosine/rr*cone*cone*falloff*falloff));
            },.35f,1.2f);
        }

        [UnityTest]
        public IEnumerator DeferredProbeBoxFade()
        {
            const int n=96;
            var data=Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode=RenderingMode.Deferred;
            var cam=SetCamera(data,n,out var asset);
            typeof(UniversalRenderPipelineAsset).GetField("m_ReflectionProbeBlending",PrivateInstance).SetValue(asset,true);
            cam.orthographic=true;
            cam.orthographicSize=3;
            var mat=Mat("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor",Color.white);
            mat.SetFloat("_Metallic",1);
            mat.SetFloat("_Smoothness",1);
            var receiver=Quad(mat,4);
            receiver.reflectionProbeUsage=ReflectionProbeUsage.BlendProbesAndSkybox;
            var probe=Own(new GameObject("Local")).AddComponent<ReflectionProbe>();
            var cube=Own(new Cubemap(16,TextureFormat.RGBA32,false));
            var red=new Color[256];
            for(int i=0;i<red.Length;i++) red[i]=Color.red;
            for(int i=0;i<6;i++) cube.SetPixels(red,(CubemapFace)i);
            cube.Apply();
            probe.mode=ReflectionProbeMode.Custom;
            probe.customBakedTexture=cube;
            probe.transform.position=Vector3.forward*4;
            probe.size=new Vector3(4,10,10);
            probe.blendDistance=1;
            yield return null;
            cam.Render();
            yield return null;
            var image=Read(cam.targetTexture);
            Debug.Log($"Box {image[0]} {image[20]} {image[24]} {image[45]} {image[95]}");
            Check("Probe box fade",n,n,i=>{
                float x=(i%n+.5f)*6/n-3;
                return Rgb(image[i],Color.red*Mathf.Clamp01(2-Mathf.Abs(x)));
            },.5f,1);

            var other=Own(new GameObject("Second")).AddComponent<ReflectionProbe>();
            var blue=Own(new Cubemap(16,TextureFormat.RGBA32,false));
            var face=new Color[256];
            for(int i=0;i<face.Length;i++) face[i]=Color.blue;
            for(int i=0;i<6;i++) blue.SetPixels(face,(CubemapFace)i);
            blue.Apply();
            other.mode=ReflectionProbeMode.Custom;
            other.customBakedTexture=blue;
            other.transform.position=probe.transform.position;
            other.blendDistance=1;
            probe.importance=1;
            foreach(int priority in new[]{0,1,-1})
            foreach(int width in new[]{4,8})
            {
                other.importance=1+priority;
                other.size=new Vector3(width,10,10);
                yield return null;
                cam.Render();
                yield return null;
                var blended=Read(cam.targetTexture);
                Check($"Probe overlap {priority} {width}",n,n,i=>{
                    float x=Mathf.Abs((i%n+.5f)*6/n-3);
                    float r=Mathf.Clamp01(2-x), b=Mathf.Clamp01(width*.5f-x);
                    if(priority>0) r=Mathf.Min(r,1-b);
                    else if(priority<0 || width>4) b=Mathf.Min(b,1-r);
                    return Rgb(blended[i],new Color(r,0,b)/Mathf.Max(1,r+b));
                },.5f,1);
            }
        }

        [UnityTest]
        public IEnumerator ImplicitTextureGradients()
        {
            const int n=100;
            var cam=SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            cam.orthographic=true;
            asset.upscalingFilter=UpscalingFilterSelection.Linear;
            var tex=Own(new Texture2D(256,256,TextureFormat.RGBA32,true,true));
            tex.filterMode=FilterMode.Point;
            for(int level=0;level<tex.mipmapCount;level++)
            {
                int side=256>>level;
                var mip=new Color[side*side];
                for(int i=0;i<mip.Length;i++) mip[i]=level==0 ? Color.green : level==1 ? Color.red : Color.blue;
                tex.SetPixels(mip,level);
            }
            tex.Apply(false);
            var mat=Mat("Hidden/Universal Tests/Implicit");
            mat.SetTexture("_BaseMap",tex);
            Quad(mat,5);
            foreach(float scale in new[]{1f,.8f,.5f})
            foreach(int width in new[]{125,160})
            {
                // Straddle the nearest-mip boundary. A second bias would
                // incorrectly select level zero for the larger footprint.
                cam.orthographicSize=20*width/256f;
                asset.renderScale=scale;
                cam.Render();
                yield return null;
                var image=Read(cam.targetTexture);
                Check($"Implicit texture {scale} {width}",n,n,
                    i=>Rgb(image[i],width==125 ? Color.green : Color.red),.5f,1);
            }
        }

        [UnityTest]
        public IEnumerator LinearUpscaleCutout()
        {
            const int n=100;
            var cam=SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            cam.orthographic=true;
            // 1.25 texels/output pixel. Without the bias this becomes
            // 1.5625 at 80% scale, crossing the nearest-mip boundary.
            cam.orthographicSize=20*125f/256;
            cam.backgroundColor=Color.red;
            asset.renderScale=.8f;
            asset.upscalingFilter=UpscalingFilterSelection.Linear;
            var tex=Own(new Texture2D(256,256,TextureFormat.RGBA32,true,true));
            tex.filterMode=FilterMode.Point;
            for(int l=0;l<tex.mipmapCount;l++)
            {
                int side=Mathf.Max(1,256>>l);
                var pixels=new Color[side*side];
                for(int i=0;i<pixels.Length;i++) pixels[i]=l==0 ? Color.green : Color.clear;
                tex.SetPixels(pixels,l);
            }
            tex.Apply(false);
            var mat=Mat("Universal Render Pipeline/Unlit");
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cutoff",.5f);
            mat.SetTexture("_BaseMap",tex);
            mat.SetColor("_BaseColor",Color.white);
            Quad(mat,5);
            cam.Render();
            yield return null;
            var image=Read(cam.targetTexture);
            Check("Linear cutout",n,n,i=>Rgb(image[i],Color.green),.5f,1);
        }
    }
}
