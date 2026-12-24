using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.VFX;
using UnityEditor.VFX.Block;
using UnityEditor.VFX.Operator;
using UnityEngine;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace UnityEditor.VFX.Tests
{
    [TestFixture]
    public class VFXGraphCompilerRegressionTests
    {
        private readonly List<Object> m_Created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) m_Created.Add(obj);
            return obj;
        }

        private static void SetField(object target, string name, object value)
        {
            var f = VFXSlotHelpers.FindField(target.GetType(), name);
            Assert.IsNotNull(f, $"Expected field '{name}' on {target.GetType().FullName}");
            f.SetValue(target, value);
        }

        private VFXSlot CreateSlot<TSlot>(string propName, object value, VFXModel owner, VFXSpace space = VFXSpace.None, int direction = 0)
            where TSlot : VFXSlot
        {
            var slot = Track(ScriptableObject.CreateInstance<TSlot>());
            SetField(slot, "m_MasterSlot", slot);
            SetField(slot, "m_Direction", direction);

            var propField = VFXSlotHelpers.FindField(slot.GetType(), "m_Property");
            object prop = propField.GetValue(slot) ?? Activator.CreateInstance(propField.FieldType);
            SetField(prop, "name", propName);
            if (value != null)
            {
                var stField = VFXSlotHelpers.FindField(prop.GetType(), "m_serializedType");
                if (stField != null)
                {
                    object st = stField.GetValue(prop) ?? Activator.CreateInstance(stField.FieldType);
                    SetField(st, "m_SerializableType", value.GetType().AssemblyQualifiedName);
                    stField.SetValue(prop, st);
                }
            }
            propField.SetValue(slot, prop);

            var mdField = VFXSlotHelpers.FindField(slot.GetType(), "m_MasterData");
            object md = mdField.GetValue(slot) ?? Activator.CreateInstance(mdField.FieldType);
            SetField(md, "m_Owner", owner);
            SetField(md, "m_Space", space);
            if (value != null)
            {
                var mvField = VFXSlotHelpers.FindField(md.GetType(), "m_Value");
                object mv = mvField.GetValue(md) ?? Activator.CreateInstance(mvField.FieldType);
                var mTypeField = VFXSlotHelpers.FindField(mv.GetType(), "m_Type");
                if (mTypeField != null)
                {
                    object mTypeObj = mTypeField.GetValue(mv) ?? Activator.CreateInstance(mTypeField.FieldType);
                    SetField(mTypeObj, "m_SerializableType", value.GetType().AssemblyQualifiedName);
                    mTypeField.SetValue(mv, mTypeObj);
                }
                string serialized;
                if (value is float fv)
                    serialized = fv.ToString("R", CultureInfo.InvariantCulture);
                else if (value is int iv)
                    serialized = iv.ToString(CultureInfo.InvariantCulture);
                else if (value is uint uv)
                    serialized = uv.ToString(CultureInfo.InvariantCulture);
                else if (value is bool bv)
                    serialized = bv ? "True" : "False";
                else if (value is string sv)
                    serialized = sv;
                else if (value is Enum)
                    serialized = Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                else
                    serialized = JsonUtility.ToJson(value);
                SetField(mv, "m_SerializableObject", serialized);
                mvField.SetValue(md, mv);
            }
            mdField.SetValue(slot, md);
            return slot;
        }

        private static void LinkSlots(VFXSlot inputSlot, VFXSlot outputSlot)
        {
            SetField(inputSlot, "m_LinkedSlots", new List<VFXSlot> { outputSlot });
            SetField(outputSlot, "m_LinkedSlots", new List<VFXSlot> { inputSlot });
        }

        private VFXShaderCodeGen.SystemCompileInfo CreateMinimalSysInfo(VFXBasicInitialize init, VFXBasicUpdate upd = null, bool worldSpace = false)
        {
            var sys = new VFXShaderCodeGen.SystemCompileInfo
            {
                Capacity = 64u,
                HasKill = true,
                WorldSpace = worldSpace,
                EulerIntegration = true,
                Initialize = init,
                Update = upd,
                DeltaTimeGraphWordOffset = 4,
                TotalTimeGraphWordOffset = 5,
            };
            var l2w = VFXSlotHelpers.FindField(typeof(VFXShaderCodeGen.SystemCompileInfo), "LocalToWorldGraphWordOffset");
            var w2l = VFXSlotHelpers.FindField(typeof(VFXShaderCodeGen.SystemCompileInfo), "WorldToLocalGraphWordOffset");
            if (l2w != null) l2w.SetValue(sys, 8);
            if (w2l != null) w2l.SetValue(sys, 24);
            return sys;
        }

        [Test]
        public void DisabledActivationSlot_SuppressesBlockEmission_WithActiveControl()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());

            var inactiveBlock = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(inactiveBlock, "attribute", "size");
            SetField(inactiveBlock, "m_Disabled", false);
            var inactiveVal = CreateSlot<VFXSlotFloat>("_Size", 9.25f, inactiveBlock);
            var inactiveAct = CreateSlot<VFXSlotBool>("_vfx_enabled", false, inactiveBlock);
            SetField(inactiveBlock, "m_InputSlots", new List<VFXSlot> { inactiveVal });
            SetField(inactiveBlock, "m_ActivationSlot", inactiveAct);

            var activeBlock = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(activeBlock, "attribute", "lifetime");
            SetField(activeBlock, "m_Disabled", false);
            var activeVal = CreateSlot<VFXSlotFloat>("_Lifetime", 3.5f, activeBlock);
            var activeAct = CreateSlot<VFXSlotBool>("_vfx_enabled", true, activeBlock);
            SetField(activeBlock, "m_InputSlots", new List<VFXSlot> { activeVal });
            SetField(activeBlock, "m_ActivationSlot", activeAct);

            SetField(init, "m_Children", new List<VFXModel> { inactiveBlock, activeBlock });

            string hlsl = VFXShaderCodeGen.GenerateInitializeCompute(CreateMinimalSysInfo(init));
            Assert.IsFalse(hlsl.Contains("9.25"), "Block with m_ActivationSlot=false must NOT be emitted into Init compute shader.");
            Assert.IsTrue(hlsl.Contains("a.lifetime = 3.5"), "Active control block with m_ActivationSlot=true MUST be emitted.");
        }

        [Test]
        public void PositionShape_BoxAndArcCircle_EmitGeometryAndAddComposition()
        {
            // Box shape with compositionPosition = Add
            var initBox = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var boxBlock = Track(ScriptableObject.CreateInstance<PositionShape>());
            SetField(boxBlock, "shape", PositionShapeBase.Type.Box);
            SetField(boxBlock, "positionMode", PositionBase.PositionMode.Volume);
            SetField(boxBlock, "compositionPosition", AttributeCompositionMode.Add);
            var boxSlot = CreateSlot<VFXSlotOrientedBox>("Box", new OrientedBox
            {
                center = new Vector3(1f, 2f, 3f),
                angles = new Vector3(0f, 45f, 0f),
                size = new Vector3(4f, 5f, 6f),
            }, boxBlock, VFXSpace.Local);
            SetField(boxBlock, "m_InputSlots", new List<VFXSlot> { boxSlot });
            SetField(initBox, "m_Children", new List<VFXModel> { boxBlock });

            string boxHlsl = VFXShaderCodeGen.GenerateInitializeCompute(CreateMinimalSysInfo(initBox));
            Assert.IsTrue(boxHlsl.Contains("psSize"), "PositionShape(Box) must emit OrientedBox volume sampling (psSize).");
            Assert.IsTrue(boxHlsl.Contains("VFXRotateEulerDeg"), "PositionShape(Box) must apply box orientation angles.");
            Assert.IsTrue(boxHlsl.Contains("a.position +="), "PositionShape with compositionPosition=Add must emit '+='.");

            // ArcCircle shape (2D XY plane z=0, NOT 3D sphere acos/phi)
            var initCircle = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var circleBlock = Track(ScriptableObject.CreateInstance<PositionShape>());
            SetField(circleBlock, "shape", PositionShapeBase.Type.Circle);
            SetField(circleBlock, "positionMode", PositionBase.PositionMode.Volume);
            SetField(circleBlock, "compositionPosition", AttributeCompositionMode.Overwrite);
            var circleSlot = CreateSlot<VFXSlot>("ArcCircle", new TArcCircle
            {
                circle = new TCircle
                {
                    transform = new Transform { position = Vector3.zero, angles = Vector3.zero, scale = Vector3.one },
                    radius = 2.5f,
                },
                arc = 3.14f,
            }, circleBlock, VFXSpace.Local);
            SetField(circleBlock, "m_InputSlots", new List<VFXSlot> { circleSlot });
            SetField(initCircle, "m_Children", new List<VFXModel> { circleBlock });

            string circleHlsl = VFXShaderCodeGen.GenerateInitializeCompute(CreateMinimalSysInfo(initCircle));
            Assert.IsTrue(circleHlsl.Contains("cos(psTheta) * psRad, sin(psTheta) * psRad, 0.0f"),
                "PositionShape(ArcCircle) must sample 2D XY circle with z=0.0f.");
            Assert.IsFalse(circleHlsl.Contains("acos("), "PositionShape(ArcCircle) must not fall back to 3D sphere sampling.");
        }

        [Test]
        public void TileWarp_EmitsPeriodicWrappingInUpdate()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var upd = Track(ScriptableObject.CreateInstance<VFXBasicUpdate>());
            var tw = Track(ScriptableObject.CreateInstance<TileWarp>());
            var boxSlot = CreateSlot<VFXSlot>("Box", new AABox { center = new Vector3(1f, 2f, 0f), size = new Vector3(10f, 8f, 4f) }, tw, VFXSpace.Local);
            SetField(tw, "m_InputSlots", new List<VFXSlot> { boxSlot });
            SetField(upd, "m_Children", new List<VFXModel> { tw });

            string updHlsl = VFXShaderCodeGen.GenerateUpdateCompute(CreateMinimalSysInfo(init, upd));
            Assert.IsTrue(updHlsl.Contains("twSize") && updHlsl.Contains("frac("),
                "TileWarp block must emit periodic modulo wrapping in Update compute shader.");
        }

        [Test]
        public void OperatorConstantEvaluation_VectorScalarBroadcast_AndNoReverseOutputLink()
        {
            var mul = Track(ScriptableObject.CreateInstance<Multiply>());
            var inA = CreateSlot<VFXSlotFloat3>("a", new Vector3(1f, 2f, 3f), mul, VFXSpace.None, 0);
            var inB = CreateSlot<VFXSlotFloat>("b", 2.5f, mul, VFXSpace.None, 0);
            var outSlot = CreateSlot<VFXSlotFloat3>("o", Vector3.zero, mul, VFXSpace.None, 1);
            SetField(mul, "m_InputSlots", new List<VFXSlot> { inA, inB });
            SetField(mul, "m_OutputSlots", new List<VFXSlot> { outSlot });

            var consumerBlock = Track(ScriptableObject.CreateInstance<SetAttribute>());
            var consumerIn = CreateSlot<VFXSlotFloat3>("_Pos", new Vector3(99f, 99f, 99f), consumerBlock, VFXSpace.None, 0);
            LinkSlots(consumerIn, outSlot);

            object resolved = VFXSlotHelpers.ResolveValue(consumerIn);
            Assert.IsInstanceOf<Vector3>(resolved, "Multiply(Vector3, float) must preserve Vector3 type instead of collapsing to scalar.");
            var vec = (Vector3)resolved;
            Assert.AreEqual(2.5f, vec.x, 1e-4f);
            Assert.AreEqual(5.0f, vec.y, 1e-4f);
            Assert.AreEqual(7.5f, vec.z, 1e-4f);

            // Output slot with reverse link to consumer MUST NOT return the consumer's default value (99,99,99)
            object outResolved = VFXSlotHelpers.ResolveValue(outSlot);
            Assert.IsInstanceOf<Vector3>(outResolved);
            Assert.AreNotEqual(99f, ((Vector3)outResolved).x, "ResolveValue on an output slot must never follow bidirectional m_LinkedSlots backwards to consumer default.");
        }

        [Test]
        public void VariadicChannels_AngularVelocity_OrientFixedAxis_AndFlipBook_CompileCorrectly()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var upd = Track(ScriptableObject.CreateInstance<VFXBasicUpdate>());
            var output = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());

            var scaleY = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(scaleY, "attribute", "scale");
            SetField(scaleY, "channels", VariadicChannelOptions.Y);
            var scaleVal = CreateSlot<VFXSlotFloat>("_Scale", 2.25f, scaleY);
            SetField(scaleY, "m_InputSlots", new List<VFXSlot> { scaleVal });

            var angVel = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(angVel, "attribute", "angularVelocity");
            var angVal = CreateSlot<VFXSlotFloat3>("_AngularVelocity", new Vector3(0f, 0f, 90f), angVel);
            SetField(angVel, "m_InputSlots", new List<VFXSlot> { angVal });

            SetField(init, "m_Children", new List<VFXModel> { scaleY, angVel });

            var orient = Track(ScriptableObject.CreateInstance<Orient>());
            SetField(orient, "mode", Orient.Mode.FixedAxis);
            SetField(orient, "axes", Orient.AxesPair.ZY);
            var axisZSlot = CreateSlot<VFXSlotFloat3>("AxisZ", new Vector3(0f, 0f, 1f), orient, VFXSpace.Local);
            var axisYSlot = CreateSlot<VFXSlotFloat3>("AxisY", new Vector3(0f, 1f, 0f), orient, VFXSpace.Local);
            SetField(orient, "m_InputSlots", new List<VFXSlot> { axisZSlot, axisYSlot });
            SetField(output, "m_Children", new List<VFXModel> { orient });
            SetField(output, "uvMode", VFXAbstractParticleOutput.UVMode.Flipbook);
            var fbSlot = CreateSlot<VFXSlotFlipBook>("flipBookSize", new FlipBook { x = 2, y = 4 }, output);
            SetField(output, "m_InputSlots", new List<VFXSlot> { fbSlot });

            var sys = CreateMinimalSysInfo(init, upd);
            string initHlsl = VFXShaderCodeGen.GenerateInitializeCompute(sys);
            string updHlsl = VFXShaderCodeGen.GenerateUpdateCompute(sys);
            string outHlsl = VFXShaderCodeGen.GenerateOutputShader(
                "Hidden/VFX/RegressionTest/Output",
                sys,
                output,
                VFXTaskType.ParticleQuadOutput,
                false,
                false,
                null,
                VFXAbstractRenderedOutput.BlendMode.Alpha,
                false,
                out _,
                out _,
                out _,
                out _,
                out _,
                out _);

            Assert.IsTrue(initHlsl.Contains("a.scale.y = 2.25"), "VariadicChannelOptions.Y must write only a.scale.y.");
            Assert.IsTrue(initHlsl.Contains("a.angularVelocity = float3(0.0f, 0.0f, 90.0f)"), "angularVelocity attribute must be written in Init.");
            Assert.IsTrue(updHlsl.Contains("a.angle += a.angularVelocity * deltaTime;"), "Update compute shader must integrate angularVelocity into angle.");
            Assert.IsTrue(outHlsl.Contains("VFXGetFlipbookUV("), "Output with UVMode.Flipbook must emit VFXGetFlipbookUV.");
            Assert.IsTrue(outHlsl.Contains("float3 rawZ =") && outHlsl.Contains("float3 axisZ = length(rawZ)"),
                "Orient(FixedAxis, AxesPair.ZY) must keep AxisZ as immutable primary axis.");

            // Orient AxesPair.YX: AxisY must be immutable primary axis (axisY from rawY, axisX = cross(axisY, axisZ))
            var outputYX = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());
            var orientYX = Track(ScriptableObject.CreateInstance<Orient>());
            SetField(orientYX, "mode", Orient.Mode.Advanced);
            SetField(orientYX, "axes", Orient.AxesPair.YX);
            var yxAxisX = CreateSlot<VFXSlotFloat3>("AxisX", new Vector3(1f, 0.25f, 0f), orientYX, VFXSpace.Local);
            var yxAxisY = CreateSlot<VFXSlotFloat3>("AxisY", new Vector3(0f, 1f, 0f), orientYX, VFXSpace.Local);
            SetField(orientYX, "m_InputSlots", new List<VFXSlot> { yxAxisX, yxAxisY });
            SetField(outputYX, "m_Children", new List<VFXModel> { orientYX });
            string outYXHlsl = VFXShaderCodeGen.GenerateOutputShader(
                "Hidden/VFX/RegressionTest/OrientYX",
                sys,
                outputYX,
                VFXTaskType.ParticleQuadOutput,
                false,
                false,
                null,
                VFXAbstractRenderedOutput.BlendMode.Alpha,
                false,
                out _, out _, out _, out _, out _, out _);
            Assert.IsTrue(outYXHlsl.Contains("float3 axisY = length(rawY)") && outYXHlsl.Contains("float3 axisX = cross(axisY, axisZ);"),
                "Orient(Advanced, AxesPair.YX) must keep AxisY as immutable primary axis and orthogonalize AxisX.");

            // Orient Up-slot camera-facing spin around fixed Up axis (both FixedAxis and Advanced modes)
            foreach (var upMode in new[] { Orient.Mode.FixedAxis, Orient.Mode.Advanced })
            {
                var outputUp = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());
                var orientUp = Track(ScriptableObject.CreateInstance<Orient>());
                SetField(orientUp, "mode", upMode);
                var upSlot = CreateSlot<VFXSlotFloat3>("Up", new Vector3(0f, 1f, 0f), orientUp, VFXSpace.Local);
                SetField(orientUp, "m_InputSlots", new List<VFXSlot> { upSlot });
                SetField(outputUp, "m_Children", new List<VFXModel> { orientUp });
                string outUpHlsl = VFXShaderCodeGen.GenerateOutputShader(
                    "Hidden/VFX/RegressionTest/OrientUp",
                    sys,
                    outputUp,
                    VFXTaskType.ParticleQuadOutput,
                    false,
                    false,
                    null,
                    VFXAbstractRenderedOutput.BlendMode.Alpha,
                    false,
                    out _, out _, out _, out _, out _, out _);
                Assert.IsTrue(outUpHlsl.Contains("float3 rawUp =") && outUpHlsl.Contains("cross(camDir, axisY)"),
                    $"Orient({upMode}) with Up slot must emit camera-facing spin around Up.");
            }
        }

        [Test]
        public void SlotSpaceMismatch_LocalSlotInWorldSystem_EmitsGraphTransform_WithMatchingSpaceControl()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var setPos = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(setPos, "attribute", "position");
            var posSlot = CreateSlot<VFXSlotPosition>("Position", new Position { position = new Vector3(1f, 2f, 3f) }, setPos, VFXSpace.Local);
            SetField(setPos, "m_InputSlots", new List<VFXSlot> { posSlot });
            SetField(init, "m_Children", new List<VFXModel> { setPos });

            // Mismatch: WorldSpace system + Local slot => must emit VFXTransformPosFromGraph
            string worldHlsl = VFXShaderCodeGen.GenerateInitializeCompute(CreateMinimalSysInfo(init, worldSpace: true));
            Assert.IsTrue(worldHlsl.Contains("VFXTransformPosFromGraph("),
                "Local-space Position slot inside WorldSpace system MUST transform via VFXTransformPosFromGraph.");

            // Control: LocalSpace system + Local slot => no-op (must NOT invoke VFXTransformPosFromGraph in CSMain)
            string localHlsl = VFXShaderCodeGen.GenerateInitializeCompute(CreateMinimalSysInfo(init, worldSpace: false));
            int csMain = localHlsl.IndexOf("void CSMain", StringComparison.Ordinal);
            Assert.Greater(csMain, 0);
            Assert.IsFalse(localHlsl.Substring(csMain).Contains("VFXTransformPosFromGraph("),
                "Matching Local-space Position slot inside LocalSpace system must NOT emit redundant VFXTransformPosFromGraph.");
        }

        [Test]
        public void ShaderGraphVector4ZeroAlpha_FixtureCompilesZeroAlphaMaterial_WithOpaqueControl()
        {
            var zeroAsset = Resources.Load<VisualEffectAsset>("VfxRegression/ZeroAlphaShaderGraphRegression");
            Assert.IsNotNull(zeroAsset, "Failed to load Resources/VfxRegression/ZeroAlphaShaderGraphRegression");
            string zeroPath = AssetDatabase.GetAssetPath(zeroAsset);
            Assert.IsFalse(string.IsNullOrEmpty(zeroPath));

            var sgAsset = AssetDatabase.LoadAssetAtPath<UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset>(
                "Packages/com.unbound.visualeffectgraph/Tests/Runtime/Resources/VfxRegression/ZeroAlphaVector4.shadergraph");
            if (sgAsset == null)
            {
                sgAsset = AssetDatabase.LoadAssetAtPath<UnityEditor.ShaderGraph.Internal.ShaderGraphVfxAsset>(
                    "Packages/com.unity.visualeffectgraph/Tests/Runtime/Resources/VfxRegression/ZeroAlphaVector4.shadergraph");
            }
            Assert.IsNotNull(sgAsset, "Failed to load ZeroAlphaVector4.shadergraph ShaderGraphVfxAsset sub-asset.");

            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var output = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());
            var tintSlot = CreateSlot<VFXSlotFloat4>("_TintRGBA", new Vector4(1f, 1f, 1f, 0f), output);
            SetField(output, "m_InputSlots", new List<VFXSlot> { tintSlot });

            string outHlsl = VFXShaderCodeGen.GenerateOutputShader(
                "Hidden/VFX/RegressionTest/SGZeroAlpha",
                CreateMinimalSysInfo(init),
                output,
                VFXTaskType.ParticleQuadOutput,
                false,
                false,
                sgAsset,
                VFXAbstractRenderedOutput.BlendMode.Alpha,
                false,
                out _,
                out _,
                out _,
                out _,
                out var extraVectors,
                out _);

            Assert.IsNotNull(extraVectors, "ShaderGraph Vector4ShaderProperty _TintRGBA must be bound to output material vectors.");
            bool foundZeroTint = false;
            foreach (var (name, val) in extraVectors)
            {
                if (name == "_TintRGBA" && Mathf.Abs(val.w) < 1e-4f)
                    foundZeroTint = true;
            }
            Assert.IsTrue(foundZeroTint, "ShaderGraph Vector4ShaderProperty _TintRGBA must carry w=0.");
            Assert.IsTrue(outHlsl.Contains("(_BaseColor * _TintRGBA)"),
                "Output shader MUST multiply vertex color/alpha by ShaderGraph Vector4ShaderProperty _TintRGBA feeding SurfaceDescription.BaseColor/Alpha.");

            var ctrlAsset = Resources.Load<VisualEffectAsset>("VfxRegression/ActiveGreenBurstControl");
            Assert.IsNotNull(ctrlAsset, "Failed to load Resources/VfxRegression/ActiveGreenBurstControl");
            Material ctrlMat = null;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(ctrlAsset)))
            {
                if (sub is Material m) { ctrlMat = m; break; }
            }
            Assert.IsNotNull(ctrlMat);
            Assert.Greater(ctrlMat.GetColor("_BaseColor").a, 0.9f,
                "Positive control ActiveGreenBurstControl must keep _BaseColor.a > 0.9.");
        }

        [Test]
        public void BaseColorZeroAlpha_PreservedAndJsonNullField_ReturnsNull()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var outputZero = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());
            var colZeroSlot = CreateSlot<VFXSlotColor>("_BaseColor", new Color(0.25f, 0.5f, 0.75f, 0.0f), outputZero);
            SetField(outputZero, "m_InputSlots", new List<VFXSlot> { colZeroSlot });

            string hlslZero = VFXShaderCodeGen.GenerateOutputShader(
                "Hidden/VFX/RegressionTest/BaseColorZeroAlpha",
                CreateMinimalSysInfo(init),
                outputZero,
                VFXTaskType.ParticleQuadOutput,
                false, false, null,
                VFXAbstractRenderedOutput.BlendMode.Alpha,
                false,
                out _, out Color baseColZero, out _, out _, out _, out _);

            Assert.AreEqual(0.0f, baseColZero.a, 1e-5f, "4-component _BaseColor with alpha=0 must not be clamped to 1.");
            Assert.IsTrue(hlslZero.Contains("_BaseColor (\"Base Color\", Color) = (0.25, 0.5, 0.75, 0.0)"),
                "Generated shader Properties must preserve _BaseColor alpha=0.");

            // Control: 3-component RGB slot still defaults alpha to 1
            var outputRgb = Track(ScriptableObject.CreateInstance<VFXPlanarPrimitiveOutput>());
            var colRgbSlot = CreateSlot<VFXSlotFloat3>("_BaseColor", new Vector3(0.25f, 0.5f, 0.75f), outputRgb);
            SetField(outputRgb, "m_InputSlots", new List<VFXSlot> { colRgbSlot });
            VFXShaderCodeGen.GenerateOutputShader(
                "Hidden/VFX/RegressionTest/BaseColorRgb",
                CreateMinimalSysInfo(init),
                outputRgb,
                VFXTaskType.ParticleQuadOutput,
                false, false, null,
                VFXAbstractRenderedOutput.BlendMode.Alpha,
                false,
                out _, out Color baseColRgb, out _, out _, out _, out _);
            Assert.AreEqual(1.0f, baseColRgb.a, 1e-5f, "3-component _BaseColor control must default alpha to 1.");

            // ExtractJsonStringField must return null on JSON null value rather than leaking the next key name
            var extractMethod = typeof(VFXShaderCodeGen).GetMethod("ExtractJsonStringField", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(extractMethod, "Expected VFXShaderCodeGen.ExtractJsonStringField helper.");
            string json = "{\"m_OverrideReferenceName\": null, \"m_DefaultReferenceName\": \"_MyTint\"}";
            string ov = (string)extractMethod.Invoke(null, new object[] { json, "\"m_OverrideReferenceName\"", 0 });
            string def = (string)extractMethod.Invoke(null, new object[] { json, "\"m_DefaultReferenceName\"", 0 });
            Assert.IsNull(ov, "ExtractJsonStringField must return null when JSON field value is null.");
            Assert.AreEqual("_MyTint", def, "ExtractJsonStringField must read string field following null field.");
        }

        [Test]
        public void DynamicActivation_Int32UsesFullWord_BooleanMasksLowByte()
        {
            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());

            var intBlock = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(intBlock, "attribute", "size");
            var intVal = CreateSlot<VFXSlotFloat>("_Size", 1.5f, intBlock);
            var intAct = CreateSlot<VFXSlotInt>("_vfx_enabled", 256, intBlock);
            SetField(intBlock, "m_InputSlots", new List<VFXSlot> { intVal });
            SetField(intBlock, "m_ActivationSlot", intAct);

            var boolBlock = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(boolBlock, "attribute", "lifetime");
            var boolVal = CreateSlot<VFXSlotFloat>("_Lifetime", 2.5f, boolBlock);
            var boolAct = CreateSlot<VFXSlotBool>("_vfx_enabled", true, boolBlock);
            SetField(boolBlock, "m_InputSlots", new List<VFXSlot> { boolVal });
            SetField(boolBlock, "m_ActivationSlot", boolAct);

            // Make both activation slots appear linked so IsBlockEnabled treats them as dynamic
            var dummyOutA = CreateSlot<VFXSlotInt>("o", 256, intBlock, VFXSpace.None, 1);
            var dummyOutB = CreateSlot<VFXSlotBool>("o", true, boolBlock, VFXSpace.None, 1);
            LinkSlots(intAct, dummyOutA);
            LinkSlots(boolAct, dummyOutB);

            SetField(init, "m_Children", new List<VFXModel> { intBlock, boolBlock });
            var sys = CreateMinimalSysInfo(init);
            sys.SlotGraphBindings[intAct] = (10, VFXValueType.Int32);
            sys.SlotGraphBindings[boolAct] = (11, VFXValueType.Boolean);

            string hlsl = VFXShaderCodeGen.GenerateInitializeCompute(sys);
            Assert.IsTrue(hlsl.Contains("if ((graphValuesBuffer.Load(40u) != 0u))"),
                "Int32 dynamic activation must test full 32-bit word (e.g. 256 != 0) without '& 0xFFu' truncation.");
            Assert.IsTrue(hlsl.Contains("if (((graphValuesBuffer.Load(44u) & 0xFFu) != 0u))"),
                "Boolean dynamic activation must mask '& 0xFFu'.");
        }

        [Test]
        public void OperatorConstantEvaluation_LengthCycleSafe_DoesNotStackOverflow()
        {
            // Cyclic Length operator must terminate cleanly without StackOverflowException
            var lenOp = Track(ScriptableObject.CreateInstance<Length>());
            var lenIn = CreateSlot<VFXSlotFloat3>("x", new Vector3(3f, 4f, 0f), lenOp, VFXSpace.None, 0);
            var lenOut = CreateSlot<VFXSlotFloat>("l", 0f, lenOp, VFXSpace.None, 1);
            SetField(lenOp, "m_InputSlots", new List<VFXSlot> { lenIn });
            SetField(lenOp, "m_OutputSlots", new List<VFXSlot> { lenOut });
            LinkSlots(lenIn, lenOut);
            var lenConsumer = Track(ScriptableObject.CreateInstance<SetAttribute>());
            var lenConsumerIn = CreateSlot<VFXSlotFloat>("_Size", 0f, lenConsumer, VFXSpace.None, 0);
            SetField(lenConsumerIn, "m_LinkedSlots", new List<VFXSlot> { lenOut });
            Assert.DoesNotThrow(() => VFXSlotHelpers.ResolveValue(lenConsumerIn),
                "Cyclic Length operator must terminate via recursion depth guard without StackOverflowException.");
        }

        [Test]
        public void OperatorConstantEvaluation_VariadicAdd_NoLaneLeak()
        {
            var lenConsumer = Track(ScriptableObject.CreateInstance<SetAttribute>());
            // Variadic 3-input Add(Vector2(1,2), 5f, Vector3(10,20,30)) => Vector3(16, 27, 35)
            var addOp = Track(ScriptableObject.CreateInstance<Add>());
            var a0 = CreateSlot<VFXSlotFloat2>("a", new Vector2(1f, 2f), addOp, VFXSpace.None, 0);
            var a1 = CreateSlot<VFXSlotFloat>("b", 5f, addOp, VFXSpace.None, 0);
            var a2 = CreateSlot<VFXSlotFloat3>("c", new Vector3(10f, 20f, 30f), addOp, VFXSpace.None, 0);
            var addOut = CreateSlot<VFXSlotFloat3>("o", Vector3.zero, addOp, VFXSpace.None, 1);
            SetField(addOp, "m_InputSlots", new List<VFXSlot> { a0, a1, a2 });
            SetField(addOp, "m_OutputSlots", new List<VFXSlot> { addOut });
            var addConsumerIn = CreateSlot<VFXSlotFloat3>("_Pos", Vector3.zero, lenConsumer, VFXSpace.None, 0);
            LinkSlots(addConsumerIn, addOut);
            object sum = VFXSlotHelpers.ResolveValue(addConsumerIn);
            Assert.IsInstanceOf<Vector3>(sum);
            var sv = (Vector3)sum;
            Assert.AreEqual(16f, sv.x, 1e-4f);
            Assert.AreEqual(27f, sv.y, 1e-4f);
            Assert.AreEqual(35f, sv.z, 1e-4f, "Vector2(1,2) + scalar 5f + Vector3(10,20,30) broadcasts 5f to z: 0 + 5 + 30 = 35.");

            // Control without scalar: Add(Vector2(1,2), Vector3(10,20,30)) => (11, 22, 30), NOT (11, 22, 31)
            var addOp2 = Track(ScriptableObject.CreateInstance<Add>());
            var b0 = CreateSlot<VFXSlotFloat2>("a", new Vector2(1f, 2f), addOp2, VFXSpace.None, 0);
            var b1 = CreateSlot<VFXSlotFloat3>("b", new Vector3(10f, 20f, 30f), addOp2, VFXSpace.None, 0);
            var addOut2 = CreateSlot<VFXSlotFloat3>("o", Vector3.zero, addOp2, VFXSpace.None, 1);
            SetField(addOp2, "m_InputSlots", new List<VFXSlot> { b0, b1 });
            SetField(addOp2, "m_OutputSlots", new List<VFXSlot> { addOut2 });
            var addConsumerIn2 = CreateSlot<VFXSlotFloat3>("_Pos2", Vector3.zero, lenConsumer, VFXSpace.None, 0);
            LinkSlots(addConsumerIn2, addOut2);
            object sum2 = VFXSlotHelpers.ResolveValue(addConsumerIn2);
            Assert.IsInstanceOf<Vector3>(sum2);
            var sv2 = (Vector3)sum2;
            Assert.AreEqual(11f, sv2.x, 1e-4f);
            Assert.AreEqual(22f, sv2.y, 1e-4f);
            Assert.AreEqual(30f, sv2.z, 1e-4f, "Vector2(1,2) + Vector3(10,20,30) must zero-extend Vector2.z to 0, not leak lane 0.");
        }

        [Test]
        public void RandomSelector_AndPartialVectorSubSlotLink_CompileDynamicExpressions()
        {
            var sheetType = typeof(VFXGraphCompiler).GetNestedType("SheetBuilder", BindingFlags.NonPublic);
            var exprCompilerType = typeof(VFXGraphCompiler).GetNestedType("ExpressionCompiler", BindingFlags.NonPublic);
            Assert.IsNotNull(sheetType, "Expected VFXGraphCompiler.SheetBuilder.");
            Assert.IsNotNull(exprCompilerType, "Expected VFXGraphCompiler.ExpressionCompiler.");

            // 1. Weighted RandomSelector with [Value i, Weight i, seed] layout (Unity 17.0 VFX_Pollen layout)
            var sheet1 = Activator.CreateInstance(sheetType);
            var paramMap1 = new Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)>();
            var ec1 = Activator.CreateInstance(exprCompilerType, sheet1, paramMap1);
            var rsWeighted = Track(ScriptableObject.CreateInstance<RandomSelector>());
            SetField(rsWeighted, "m_Mode", RandomSelector.Mode.Uniform); // m_Mode=0 while m_Weighted=true (real Unity 17.0 serialization)
            SetField(rsWeighted, "m_Weighted", true);
            SetField(rsWeighted, "m_EntryCount", 3u);
            var v0 = CreateSlot<VFXSlotFloat>("Value 0", 10f, rsWeighted);
            var w0 = CreateSlot<VFXSlotFloat>("Weight 0", 1f, rsWeighted);
            var v1 = CreateSlot<VFXSlotFloat>("Value 1", 20f, rsWeighted);
            var w1 = CreateSlot<VFXSlotFloat>("Weight 1", 2f, rsWeighted);
            var v2 = CreateSlot<VFXSlotFloat>("Value 2", 30f, rsWeighted);
            var w2 = CreateSlot<VFXSlotFloat>("Weight 2", 3f, rsWeighted);
            var seedSlot = CreateSlot<VFXSlotUint>("seed", 0u, rsWeighted);
            var rsOut = CreateSlot<VFXSlotFloat>("o", 0f, rsWeighted, VFXSpace.None, 1);
            SetField(rsWeighted, "m_InputSlots", new List<VFXSlot> { v0, w0, v1, w1, v2, w2, seedSlot });
            SetField(rsWeighted, "m_OutputSlots", new List<VFXSlot> { rsOut });

            var consumer1 = Track(ScriptableObject.CreateInstance<SetAttribute>());
            var cIn1 = CreateSlot<VFXSlotFloat>("_Val", 0f, consumer1);
            LinkSlots(cIn1, rsOut);

            var tryCompileLinked = exprCompilerType.GetMethod("TryCompileLinkedSlot", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(tryCompileLinked);
            object[] args1 = { cIn1, null };
            bool ok1 = (bool)tryCompileLinked.Invoke(ec1, args1);
            Assert.IsTrue(ok1, "Weighted RandomSelector with [Value i, Weight i, seed] layout must compile.");
            var exprs1 = (List<VFXExpressionDesc>)sheetType.GetField("Expressions").GetValue(sheet1);
            int branchCount1 = 0;
            bool hasRandom1 = false;
            foreach (var e in exprs1)
            {
                if (e.op == VFXExpressionOperation.Branch) branchCount1++;
                if (e.op == VFXExpressionOperation.GenerateRandom) hasRandom1 = true;
            }
            Assert.AreEqual(2, branchCount1, "3-entry weighted RandomSelector must emit exactly 2 Branch nodes (ignoring seed).");
            Assert.IsTrue(hasRandom1, "RandomSelector without custom S slot must emit GenerateRandom.");

            // 2. Unweighted RandomSelector with m_Mode=1 + custom S slot (must NOT misclassify as weighted or emit GenerateRandom)
            var sheet2 = Activator.CreateInstance(sheetType);
            var paramMap2 = new Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)>();
            var ec2 = Activator.CreateInstance(exprCompilerType, sheet2, paramMap2);
            var rsCustom = Track(ScriptableObject.CreateInstance<RandomSelector>());
            SetField(rsCustom, "m_Mode", RandomSelector.Mode.Weighted);
            SetField(rsCustom, "m_Weighted", false);
            SetField(rsCustom, "m_EntryCount", 2u);
            var cv0 = CreateSlot<VFXSlotFloat>("Value 0", 100f, rsCustom);
            var cv1 = CreateSlot<VFXSlotFloat>("Value 1", 200f, rsCustom);
            var customS = CreateSlot<VFXSlotFloat>("S", 0.75f, rsCustom);
            var rsOut2 = CreateSlot<VFXSlotFloat>("o", 0f, rsCustom, VFXSpace.None, 1);
            SetField(rsCustom, "m_InputSlots", new List<VFXSlot> { cv0, cv1, customS });
            SetField(rsCustom, "m_OutputSlots", new List<VFXSlot> { rsOut2 });
            var consumer2 = Track(ScriptableObject.CreateInstance<SetAttribute>());
            var cIn2 = CreateSlot<VFXSlotFloat>("_Val", 0f, consumer2);
            LinkSlots(cIn2, rsOut2);
            object[] args2 = { cIn2, null };
            bool ok2 = (bool)tryCompileLinked.Invoke(ec2, args2);
            Assert.IsTrue(ok2, "Unweighted RandomSelector with custom S slot must compile.");
            var exprs2 = (List<VFXExpressionDesc>)sheetType.GetField("Expressions").GetValue(sheet2);
            bool hasRandom2 = false;
            foreach (var e in exprs2)
                if (e.op == VFXExpressionOperation.GenerateRandom) hasRandom2 = true;
            Assert.IsFalse(hasRandom2, "RandomSelector with custom S slot must use S instead of GenerateRandom.");

            // 3. Partial vector sub-slot link: SetAttribute(position) with ONLY child .y linked to exposed float parameter
            var sheet3 = Activator.CreateInstance(sheetType);
            var addValMethod = sheetType.GetMethod("AddValue").MakeGenericMethod(typeof(float));
            int paramExprIdx = (int)addValMethod.Invoke(sheet3, new object[] { VFXValueType.Float, 4.5f });
            var paramOutSlot = CreateSlot<VFXSlotFloat>("o", 4.5f, consumer1, VFXSpace.None, 1);
            var paramMap3 = new Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)>
            {
                [paramOutSlot] = (paramExprIdx, VFXValueType.Float),
            };
            var ec3 = Activator.CreateInstance(exprCompilerType, sheet3, paramMap3);

            var init = Track(ScriptableObject.CreateInstance<VFXBasicInitialize>());
            var setPos = Track(ScriptableObject.CreateInstance<SetAttribute>());
            SetField(setPos, "attribute", "position");
            var posSlot = CreateSlot<VFXSlotFloat3>("Position", new Vector3(1f, 0f, 3f), setPos);
            var xChild = CreateSlot<VFXSlotFloat>("x", 1f, setPos);
            var yChild = CreateSlot<VFXSlotFloat>("y", 0f, setPos);
            var zChild = CreateSlot<VFXSlotFloat>("z", 3f, setPos);
            SetField(xChild, "m_Parent", posSlot);
            SetField(yChild, "m_Parent", posSlot);
            SetField(zChild, "m_Parent", posSlot);
            SetField(posSlot, "m_Children", new List<VFXModel> { xChild, yChild, zChild });
            LinkSlots(yChild, paramOutSlot);
            SetField(setPos, "m_InputSlots", new List<VFXSlot> { posSlot });
            SetField(init, "m_Children", new List<VFXModel> { setPos });

            var sys = CreateMinimalSysInfo(init);
            var bindSlotMethod = typeof(VFXGraphCompiler).GetMethod("BindSlotRecursive", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(bindSlotMethod);
            int nextWord = 40;
            Func<int, int, int> addGraphVal = (exprIdx, words) => { int o = nextWord; nextWord += words; return o; };
            bindSlotMethod.Invoke(null, new object[] { posSlot, sys, ec3, addGraphVal });

            Assert.IsTrue(sys.SlotGraphBindings.ContainsKey(posSlot),
                "Composite vector slot with only child .y linked MUST be bound into SlotGraphBindings.");
            Assert.AreEqual(VFXValueType.Float3, sys.SlotGraphBindings[posSlot].valueType);
            string initHlsl = VFXShaderCodeGen.GenerateInitializeCompute(sys);
            Assert.IsTrue(initHlsl.Contains("asfloat(graphValuesBuffer.Load3("),
                "Init compute shader must load composite vector from graphValuesBuffer when a sub-slot is linked.");
        }

        [Test]
        public void WorldSpaceFixture_AndDisabledSpawnerFixture_CompileExpectedRuntimeData()
        {
            foreach (var resName in new[] { "VfxRegression/WorldSpaceLocalSlotRegression", "VfxRegression/DisabledSpawnerRegression" })
            {
                var asset = Resources.Load<VisualEffectAsset>(resName);
                Assert.IsNotNull(asset, $"Failed to load {resName}");
                var subAssets = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset));
                Assert.IsNotNull(subAssets);

                int computeCount = 0;
                int materialCount = 0;
                foreach (var sub in subAssets)
                {
                    if (sub is ComputeShader cs)
                    {
                        Assert.IsTrue(cs.HasKernel("CSMain"), $"{resName} ComputeShader '{cs.name}' must have CSMain kernel.");
                        computeCount++;
                    }
                    else if (sub is Material)
                    {
                        materialCount++;
                    }
                }
                Assert.GreaterOrEqual(computeCount, 2, $"{resName} must compile Init and Update ComputeShader sub-assets.");
                Assert.GreaterOrEqual(materialCount, 1, $"{resName} must compile at least one Material sub-asset.");
            }
        }
    }
}
