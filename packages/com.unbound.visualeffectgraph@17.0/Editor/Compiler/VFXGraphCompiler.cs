using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.VFX.Block;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.VFX;
using EngineTaskType = UnityEngine.VFX.VFXTaskType;
using VFXTaskType = UnityEditor.VFX.VFXTaskType;

namespace UnityEditor.VFX
{
    [InitializeOnLoad]
    internal static class VFXGraphCompiler
    {
        private const uint CompiledFormatVersion = 6u;

        static VFXGraphCompiler()
        {
            VisualEffectResource.onAddResourceDependencies = OnAddResourceDependencies;
            VisualEffectResource.onCompileResource = OnCompileResource;
            VisualEffectResource.onSetupMaterial = OnSetupMaterial;
        }

        private static string[] OnAddResourceDependencies(string assetPath)
        {
            var resource = VisualEffectResource.GetResourceAtPath(assetPath);
            if (resource == null || !(resource.graph is VFXGraph graph))
                return Array.Empty<string>();

            var deps = new List<string>();
            var subgraphs = VFXSlotHelpers.GetFieldValue<List<VisualEffectObject>>(graph, "m_SubgraphDependencies");
            if (subgraphs != null)
            {
                for (int i = 0; i < subgraphs.Count; i++)
                {
                    if (subgraphs[i] == null) continue;
                    string p = AssetDatabase.GetAssetPath(subgraphs[i]);
                    if (!string.IsNullOrEmpty(p))
                        deps.Add(p);
                }
            }

            var children = VFXSlotHelpers.GetChildren(graph);
            if (children != null)
            {
                for (int i = 0; i < children.Count; i++)
                {
                    ShaderGraphVfxAsset sg = null;
                    if (children[i] is VFXAbstractComposedParticleOutput comp)
                    {
                        var sh = VFXSlotHelpers.GetFieldValue(comp, "m_Shading");
                        if (sh is ParticleShadingShaderGraph sgs)
                            sg = VFXSlotHelpers.GetFieldValue<ShaderGraphVfxAsset>(sgs, "shaderGraph");
                    }
                    else if (children[i] is VFXShaderGraphParticleOutput sgo)
                    {
                        sg = VFXSlotHelpers.GetFieldValue<ShaderGraphVfxAsset>(sgo, "shaderGraph");
                    }

                    if (sg != null)
                    {
                        string p = AssetDatabase.GetAssetPath(sg);
                        if (!string.IsNullOrEmpty(p) && !deps.Contains(p))
                            deps.Add(p);
                    }
                }
            }

            return deps.ToArray();
        }

        private sealed class SheetBuilder
        {
            public readonly List<VFXExpressionDesc> Expressions = new List<VFXExpressionDesc>();
            public readonly List<VFXExpressionValueContainerDesc> Values = new List<VFXExpressionValueContainerDesc>();
            public readonly List<VFXExposedMapping> Exposed = new List<VFXExposedMapping>();

            public int AddOp(VFXExpressionOperation op, int d0 = 0, int d1 = 0, int d2 = 0, int d3 = 0)
            {
                int idx = Expressions.Count;
                Expressions.Add(new VFXExpressionDesc { op = op, data = new[] { d0, d1, d2, d3 } });
                return idx;
            }

            public int AddValue<T>(VFXValueType vt, T val)
            {
                int idx = AddOp(VFXExpressionOperation.Value, 0, 0, 0, (int)vt);
                Values.Add(new VFXExpressionValueContainerDesc<T> { expressionIndex = (uint)idx, value = val });
                return idx;
            }

            public int AddExposed<T>(string name, VFXValueType vt, T val, VFXSpace space)
            {
                int idx = AddValue(vt, val);
                Exposed.Add(new VFXExposedMapping
                {
                    mapping = new VFXMapping(name, idx),
                    space = space,
                });
                return idx;
            }

            public VFXExpressionSheet Build()
            {
                return new VFXExpressionSheet
                {
                    expressions = Expressions.ToArray(),
                    expressionsPerSpawnEventAttribute = Array.Empty<VFXExpressionDesc>(),
                    values = Values.ToArray(),
                    exposed = Exposed.ToArray(),
                };
            }
        }

        private sealed class OutputMaterialMeta
        {
            public Texture2D MainTex;
            public Color BaseColor;
            public VFXAbstractRenderedOutput.BlendMode BlendMode;
            public ShaderGraphVfxAsset ShaderGraphAsset;
            public int QueueOffset;
            public bool CastShadow;
            public List<(string propName, Texture tex)> ExtraTextures;
            public List<(string propName, Color color)> ExtraColors;
            public List<(string propName, Vector4 vec)> ExtraVectors;
            public List<(string propName, float val)> ExtraFloats;
        }

        private static readonly ConditionalWeakTable<object, OutputMaterialMeta> s_OutputMaterialMeta
            = new ConditionalWeakTable<object, OutputMaterialMeta>();

        private static void OnSetupMaterial(VisualEffectResource resource, Material material, UnityEngine.Object model)
        {
            if (material == null)
                return;

            if (model != null && s_OutputMaterialMeta.TryGetValue(model, out var meta))
            {
                int baseQueue = meta.BlendMode == VFXAbstractRenderedOutput.BlendMode.Opaque ? 2000 : 3000;
                material.renderQueue = baseQueue + meta.QueueOffset;
                if (meta.MainTex != null && material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", meta.MainTex);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", meta.BaseColor);

                if (meta.ExtraTextures != null)
                {
                    for (int i = 0; i < meta.ExtraTextures.Count; i++)
                    {
                        var (pn, tex) = meta.ExtraTextures[i];
                        if (tex != null && material.HasProperty(pn))
                            material.SetTexture(pn, tex);
                    }
                }
                if (meta.ExtraColors != null)
                {
                    for (int i = 0; i < meta.ExtraColors.Count; i++)
                    {
                        var (pn, col) = meta.ExtraColors[i];
                        if (material.HasProperty(pn))
                            material.SetColor(pn, col);
                    }
                }
                if (meta.ExtraVectors != null)
                {
                    for (int i = 0; i < meta.ExtraVectors.Count; i++)
                    {
                        var (pn, vec) = meta.ExtraVectors[i];
                        if (material.HasProperty(pn))
                            material.SetVector(pn, vec);
                    }
                }
                if (meta.ExtraFloats != null)
                {
                    for (int i = 0; i < meta.ExtraFloats.Count; i++)
                    {
                        var (pn, fv) = meta.ExtraFloats[i];
                        if (material.HasProperty(pn))
                            material.SetFloat(pn, fv);
                    }
                }

                var binder = VFXSRPLibrary.currentSRPBinder;
                binder?.SetupMaterial(material, false, meta.CastShadow, meta.ShaderGraphAsset);
            }
            else if (model is VFXAbstractRenderedOutput outCtx)
            {
                material.renderQueue = outCtx.isBlendModeOpaque ? 2000 : 3000;
            }
        }

        private static void OnCompileResource(VisualEffectResource resource)
        {
            if (resource == null || !(resource.graph is VFXGraph graph))
            {
                resource?.ClearRuntimeData();
                return;
            }

            var sheet = new SheetBuilder();
            var systems = new List<VFXEditorSystemDesc>();
            var gpuBuffers = new List<VFXGPUBufferDesc>();
            var cpuBuffers = new List<VFXCPUBufferDesc>();
            var shaderSources = new List<VFXShaderSourceDesc>();

            var children = VFXSlotHelpers.GetChildren(graph) ?? new List<VFXModel>();

            // CPU buffer 0: shared EventAttribute buffer (spawnCount at offset 0 + standard & custom event attributes)
            var eventAttrLayout = BuildEventAttributeLayout(
                graph,
                children,
                out var eventInit,
                out var eventAttrOffsets,
                out int eventAttrStride);
            cpuBuffers.Add(new VFXCPUBufferDesc
            {
                layout = eventAttrLayout,
                capacity = 1u,
                stride = (uint)eventAttrStride,
                initialData = eventInit,
            });

            // 1. Register all exposed Blackboard VFXParameters
            var paramSlotExprMap = new Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)>();
            foreach (var child in children)
            {
                if (child is VFXParameter param)
                {
                    bool exposed = VFXSlotHelpers.GetFieldValue(param, "m_Exposed", false);
                    string exposedName = VFXSlotHelpers.GetFieldValue<string>(param, "m_ExposedName", string.Empty);
                    var outSlots = VFXSlotHelpers.GetOutputSlots(param);
                    if (outSlots == null || outSlots.Count == 0 || outSlots[0] == null)
                        continue;

                    if (exposed && !string.IsNullOrEmpty(exposedName))
                    {
                        RegisterExposedSlotRecursive(sheet, outSlots[0], exposedName, VFXSlotHelpers.GetSlotSpace(outSlots[0]), paramSlotExprMap);
                    }
                }
            }

            // Shared built-in time/matrix expressions
            int deltaTimeExpr = sheet.AddOp(VFXExpressionOperation.DeltaTime);
            int totalTimeExpr = sheet.AddOp(VFXExpressionOperation.TotalTime);
            int localToWorldExpr = sheet.AddOp(VFXExpressionOperation.LocalToWorld);
            int worldToLocalExpr = sheet.AddOp(VFXExpressionOperation.WorldToLocal);
            var exprCompiler = new ExpressionCompiler(sheet, paramSlotExprMap);

            // 2. Collect Spawners, Particle Data systems, Events, and OutputEvents
            var spawners = new List<VFXBasicSpawner>();
            var events = new List<VFXBasicEvent>();
            var particleDatas = new List<VFXDataParticle>();
            var outputEvents = new List<VFXOutputEvent>();
            var dataToInit = new Dictionary<VFXDataParticle, VFXBasicInitialize>();
            var dataToUpdate = new Dictionary<VFXDataParticle, VFXBasicUpdate>();
            var dataToOutputs = new Dictionary<VFXDataParticle, List<VFXAbstractRenderedOutput>>();

            foreach (var child in children)
            {
                if (child is VFXBasicSpawner sp)
                    spawners.Add(sp);
                else if (child is VFXBasicEvent ev)
                    events.Add(ev);
                else if (child is VFXOutputEvent oe)
                    outputEvents.Add(oe);
                else if (child is VFXContext ctx)
                {
                    var pdata = VFXSlotHelpers.GetFieldValue<VFXData>(ctx, "m_Data") as VFXDataParticle;
                    if (pdata == null) continue;
                    if (!particleDatas.Contains(pdata))
                        particleDatas.Add(pdata);

                    if (ctx is VFXBasicInitialize init)
                        dataToInit[pdata] = init;
                    else if (ctx is VFXBasicUpdate upd)
                        dataToUpdate[pdata] = upd;
                    else if (ctx is VFXAbstractRenderedOutput ro)
                    {
                        if (!dataToOutputs.TryGetValue(pdata, out var list))
                        {
                            list = new List<VFXAbstractRenderedOutput>();
                            dataToOutputs[pdata] = list;
                        }
                        list.Add(ro);
                    }
                }
            }

            // 3. Emit Particle systems first (layer 0, 1, ...), then Spawners (layer uint.MaxValue) so layers are non-decreasing!
            // Allocate spawner CPU output buffer indices up front so particle systems can reference spawner_input
            var spawnerToCpuBuf = new Dictionary<VFXBasicSpawner, int>();
            var spawnerToSystemIdx = new Dictionary<VFXBasicSpawner, uint>();
            var pdataToSystemIdx = new Dictionary<VFXDataParticle, uint>();

            foreach (var sp in spawners)
            {
                int cpuIdx = cpuBuffers.Count;
                cpuBuffers.Add(new VFXCPUBufferDesc
                {
                    layout = eventAttrLayout,
                    capacity = 1u,
                    stride = (uint)eventAttrStride,
                    initialData = new VFXCPUBufferData(),
                });
                spawnerToCpuBuf[sp] = cpuIdx;
            }

            string assetBaseName = resource.asset != null && !string.IsNullOrEmpty(resource.asset.name)
                ? resource.asset.name
                : "VFX";

            // 3. Emit Spawner systems FIRST (layer = uint.MaxValue) so Particle and OutputEvent
            // systems can link to them via VFXSpawnerSystem.Feeding during runtime construction.
            for (int si = 0; si < spawners.Count; si++)
            {
                var sp = spawners[si];
                spawnerToSystemIdx[sp] = (uint)systems.Count;

                var spTasks = new List<VFXEditorTaskDesc>();
                var spChildren = VFXSlotHelpers.GetChildren(sp);
                if (spChildren != null)
                {
                    for (int bi = 0; bi < spChildren.Count; bi++)
                    {
                        var blk = spChildren[bi] as VFXBlock;
                        if (blk == null || !VFXSlotHelpers.IsBlockEnabled(blk, out var dynActSlot))
                            continue;

                        int spEnabledExpr = -1;
                        if (dynActSlot != null)
                            spEnabledExpr = exprCompiler.TryCompileAsBool(dynActSlot) ?? -1;

                        VFXMapping[] WithEnabled(params VFXMapping[] baseVals)
                        {
                            if (spEnabledExpr < 0) return baseVals;
                            var arr = new VFXMapping[baseVals.Length + 1];
                            Array.Copy(baseVals, arr, baseVals.Length);
                            arr[baseVals.Length] = new VFXMapping("_vfx_enabled", spEnabledExpr);
                            return arr;
                        }

                        var blkInputs = VFXSlotHelpers.GetInputSlots(blk);
                        if (blk is VFXSpawnerConstantRate)
                        {
                            var rateSlot = blkInputs != null && blkInputs.Count > 0 ? blkInputs[0] : null;
                            float rate = rateSlot != null ? VFXSlotHelpers.ReadFloat(rateSlot, 10f) : 10f;
                            int rateExpr = TryResolveFloatExpr(rateSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float, rate);
                            spTasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.ConstantRateSpawner,
                                buffers = Array.Empty<VFXMapping>(),
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = WithEnabled(new VFXMapping("Rate", rateExpr)),
                                parameters = Array.Empty<VFXMapping>(),
                                shaderSourceIndex = -1,
                                model = blk,
                            });
                        }
                        else if (blk is VFXSpawnerBurst burst)
                        {
                            var repeat = VFXSlotHelpers.GetFieldValue(burst, "repeat", VFXSpawnerBurst.RepeatMode.Single);
                            var countSlot = VFXSlotHelpers.FindSlotByName(blkInputs, "Count") ?? (blkInputs != null && blkInputs.Count > 0 ? blkInputs[0] : null);
                            var delaySlot = VFXSlotHelpers.FindSlotByName(blkInputs, "Delay") ?? (blkInputs != null && blkInputs.Count > 1 ? blkInputs[1] : null);
                            Vector2 countRange = ReadRange(countSlot, 10f);
                            Vector2 delayRange = ReadRange(delaySlot, 0f);
                            int countExpr = TryResolveRangeExpr(countSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, countRange);
                            int delayExpr = TryResolveRangeExpr(delaySlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, delayRange);
                            if (repeat == VFXSpawnerBurst.RepeatMode.Periodic)
                            {
                                spTasks.Add(new VFXEditorTaskDesc
                                {
                                    type = EngineTaskType.PeriodicBurstSpawner,
                                    buffers = Array.Empty<VFXMapping>(),
                                    temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                    values = WithEnabled(new VFXMapping("nb", countExpr), new VFXMapping("period", delayExpr)),
                                    parameters = Array.Empty<VFXMapping>(),
                                    shaderSourceIndex = -1,
                                    model = blk,
                                });
                            }
                            else
                            {
                                spTasks.Add(new VFXEditorTaskDesc
                                {
                                    type = EngineTaskType.BurstSpawner,
                                    buffers = Array.Empty<VFXMapping>(),
                                    temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                    values = WithEnabled(new VFXMapping("Count", countExpr), new VFXMapping("Delay", delayExpr)),
                                    parameters = Array.Empty<VFXMapping>(),
                                    shaderSourceIndex = -1,
                                    model = blk,
                                });
                            }
                        }
                        else if (blk is VFXSpawnerVariableRate)
                        {
                            var rateSlot = blkInputs != null && blkInputs.Count > 0 ? blkInputs[0] : null;
                            var periodSlot = blkInputs != null && blkInputs.Count > 1 ? blkInputs[1] : null;
                            Vector2 rateRange = rateSlot != null ? ReadRange(rateSlot, 10f) : new Vector2(10f, 10f);
                            Vector2 periodRange = periodSlot != null ? ReadRange(periodSlot, 1f) : new Vector2(1f, 1f);
                            int rateExpr = TryResolveRangeExpr(rateSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, rateRange);
                            int periodExpr = TryResolveRangeExpr(periodSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, periodRange);
                            spTasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.VariableRateSpawner,
                                buffers = Array.Empty<VFXMapping>(),
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = WithEnabled(
                                    new VFXMapping("nb", rateExpr),
                                    new VFXMapping("period", periodExpr)),
                                parameters = Array.Empty<VFXMapping>(),
                                shaderSourceIndex = -1,
                                model = blk,
                            });
                        }
                        else if (blk is VFXSpawnerPeriodicBurst)
                        {
                            var countSlot = VFXSlotHelpers.FindSlotByName(blkInputs, "Count")
                                ?? VFXSlotHelpers.FindSlotByName(blkInputs, "nb")
                                ?? (blkInputs != null && blkInputs.Count > 0 ? blkInputs[0] : null);
                            var periodSlot = VFXSlotHelpers.FindSlotByName(blkInputs, "Period")
                                ?? VFXSlotHelpers.FindSlotByName(blkInputs, "Delay")
                                ?? VFXSlotHelpers.FindSlotByName(blkInputs, "period")
                                ?? (blkInputs != null && blkInputs.Count > 1 ? blkInputs[1] : null);
                            Vector2 countRange = ReadRange(countSlot, 10f);
                            Vector2 periodRange = ReadRange(periodSlot, 1f);
                            int countExpr = TryResolveRangeExpr(countSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, countRange);
                            int periodExpr = TryResolveRangeExpr(periodSlot, exprCompiler)
                                ?? sheet.AddValue(VFXValueType.Float2, periodRange);
                            spTasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.PeriodicBurstSpawner,
                                buffers = Array.Empty<VFXMapping>(),
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = WithEnabled(new VFXMapping("nb", countExpr), new VFXMapping("period", periodExpr)),
                                parameters = Array.Empty<VFXMapping>(),
                                shaderSourceIndex = -1,
                                model = blk,
                            });
                        }
                        else if (blk is VFXSpawnerSetAttribute spSetAttr)
                        {
                            string attrName = spSetAttr.attribute;
                            if (!string.IsNullOrEmpty(attrName) && blkInputs != null && blkInputs.Count > 0
                                && eventAttrOffsets.TryGetValue(attrName, out var attrInfo))
                            {
                                var valSlot = blkInputs[0];
                                int valExpr = ResolveSpawnerAttributeValueExpr(sheet, valSlot, attrInfo.valueType, exprCompiler);
                                if (valExpr >= 0)
                                {
                                    spTasks.Add(new VFXEditorTaskDesc
                                    {
                                        type = EngineTaskType.SetAttributeSpawner,
                                        buffers = Array.Empty<VFXMapping>(),
                                        temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                        values = WithEnabled(new VFXMapping(attrName, valExpr)),
                                        parameters = Array.Empty<VFXMapping>(),
                                        shaderSourceIndex = -1,
                                        model = blk,
                                    });
                                }
                            }
                        }
                        else if (blk is VFXSpawnerCustomWrapper custom)
                        {
                            var script = ResolveCustomSpawnerScript(custom);
                            if (script != null)
                            {
                                var vals = new List<VFXMapping>();
                                if (blkInputs != null)
                                {
                                    for (int ii = 0; ii < blkInputs.Count; ii++)
                                    {
                                        var inSlot = blkInputs[ii];
                                        string sn = VFXSlotHelpers.GetSlotPropertyName(inSlot);
                                        if (!string.IsNullOrEmpty(sn))
                                        {
                                            int e;
                                            if (exprCompiler.TryCompileLinkedSlot(inSlot, out var found))
                                            {
                                                e = found.exprIdx;
                                            }
                                            else
                                            {
                                                e = AddTypedSlotValue(sheet, inSlot);
                                            }
                                            if (e >= 0)
                                                vals.Add(new VFXMapping(sn, e));
                                        }
                                    }
                                }
                                if (spEnabledExpr >= 0)
                                    vals.Add(new VFXMapping("_vfx_enabled", spEnabledExpr));
                                spTasks.Add(new VFXEditorTaskDesc
                                {
                                    type = EngineTaskType.CustomCallbackSpawner,
                                    buffers = Array.Empty<VFXMapping>(),
                                    temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                    values = vals.ToArray(),
                                    parameters = Array.Empty<VFXMapping>(),
                                    externalProcessor = script,
                                    model = blk,
                                });
                            }
                        }
                    }
                }

                var spValues = BuildSpawnerLoopValues(sp, sheet, exprCompiler);
                var spBuffers = new List<VFXMapping> { new VFXMapping("spawner_output", spawnerToCpuBuf[sp]) };
                var spInFlow = VFXSlotHelpers.GetFieldValue<VFXContextSlot[]>(sp, "m_InputFlowSlot");
                if (spInFlow != null)
                {
                    for (int slotIdx = 0; slotIdx < spInFlow.Length && slotIdx < 2; slotIdx++)
                    {
                        var links = spInFlow[slotIdx]?.link;
                        if (links == null) continue;
                        for (int li = 0; li < links.Count; li++)
                        {
                            if (links[li]?.context is VFXBasicSpawner srcSp && spawnerToCpuBuf.TryGetValue(srcSp, out int srcCpuIdx))
                            {
                                spBuffers.Add(new VFXMapping(slotIdx == 0 ? "spawner_input_OnPlay" : "spawner_input_OnStop", srcCpuIdx));
                            }
                        }
                    }
                }

                systems.Add(new VFXEditorSystemDesc
                {
                    type = VFXSystemType.Spawner,
                    flags = VFXSystemFlag.SystemDefault,
                    capacity = 0u,
                    layer = uint.MaxValue,
                    name = $"Spawner_{si}",
                    buffers = spBuffers.ToArray(),
                    values = spValues,
                    tasks = spTasks.ToArray(),
                    instanceSplitDescs = Array.Empty<VFXInstanceSplitDesc>(),
                });
            }

            uint layerCounter = 0u;
            bool anyCastShadow = false;
            for (int pIdx = 0; pIdx < particleDatas.Count; pIdx++)
            {
                var pdata = particleDatas[pIdx];
                dataToInit.TryGetValue(pdata, out var initCtx);
                dataToUpdate.TryGetValue(pdata, out var updCtx);
                dataToOutputs.TryGetValue(pdata, out var outList);
                outList ??= new List<VFXAbstractRenderedOutput>();

                var sysInfo = new VFXShaderCodeGen.SystemCompileInfo
                {
                    Initialize = initCtx,
                    Update = updCtx,
                    Outputs = outList,
                    WorldSpace = pdata.space == VFXSpace.World,
                    EulerIntegration = updCtx == null || VFXSlotHelpers.GetFieldValue(updCtx, "integration", VFXBasicUpdate.VFXIntegrationMode.Euler) == VFXBasicUpdate.VFXIntegrationMode.Euler,
                    SourceAttrStride = eventAttrStride,
                    SourceAttrOffsets = eventAttrOffsets,
                };

                // Detect strips
                bool hasStripOutput = false;
                for (int oi = 0; oi < outList.Count; oi++)
                {
                    if (outList[oi] is VFXQuadStripOutput || outList[oi] is VFXComposedParticleStripOutput
                        || outList[oi].GetType().Name.Contains("Strip"))
                    {
                        hasStripOutput = true;
                        break;
                    }
                }
                var dataType = VFXSlotHelpers.GetFieldValue(pdata, "m_Type", VFXDataParticle.DataType.Particle);
                sysInfo.HasStrips = hasStripOutput || dataType == VFXDataParticle.DataType.ParticleStrip;
                sysInfo.StripCapacity = Math.Max(1u, VFXSlotHelpers.GetFieldValue(pdata, "stripCapacity", 1u));
                sysInfo.ParticlePerStripCount = Math.Max(2u, VFXSlotHelpers.GetFieldValue(pdata, "particlePerStripCount", 128u));
                uint rawCap = VFXSlotHelpers.GetFieldValue(pdata, "capacity", 128u);
                sysInfo.Capacity = sysInfo.HasStrips
                    ? Math.Max(rawCap, sysInfo.StripCapacity * sysInfo.ParticlePerStripCount)
                    : Math.Max(1u, rawCap);

                sysInfo.HasKill = HasLifetimeOrKill(initCtx, updCtx);

                var boundsMode = VFXSlotHelpers.GetFieldValue(pdata, "boundsMode", BoundsSettingMode.Recorded);
                sysInfo.ComputesBounds = boundsMode == BoundsSettingMode.Automatic;

                // Build graph values list for this particle system (aligned identically to VFXParticleSystem.GraphValueOffsets)
                var graphValueExprs = new List<int>();
                var graphExprToWord = new Dictionary<int, int>();
                int curWord = 4; // First 4 words are context data (maxParticles, seed, spawnIndex, pad)
                int curBlock = 0;

                int AddGraphVal(int exprIdx, int wordCount)
                {
                    if (graphExprToWord.TryGetValue(exprIdx, out int existingOff))
                        return existingOff;
                    if (curBlock + wordCount > 4)
                    {
                        curWord += (4 - (curBlock % 4)) % 4;
                        curBlock = 0;
                    }
                    int off = curWord;
                    graphValueExprs.Add(exprIdx);
                    graphExprToWord[exprIdx] = off;
                    curWord += wordCount;
                    curBlock += wordCount;
                    return off;
                }

                sysInfo.DeltaTimeGraphWordOffset = AddGraphVal(deltaTimeExpr, 1);
                sysInfo.TotalTimeGraphWordOffset = AddGraphVal(totalTimeExpr, 1);
                int localToWorldWordOffset = AddGraphVal(localToWorldExpr, 16);
                int worldToLocalWordOffset = AddGraphVal(worldToLocalExpr, 16);
                sysInfo.LocalToWorldGraphWordOffset = localToWorldWordOffset;
                sysInfo.WorldToLocalGraphWordOffset = worldToLocalWordOffset;

                // Collect any baked curves and gradients (including exposed parameters) used in Init/Update/Output blocks
                CollectBakedCurvesAndGradients(initCtx, sheet, sysInfo, paramSlotExprMap, AddGraphVal);
                CollectBakedCurvesAndGradients(updCtx, sheet, sysInfo, paramSlotExprMap, AddGraphVal);
                for (int oi = 0; oi < outList.Count; oi++)
                    CollectBakedCurvesAndGradients(outList[oi], sheet, sysInfo, paramSlotExprMap, AddGraphVal);

                // Pack all linked exposed Blackboard parameters & operator DAG expressions referenced by Init/Update/Output blocks & output slots
                CollectDynamicParamBindings(initCtx, sysInfo, exprCompiler, AddGraphVal);
                CollectDynamicParamBindings(updCtx, sysInfo, exprCompiler, AddGraphVal);
                for (int oi = 0; oi < outList.Count; oi++)
                    CollectDynamicParamBindings(outList[oi], sysInfo, exprCompiler, AddGraphVal);

                int graphTotalWords = curWord + (4 - (curBlock % 4)) % 4;

                // Allocate GPU buffers
                int attrBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw, sysInfo.Capacity * VFXShaderCodeGen.ParticleWords, 4u);
                int graphBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw, (uint)graphTotalWords, 4u);
                int indirectionBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, 2u, 4u);
                int prefixSumBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, 2u, 4u);
                int spawnBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, 64u, 4u);
                int sourceAttrBufIdx = AddGpuBufferWithLayout(gpuBuffers, GraphicsBuffer.Target.Structured, (uint)(eventAttrStride * 16), 4u, eventAttrLayout);

                int deadListBufIdx = -1;
                if (sysInfo.HasKill && !sysInfo.HasStrips)
                    deadListBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, sysInfo.Capacity + 2u, 4u);

                int stripDataBufIdx = -1;
                if (sysInfo.HasStrips)
                    stripDataBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, 1u + sysInfo.StripCapacity * 5u, 4u);

                int boundsBufIdx = -1;
                if (sysInfo.ComputesBounds)
                    boundsBufIdx = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Structured, 6u, 4u);

                var sysBuffers = new List<VFXMapping>
                {
                    new VFXMapping("attributeBuffer", attrBufIdx),
                    new VFXMapping("graphValuesBuffer", graphBufIdx),
                    new VFXMapping("instancingIndirectAndActiveIndirect", indirectionBufIdx),
                    new VFXMapping("instancingPrefixSum", prefixSumBufIdx),
                    new VFXMapping("spawnBuffer", spawnBufIdx),
                    new VFXMapping("sourceAttributeBuffer", sourceAttrBufIdx),
                };
                if (deadListBufIdx >= 0) sysBuffers.Add(new VFXMapping("deadList", deadListBufIdx));
                if (stripDataBufIdx >= 0) sysBuffers.Add(new VFXMapping("stripDataBuffer", stripDataBufIdx));
                if (boundsBufIdx >= 0) sysBuffers.Add(new VFXMapping("boundsBuffer", boundsBufIdx));

                // Link spawner_input from Initialize's m_InputFlowSlot
                if (initCtx != null)
                {
                    foreach (var sp in FindLinkedSpawners(initCtx))
                    {
                        if (spawnerToCpuBuf.TryGetValue(sp, out int cpuIdx))
                            sysBuffers.Add(new VFXMapping("spawner_input", cpuIdx));
                    }
                }

                // Build tasks for this particle system
                var tasks = new List<VFXEditorTaskDesc>();

                // Task 1: Initialize compute
                if (initCtx != null)
                {
                    int initShaderIdx = shaderSources.Count;
                    shaderSources.Add(new VFXShaderSourceDesc
                    {
                        compute = true,
                        name = $"{assetBaseName}_System{pIdx}_Init",
                        source = VFXShaderCodeGen.GenerateInitializeCompute(sysInfo),
                    });

                    var initBufs = new List<VFXMapping>
                    {
                        new VFXMapping("attributeBuffer", attrBufIdx),
                        new VFXMapping("graphValuesBuffer", graphBufIdx),
                        new VFXMapping("instancingPrefixSum", prefixSumBufIdx),
                        new VFXMapping("spawnBuffer", spawnBufIdx),
                        new VFXMapping("sourceAttributeBuffer", sourceAttrBufIdx),
                    };
                    if (deadListBufIdx >= 0) initBufs.Add(new VFXMapping("deadList", deadListBufIdx));
                    if (stripDataBufIdx >= 0) initBufs.Add(new VFXMapping("stripDataBuffer", stripDataBufIdx));

                    tasks.Add(new VFXEditorTaskDesc
                    {
                        type = EngineTaskType.Initialize,
                        buffers = initBufs.ToArray(),
                        temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                        values = Array.Empty<VFXMapping>(),
                        parameters = Array.Empty<VFXMapping>(),
                        shaderSourceIndex = initShaderIdx,
                        model = initCtx,
                    });
                }

                // Task 2: Update compute
                {
                    int updShaderIdx = shaderSources.Count;
                    shaderSources.Add(new VFXShaderSourceDesc
                    {
                        compute = true,
                        name = $"{assetBaseName}_System{pIdx}_Update",
                        source = VFXShaderCodeGen.GenerateUpdateCompute(sysInfo),
                    });

                    var updBufs = new List<VFXMapping>
                    {
                        new VFXMapping("attributeBuffer", attrBufIdx),
                        new VFXMapping("graphValuesBuffer", graphBufIdx),
                        new VFXMapping("instancingPrefixSum", prefixSumBufIdx),
                    };
                    if (deadListBufIdx >= 0) updBufs.Add(new VFXMapping("deadList", deadListBufIdx));
                    if (stripDataBufIdx >= 0) updBufs.Add(new VFXMapping("stripDataBuffer", stripDataBufIdx));
                    if (boundsBufIdx >= 0) updBufs.Add(new VFXMapping("boundsBuffer", boundsBufIdx));

                    tasks.Add(new VFXEditorTaskDesc
                    {
                        type = EngineTaskType.Update,
                        buffers = updBufs.ToArray(),
                        temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                        values = Array.Empty<VFXMapping>(),
                        parameters = Array.Empty<VFXMapping>(),
                        shaderSourceIndex = updShaderIdx,
                        model = (UnityEngine.Object)updCtx ?? initCtx,
                    });
                }

                // Task 3+: Outputs (with optional PerCameraUpdate + PerOutputSort)
                bool anyIndirect = false;
                for (int oi = 0; oi < outList.Count; oi++)
                {
                    var outCtx = outList[oi];
                    var taskType = ResolveOutputTaskType(outCtx, sysInfo.HasStrips);

                    var sortSetting = VFXSlotHelpers.GetFieldValue(outCtx, "sort", VFXAbstractParticleOutput.SortActivationMode.Auto);
                    bool frustumCull = VFXSlotHelpers.GetFieldValue(outCtx, "frustumCulling", false);
                    bool explicitIndirect = VFXSlotHelpers.GetFieldValue(outCtx, "indirectDraw", false);
                    bool wantsSort = sortSetting == VFXAbstractParticleOutput.SortActivationMode.On;
                    bool wantsPerCamera = (wantsSort || frustumCull || explicitIndirect) && !sysInfo.HasStrips;

                    int indirectCountBuf = -1;
                    int indirectReadBuf = -1;

                    if (wantsPerCamera)
                    {
                        anyIndirect = true;
                        if (wantsSort)
                        {
                            int kvpBuf = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw | GraphicsBuffer.Target.Structured, sysInfo.Capacity + 1u, 8u);
                            int sortedBuf = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw | GraphicsBuffer.Target.Structured, sysInfo.Capacity + 1u, 4u);
                            int scratchBuf = sysInfo.Capacity > 4096u
                                ? AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw | GraphicsBuffer.Target.Structured, sysInfo.Capacity + 1u, 8u)
                                : -1;

                            sysBuffers.Add(new VFXMapping($"indirectBuffer{oi}_PerCamera", kvpBuf));

                            int perCamShaderIdx = shaderSources.Count;
                            shaderSources.Add(new VFXShaderSourceDesc
                            {
                                compute = true,
                                name = $"{assetBaseName}_System{pIdx}_Out{oi}_PerCamera",
                                source = VFXShaderCodeGen.GeneratePerCameraCompute(sysInfo, isKvpSort: true, frustumCull: frustumCull, localToWorldWordOffset),
                            });

                            tasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.PerCameraUpdate,
                                buffers = new[]
                                {
                                    new VFXMapping("attributeBuffer", attrBufIdx),
                                    new VFXMapping("graphValuesBuffer", graphBufIdx),
                                    new VFXMapping("outputBuffer0", kvpBuf),
                                },
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = Array.Empty<VFXMapping>(),
                                parameters = Array.Empty<VFXMapping>(),
                                shaderSourceIndex = perCamShaderIdx,
                                model = outCtx,
                            });

                            var sortBufs = new List<VFXMapping>
                            {
                                new VFXMapping("srcBuffer", kvpBuf),
                                new VFXMapping("dstBuffer", sortedBuf),
                            };
                            if (scratchBuf >= 0) sortBufs.Add(new VFXMapping("scratchBuffer", scratchBuf));

                            tasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.PerOutputSort,
                                buffers = sortBufs.ToArray(),
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = Array.Empty<VFXMapping>(),
                                parameters = new[] { new VFXMapping("isPerCameraSort", 1) },
                                shaderSourceIndex = -1,
                                model = outCtx,
                            });

                            indirectCountBuf = kvpBuf;
                            indirectReadBuf = sortedBuf;
                        }
                        else
                        {
                            int listBuf = AddGpuBuffer(gpuBuffers, GraphicsBuffer.Target.Raw | GraphicsBuffer.Target.Structured, sysInfo.Capacity + 1u, 4u);
                            sysBuffers.Add(new VFXMapping($"indirectBuffer{oi}_PerCamera", listBuf));

                            int perCamShaderIdx = shaderSources.Count;
                            shaderSources.Add(new VFXShaderSourceDesc
                            {
                                compute = true,
                                name = $"{assetBaseName}_System{pIdx}_Out{oi}_PerCamera",
                                source = VFXShaderCodeGen.GeneratePerCameraCompute(sysInfo, isKvpSort: false, frustumCull: frustumCull, localToWorldWordOffset),
                            });

                            tasks.Add(new VFXEditorTaskDesc
                            {
                                type = EngineTaskType.PerCameraUpdate,
                                buffers = new[]
                                {
                                    new VFXMapping("attributeBuffer", attrBufIdx),
                                    new VFXMapping("graphValuesBuffer", graphBufIdx),
                                    new VFXMapping("outputBuffer0", listBuf),
                                },
                                temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                                values = Array.Empty<VFXMapping>(),
                                parameters = Array.Empty<VFXMapping>(),
                                shaderSourceIndex = perCamShaderIdx,
                                model = outCtx,
                            });

                            indirectCountBuf = listBuf;
                            indirectReadBuf = listBuf;
                        }
                    }

                    ShaderGraphVfxAsset sgAsset = null;
                    if (outCtx is VFXAbstractComposedParticleOutput comp)
                    {
                        var sh = VFXSlotHelpers.GetFieldValue(comp, "m_Shading");
                        if (sh is ParticleShadingShaderGraph sgs)
                            sgAsset = VFXSlotHelpers.GetFieldValue<ShaderGraphVfxAsset>(sgs, "shaderGraph");
                    }
                    else if (outCtx is VFXShaderGraphParticleOutput sgo)
                    {
                        sgAsset = VFXSlotHelpers.GetFieldValue<ShaderGraphVfxAsset>(sgo, "shaderGraph");
                    }

                    var rpBinder = VFXSRPLibrary.currentSRPBinder;
                    var matSettings = VFXSlotHelpers.GetFieldValue<VFXMaterialSerializedSettings>(outCtx, "m_MaterialSettings");
                    var effectiveBlendMode = outCtx.blendMode;
                    int queueOffset = 0;
                    bool castShadow = VFXSlotHelpers.GetFieldValue(outCtx, "castShadows", false);
                    if (sgAsset != null && rpBinder != null)
                    {
                        var sgBlend = rpBinder.GetBlendModeFromMaterial(sgAsset, matSettings);
                        if (outCtx.blendMode == VFXAbstractRenderedOutput.BlendMode.Opaque || sgBlend != VFXAbstractRenderedOutput.BlendMode.Opaque)
                            effectiveBlendMode = sgBlend;
                        rpBinder.TryGetQueueOffset(sgAsset, matSettings, out queueOffset);
                        if (rpBinder.TryGetCastShadowFromMaterial(sgAsset, matSettings, out bool sgShadow))
                            castShadow = sgShadow;
                    }
                    if (castShadow)
                        anyCastShadow = true;

                    string outShaderName = $"Hidden/VFX/{assetBaseName}/System {pIdx}/Output {oi}";
                    string outShaderSrc = VFXShaderCodeGen.GenerateOutputShader(
                        outShaderName,
                        sysInfo,
                        outCtx,
                        taskType,
                        sysInfo.HasStrips,
                        wantsPerCamera,
                        sgAsset,
                        effectiveBlendMode,
                        castShadow,
                        out var mainTex,
                        out var baseColor,
                        out var extraTextures,
                        out var extraColors,
                        out var extraVectors,
                        out var extraFloats);

                    s_OutputMaterialMeta.Remove(outCtx);
                    s_OutputMaterialMeta.Add(outCtx, new OutputMaterialMeta
                    {
                        MainTex = mainTex,
                        BaseColor = baseColor,
                        BlendMode = effectiveBlendMode,
                        ShaderGraphAsset = sgAsset,
                        QueueOffset = queueOffset,
                        CastShadow = castShadow,
                        ExtraTextures = extraTextures,
                        ExtraColors = extraColors,
                        ExtraVectors = extraVectors,
                        ExtraFloats = extraFloats,
                    });

                    int outShaderIdx = shaderSources.Count;
                    shaderSources.Add(new VFXShaderSourceDesc
                    {
                        compute = false,
                        name = outShaderName,
                        source = outShaderSrc,
                    });

                    var outBufs = new List<VFXMapping>
                    {
                        new VFXMapping("attributeBuffer", attrBufIdx),
                        new VFXMapping("graphValuesBuffer", graphBufIdx),
                    };
                    if (sysInfo.HasStrips && stripDataBufIdx >= 0)
                        outBufs.Add(new VFXMapping("stripDataBuffer", stripDataBufIdx));
                    if (wantsPerCamera && indirectReadBuf >= 0)
                        outBufs.Add(new VFXMapping("indirectBuffer", indirectReadBuf));

                    // Wire exposed texture parameters into output task values so MaterialPropertyBlock updates dynamically
                    var outValues = new List<VFXMapping>();
                    var outInputSlots = VFXSlotHelpers.GetInputSlots(outCtx);
                    if (outInputSlots != null)
                    {
                        var mainTexSlot = VFXSlotHelpers.FindSlotByName(outInputSlots, "mainTexture")
                            ?? VFXSlotHelpers.FindSlotByName(outInputSlots, "_MainTex")
                            ?? VFXSlotHelpers.FindSlotByName(outInputSlots, "baseColorMap");
                        if (mainTexSlot != null && TryFindParamExpr(mainTexSlot, paramSlotExprMap, out var texParam) && IsTextureValueType(texParam.valueType))
                            outValues.Add(new VFXMapping("_MainTex", texParam.exprIdx));

                        if (sgAsset != null && sgAsset.properties != null)
                        {
                            for (int pi = 0; pi < sgAsset.properties.Count; pi++)
                            {
                                var sp = sgAsset.properties[pi] as AbstractShaderProperty;
                                if (sp == null || string.IsNullOrEmpty(sp.referenceName))
                                    continue;
                                var sgSlot = VFXSlotHelpers.FindSlotByName(outInputSlots, sp.referenceName)
                                    ?? VFXSlotHelpers.FindSlotByName(outInputSlots, sp.displayName);
                                if (sgSlot != null && TryFindParamExpr(sgSlot, paramSlotExprMap, out var sgParam) && IsTextureValueType(sgParam.valueType))
                                    outValues.Add(new VFXMapping(sp.referenceName, sgParam.exprIdx));
                            }
                        }
                    }

                    int sortPrio = VFXSlotHelpers.GetFieldValue(outCtx, "vfxSystemSortPriority", 0);
                    var outParams = new List<VFXMapping>
                    {
                        new VFXMapping("sortPriority", sortPrio),
                    };
                    if (sysInfo.HasStrips)
                        outParams.Add(new VFXMapping("strips", 1));
                    if (wantsPerCamera)
                    {
                        outParams.Add(new VFXMapping("indirectDraw", 1));
                        outParams.Add(new VFXMapping("indirectIndex", indirectCountBuf));
                    }
                    if (taskType == VFXTaskType.ParticleMeshOutput)
                    {
                        var meshSlot = VFXSlotHelpers.FindSlotByName(outInputSlots, "mesh");
                        int meshExpr;
                        if (meshSlot != null && TryFindParamExpr(meshSlot, paramSlotExprMap, out var meshParam) && meshParam.valueType == VFXValueType.Mesh)
                            meshExpr = meshParam.exprIdx;
                        else
                            meshExpr = sheet.AddValue(VFXValueType.Mesh, meshSlot != null ? VFXSlotHelpers.ReadMesh(meshSlot) : null);
                        outParams.Add(new VFXMapping("mesh", meshExpr));
                        int maskExpr = sheet.AddValue(VFXValueType.Uint32, 0xFFFFFFFFu);
                        outParams.Add(new VFXMapping("subMeshMask", maskExpr));
                    }

                    tasks.Add(new VFXEditorTaskDesc
                    {
                        type = (EngineTaskType)(int)taskType,
                        buffers = outBufs.ToArray(),
                        temporaryBuffers = Array.Empty<VFXMappingTemporary>(),
                        values = outValues.ToArray(),
                        parameters = outParams.ToArray(),
                        shaderSourceIndex = outShaderIdx,
                        model = outCtx,
                    });
                }

                // System values: bounds + strip counts + graphValuesOffset marker + graph value expressions
                var sysValues = new List<VFXMapping>();
                if (initCtx != null)
                {
                    var initSlots = VFXSlotHelpers.GetInputSlots(initCtx);
                    var boundsSlot = VFXSlotHelpers.FindSlotByName(initSlots, "bounds");
                    var padSlot = VFXSlotHelpers.FindSlotByName(initSlots, "boundsPadding");
                    Vector3 bCenter = Vector3.zero;
                    Vector3 bSize = new Vector3(2f, 2f, 2f);
                    if (boundsSlot != null && VFXSlotHelpers.ResolveValue(boundsSlot) is AABox ab)
                    {
                        bCenter = ab.center;
                        bSize = ab.size;
                    }
                    Vector3 bPad = padSlot != null ? VFXSlotHelpers.ReadVector3(padSlot, Vector3.zero) : Vector3.zero;
                    sysValues.Add(new VFXMapping("bounds_center", sheet.AddValue(VFXValueType.Float3, bCenter)));
                    sysValues.Add(new VFXMapping("bounds_size", sheet.AddValue(VFXValueType.Float3, bSize)));
                    sysValues.Add(new VFXMapping("boundsPadding", sheet.AddValue(VFXValueType.Float3, bPad)));
                }
                if (sysInfo.HasStrips)
                {
                    sysValues.Add(new VFXMapping("stripCount", (int)sysInfo.StripCapacity));
                    sysValues.Add(new VFXMapping("particlePerStripCount", (int)sysInfo.ParticlePerStripCount));
                }

                int graphValuesStartIdx = sysValues.Count + 1;
                sysValues.Add(new VFXMapping("graphValuesOffset", graphValuesStartIdx));
                for (int gi = 0; gi < graphValueExprs.Count; gi++)
                    sysValues.Add(new VFXMapping($"gv_{gi}", graphValueExprs[gi]));

                VFXSystemFlag flags = VFXSystemFlag.SystemHasAttributeBuffer;
                if (sysInfo.HasKill) flags |= VFXSystemFlag.SystemHasKill;
                if (sysInfo.HasStrips) flags |= VFXSystemFlag.SystemHasStrips;
                if (anyIndirect) flags |= VFXSystemFlag.SystemHasIndirectBuffer;
                if (sysInfo.WorldSpace) flags |= VFXSystemFlag.SystemInWorldSpace;
                if (sysInfo.ComputesBounds) flags |= VFXSystemFlag.SystemNeedsComputeBounds | VFXSystemFlag.SystemAutomaticBounds;

                pdataToSystemIdx[pdata] = (uint)systems.Count;
                systems.Add(new VFXEditorSystemDesc
                {
                    type = VFXSystemType.Particle,
                    flags = flags,
                    capacity = sysInfo.Capacity,
                    layer = layerCounter++,
                    name = $"System_{pIdx}",
                    buffers = sysBuffers.ToArray(),
                    values = sysValues.ToArray(),
                    tasks = tasks.ToArray(),
                    instanceSplitDescs = Array.Empty<VFXInstanceSplitDesc>(),
                });
            }

            // 4. Emit OutputEvent systems (layer = layerCounter++)
            for (int oi = 0; oi < outputEvents.Count; oi++)
            {
                var oe = outputEvents[oi];
                string evName = VFXSlotHelpers.GetFieldValue<string>(oe, "eventName", "OnOutputEvent");
                if (string.IsNullOrEmpty(evName)) evName = "OnOutputEvent";
                var oeBufs = new List<VFXMapping>();
                foreach (var sp in FindLinkedSpawners(oe))
                {
                    if (spawnerToCpuBuf.TryGetValue(sp, out int cpuIdx))
                        oeBufs.Add(new VFXMapping("spawner_input", cpuIdx));
                }
                systems.Add(new VFXEditorSystemDesc
                {
                    type = VFXSystemType.OutputEvent,
                    flags = VFXSystemFlag.SystemDefault,
                    capacity = 0u,
                    layer = layerCounter++,
                    name = evName,
                    buffers = oeBufs.ToArray(),
                    values = Array.Empty<VFXMapping>(),
                    tasks = Array.Empty<VFXEditorTaskDesc>(),
                    instanceSplitDescs = Array.Empty<VFXInstanceSplitDesc>(),
                });
            }

            // 6. Build Event Descriptors (OnPlay, OnStop, and custom VFXBasicEvent nodes)
            var eventMap = new Dictionary<int, (string name, List<uint> start, List<uint> stop, List<uint> init)>();

            (string name, List<uint> start, List<uint> stop, List<uint> init) GetOrCreateEvent(string evName)
            {
                if (string.IsNullOrEmpty(evName)) evName = "OnPlay";
                int id = Shader.PropertyToID(evName);
                if (!eventMap.TryGetValue(id, out var entry))
                {
                    entry = (evName, new List<uint>(), new List<uint>(), new List<uint>());
                    eventMap[id] = entry;
                }
                return entry;
            }

            // Always ensure OnPlay and OnStop exist
            var onPlay = GetOrCreateEvent("OnPlay");
            var onStop = GetOrCreateEvent("OnStop");

            // Wire explicit VFXBasicEvent nodes
            var spawnersWithStartLink = new HashSet<VFXBasicSpawner>();
            var spawnersWithStopLink = new HashSet<VFXBasicSpawner>();

            foreach (var ev in events)
            {
                string evName = VFXSlotHelpers.GetFieldValue<string>(ev, "eventName", "OnPlay");
                if (string.IsNullOrEmpty(evName)) evName = "OnPlay";
                var entry = GetOrCreateEvent(evName);

                var outFlow = VFXSlotHelpers.GetFieldValue<VFXContextSlot[]>(ev, "m_OutputFlowSlot");
                if (outFlow != null)
                {
                    for (int fi = 0; fi < outFlow.Length; fi++)
                    {
                        var links = outFlow[fi]?.link;
                        if (links == null) continue;
                        for (int li = 0; li < links.Count; li++)
                        {
                            var targetCtx = links[li]?.context;
                            int targetSlot = links[li]?.slotIndex ?? 0;
                            if (targetCtx is VFXBasicSpawner targetSpawner && spawnerToSystemIdx.TryGetValue(targetSpawner, out uint spSysIdx))
                            {
                                if (targetSlot == 0)
                                {
                                    if (!entry.start.Contains(spSysIdx)) entry.start.Add(spSysIdx);
                                    spawnersWithStartLink.Add(targetSpawner);
                                }
                                else if (targetSlot == 1)
                                {
                                    if (!entry.stop.Contains(spSysIdx)) entry.stop.Add(spSysIdx);
                                    spawnersWithStopLink.Add(targetSpawner);
                                }
                            }
                            else if (targetCtx is VFXBasicInitialize targetInit)
                            {
                                var pdata = VFXSlotHelpers.GetFieldValue<VFXData>(targetInit, "m_Data") as VFXDataParticle;
                                if (pdata != null && pdataToSystemIdx.TryGetValue(pdata, out uint pSysIdx))
                                {
                                    if (!entry.init.Contains(pSysIdx)) entry.init.Add(pSysIdx);
                                }
                            }
                        }
                    }
                }
            }

            // Also inspect each spawner's m_InputFlowSlot in case flow edges are stored on the receiving side
            foreach (var sp in spawners)
            {
                if (!spawnerToSystemIdx.TryGetValue(sp, out uint spSysIdx))
                    continue;

                var inFlow = VFXSlotHelpers.GetFieldValue<VFXContextSlot[]>(sp, "m_InputFlowSlot");
                if (inFlow != null)
                {
                    for (int slotIdx = 0; slotIdx < inFlow.Length && slotIdx < 2; slotIdx++)
                    {
                        var links = inFlow[slotIdx]?.link;
                        if (links == null || links.Count == 0)
                            continue;
                        for (int li = 0; li < links.Count; li++)
                        {
                            if (links[li]?.context is VFXBasicEvent srcEv)
                            {
                                string evName = VFXSlotHelpers.GetFieldValue<string>(srcEv, "eventName", "OnPlay");
                                if (string.IsNullOrEmpty(evName)) evName = "OnPlay";
                                var entry = GetOrCreateEvent(evName);
                                if (slotIdx == 0)
                                {
                                    if (!entry.start.Contains(spSysIdx)) entry.start.Add(spSysIdx);
                                    spawnersWithStartLink.Add(sp);
                                }
                                else
                                {
                                    if (!entry.stop.Contains(spSysIdx)) entry.stop.Add(spSysIdx);
                                    spawnersWithStopLink.Add(sp);
                                }
                            }
                            else if (links[li]?.context is VFXBasicSpawner)
                            {
                                if (slotIdx == 0)
                                    spawnersWithStartLink.Add(sp);
                                else
                                    spawnersWithStopLink.Add(sp);
                            }
                        }
                    }
                }

                // Spawners with no explicit Start/Stop links are driven by OnPlay / OnStop
                if (!spawnersWithStartLink.Contains(sp) && !onPlay.start.Contains(spSysIdx))
                    onPlay.start.Add(spSysIdx);
                if (!spawnersWithStopLink.Contains(sp) && !onStop.stop.Contains(spSysIdx))
                    onStop.stop.Add(spSysIdx);
            }

            var eventDescs = new List<VFXEventDesc>(eventMap.Count);
            foreach (var kv in eventMap)
            {
                eventDescs.Add(new VFXEventDesc
                {
                    name = kv.Value.name,
                    startSystems = kv.Value.start.ToArray(),
                    stopSystems = kv.Value.stop.ToArray(),
                    initSystems = kv.Value.init.ToArray(),
                });
            }

            resource.SetRuntimeData(
                sheet.Build(),
                systems.ToArray(),
                eventDescs.ToArray(),
                gpuBuffers.ToArray(),
                cpuBuffers.ToArray(),
                Array.Empty<VFXTemporaryGPUBufferDesc>(),
                shaderSources.ToArray(),
                anyCastShadow ? ShadowCastingMode.On : ShadowCastingMode.Off,
                MotionVectorGenerationMode.ForceNoMotion,
                VFXInstancingDisabledReason.None,
                CompiledFormatVersion);
        }

        private static void RegisterExposedSlotRecursive(
            SheetBuilder sheet,
            VFXSlot slot,
            string prefix,
            VFXSpace space,
            Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> slotExprMap)
        {
            var t = VFXSlotHelpers.GetSlotPropertyType(slot);
            var vt = VFXSlotHelpers.ClrTypeToVFXValueType(t);
            if (vt != VFXValueType.None)
            {
                object val = VFXSlotHelpers.ExtractSlotValue(slot);
                int idx = AddExposedTyped(sheet, prefix, vt, val, space);
                if (idx >= 0)
                    slotExprMap[slot] = (idx, vt);
                return;
            }

            var subSlots = VFXSlotHelpers.GetChildren(slot);
            if (subSlots != null && subSlots.Count > 0)
            {
                for (int i = 0; i < subSlots.Count; i++)
                {
                    if (subSlots[i] is VFXSlot childSlot)
                    {
                        string cname = VFXSlotHelpers.GetSlotPropertyName(childSlot);
                        string fullName = string.IsNullOrEmpty(cname) ? prefix : $"{prefix}_{cname}";
                        RegisterExposedSlotRecursive(sheet, childSlot, fullName, space, slotExprMap);
                    }
                }
            }
        }

        private static int AddExposedTyped(SheetBuilder sheet, string name, VFXValueType vt, object val, VFXSpace space)
        {
            switch (vt)
            {
                case VFXValueType.Float: return sheet.AddExposed(name, vt, val is float f ? f : 0f, space);
                case VFXValueType.Float2: return sheet.AddExposed(name, vt, val is Vector2 v2 ? v2 : Vector2.zero, space);
                case VFXValueType.Float3:
                    if (val is Vector3 v3) return sheet.AddExposed(name, vt, v3, space);
                    if (val is Position p) return sheet.AddExposed(name, vt, p.position, space);
                    if (val is Vector vec) return sheet.AddExposed(name, vt, vec.vector, space);
                    if (val is DirectionType dir) return sheet.AddExposed(name, vt, dir.direction, space);
                    return sheet.AddExposed(name, vt, Vector3.zero, space);
                case VFXValueType.Float4:
                    if (val is Vector4 v4) return sheet.AddExposed(name, vt, v4, space);
                    if (val is Color c) return sheet.AddExposed(name, vt, new Vector4(c.r, c.g, c.b, c.a), space);
                    return sheet.AddExposed(name, vt, Vector4.zero, space);
                case VFXValueType.Int32: return sheet.AddExposed(name, vt, val is int iv ? iv : 0, space);
                case VFXValueType.Uint32: return sheet.AddExposed(name, vt, val is uint uv ? uv : 0u, space);
                case VFXValueType.Boolean: return sheet.AddExposed(name, vt, val is bool bv && bv, space);
                case VFXValueType.Matrix4x4: return sheet.AddExposed(name, vt, val is Matrix4x4 m ? m : Matrix4x4.identity, space);
                case VFXValueType.Texture2D:
                case VFXValueType.Texture2DArray:
                case VFXValueType.Texture3D:
                case VFXValueType.TextureCube:
                case VFXValueType.TextureCubeArray:
                    return sheet.AddExposed<Texture>(name, vt, val as Texture, space);
                case VFXValueType.Curve:
                    return sheet.AddExposed(name, vt, val as AnimationCurve ?? AnimationCurve.Linear(0f, 0f, 1f, 1f), space);
                case VFXValueType.ColorGradient:
                    return sheet.AddExposed(name, vt, val as Gradient ?? new Gradient(), space);
                case VFXValueType.Mesh:
                    return sheet.AddExposed<Mesh>(name, vt, val as Mesh, space);
                case VFXValueType.SkinnedMeshRenderer:
                    return sheet.AddExposed<SkinnedMeshRenderer>(name, vt, val as SkinnedMeshRenderer, space);
                case VFXValueType.Buffer:
                    return sheet.AddExposed<GraphicsBuffer>(name, vt, val as GraphicsBuffer, space);
                default:
                    return -1;
            }
        }

        private static int AddGpuBuffer(List<VFXGPUBufferDesc> list, GraphicsBuffer.Target target, uint count, uint stride)
        {
            return AddGpuBufferWithLayout(list, target, count, stride, Array.Empty<VFXLayoutElementDesc>());
        }

        private static int AddGpuBufferWithLayout(
            List<VFXGPUBufferDesc> list,
            GraphicsBuffer.Target target,
            uint count,
            uint stride,
            VFXLayoutElementDesc[] layout)
        {
            int idx = list.Count;
            list.Add(new VFXGPUBufferDesc
            {
                layout = layout ?? Array.Empty<VFXLayoutElementDesc>(),
                capacity = count,
                target = target,
                size = count,
                stride = stride,
                mode = ComputeBufferMode.Immutable,
            });
            return idx;
        }

        private static VFXLayoutElementDesc[] BuildEventAttributeLayout(
            VFXGraph graph,
            List<VFXModel> children,
            out VFXCPUBufferData initialData,
            out Dictionary<string, (int wordOffset, VFXValueType valueType)> offsets,
            out int totalWords)
        {
            var elements = new List<(string name, VFXValueType type, Action<VFXCPUBufferData> pushInit)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            void AddAttr(string name, VFXValueType type, Action<VFXCPUBufferData> pushInit)
            {
                if (string.IsNullOrEmpty(name) || !seen.Add(name))
                    return;
                elements.Add((name, type, pushInit));
            }

            // spawnCount MUST be first at word offset 0
            AddAttr("spawnCount", VFXValueType.Float, d => d.PushFloat(0f));
            AddAttr("position", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("velocity", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("color", VFXValueType.Float3, d => { d.PushFloat(1f); d.PushFloat(1f); d.PushFloat(1f); });
            AddAttr("alpha", VFXValueType.Float, d => d.PushFloat(1f));
            AddAttr("size", VFXValueType.Float, d => d.PushFloat(0.1f));
            AddAttr("scale", VFXValueType.Float3, d => { d.PushFloat(1f); d.PushFloat(1f); d.PushFloat(1f); });
            AddAttr("angle", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("lifetime", VFXValueType.Float, d => d.PushFloat(1f));
            AddAttr("age", VFXValueType.Float, d => d.PushFloat(0f));
            AddAttr("seed", VFXValueType.Uint32, d => d.PushUInt(0u));
            AddAttr("alive", VFXValueType.Boolean, d => d.PushBool(true));
            AddAttr("stripIndex", VFXValueType.Uint32, d => d.PushUInt(0u));
            AddAttr("oldPosition", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("spawnTime", VFXValueType.Float, d => d.PushFloat(0f));
            AddAttr("pivot", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("texIndex", VFXValueType.Float, d => d.PushFloat(0f));
            AddAttr("axisX", VFXValueType.Float3, d => { d.PushFloat(1f); d.PushFloat(0f); d.PushFloat(0f); });
            AddAttr("axisY", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(1f); d.PushFloat(0f); });
            AddAttr("axisZ", VFXValueType.Float3, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(1f); });
            AddAttr("particleId", VFXValueType.Uint32, d => d.PushUInt(0u));

            // Add any custom attributes declared on VFXGraph
            var customAttrs = VFXSlotHelpers.GetFieldValue<List<VFXCustomAttributeDescriptor>>(graph, "m_CustomAttributes");
            if (customAttrs != null)
            {
                for (int i = 0; i < customAttrs.Count; i++)
                {
                    var ca = customAttrs[i];
                    if (ca == null) continue;
                    string aname = VFXSlotHelpers.GetFieldValue<string>(ca, "m_AttributeName", string.Empty);
                    int sig = Convert.ToInt32(VFXSlotHelpers.GetFieldValue<CustomAttributeUtility.Signature>(ca, "m_Type", CustomAttributeUtility.Signature.Default));
                    var vt = SignatureToValueType(sig);
                    AddDefaultEventAttr(aname, vt, AddAttr);
                }
            }

            bool IsRegisteredVectorComponent(string attrName)
            {
                if (string.IsNullOrEmpty(attrName) || attrName.Length <= 1)
                    return false;
                char last = attrName[attrName.Length - 1];
                if (last != 'X' && last != 'Y' && last != 'Z')
                    return false;
                string baseName = attrName.Substring(0, attrName.Length - 1);
                for (int ei = 0; ei < elements.Count; ei++)
                {
                    if (string.Equals(elements[ei].name, baseName, StringComparison.Ordinal)
                        && (elements[ei].type == VFXValueType.Float3 || elements[ei].type == VFXValueType.Float4))
                        return true;
                }
                return false;
            }

            // Scan spawner SetAttribute and init SetAttribute(Source) blocks for any additional attributes
            for (int ci = 0; ci < children.Count; ci++)
            {
                var ctxChildren = VFXSlotHelpers.GetChildren(children[ci]);
                if (ctxChildren == null) continue;
                for (int bi = 0; bi < ctxChildren.Count; bi++)
                {
                    if (ctxChildren[bi] is VFXSpawnerSetAttribute ssa && !string.IsNullOrEmpty(ssa.attribute))
                    {
                        if (IsRegisteredVectorComponent(ssa.attribute))
                            continue;
                        var ins = VFXSlotHelpers.GetInputSlots(ssa);
                        var vt = ins != null && ins.Count > 0
                            ? VFXSlotHelpers.ClrTypeToVFXValueType(VFXSlotHelpers.GetSlotPropertyType(ins[0]))
                            : VFXValueType.Float;
                        if (vt == VFXValueType.None) vt = VFXValueType.Float;
                        AddDefaultEventAttr(ssa.attribute, vt, AddAttr);
                    }
                    else if (ctxChildren[bi] is SetAttribute sa && sa.Source == SetAttribute.ValueSource.Source && !string.IsNullOrEmpty(sa.attribute))
                    {
                        if (IsRegisteredVectorComponent(sa.attribute))
                            continue;
                        AddDefaultEventAttr(sa.attribute, VFXValueType.Float, AddAttr);
                    }
                }
            }

            totalWords = 0;
            for (int i = 0; i < elements.Count; i++)
                totalWords += Math.Max(1, GetGraphValueWordCount(elements[i].type));

            initialData = new VFXCPUBufferData();
            offsets = new Dictionary<string, (int, VFXValueType)>(elements.Count, StringComparer.Ordinal);
            var layout = new VFXLayoutElementDesc[elements.Count];
            int wordCursor = 0;
            for (int i = 0; i < elements.Count; i++)
            {
                var e = elements[i];
                offsets[e.name] = (wordCursor, e.type);
                layout[i] = new VFXLayoutElementDesc
                {
                    name = e.name,
                    type = e.type,
                    offset = new VFXLayoutOffset
                    {
                        bucket = 0u,
                        structure = (uint)totalWords,
                        element = (uint)wordCursor,
                    },
                };
                e.pushInit(initialData);
                wordCursor += Math.Max(1, GetGraphValueWordCount(e.type));
            }
            return layout;
        }

        private static VFXValueType SignatureToValueType(int sig)
        {
            switch (sig)
            {
                case 1: return VFXValueType.Float2;
                case 2: return VFXValueType.Float3;
                case 3: return VFXValueType.Float4;
                case 4: return VFXValueType.Boolean;
                case 5: return VFXValueType.Uint32;
                case 6: return VFXValueType.Int32;
                default: return VFXValueType.Float;
            }
        }

        private static void AddDefaultEventAttr(
            string name,
            VFXValueType vt,
            Action<string, VFXValueType, Action<VFXCPUBufferData>> add)
        {
            switch (vt)
            {
                case VFXValueType.Float2:
                    add(name, vt, d => { d.PushFloat(0f); d.PushFloat(0f); });
                    break;
                case VFXValueType.Float3:
                    add(name, vt, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
                    break;
                case VFXValueType.Float4:
                    add(name, vt, d => { d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); d.PushFloat(0f); });
                    break;
                case VFXValueType.Int32:
                    add(name, vt, d => d.PushInt(0));
                    break;
                case VFXValueType.Uint32:
                    add(name, vt, d => d.PushUInt(0u));
                    break;
                case VFXValueType.Boolean:
                    add(name, vt, d => d.PushBool(false));
                    break;
                case VFXValueType.Matrix4x4:
                    add(name, vt, d => { for (int k = 0; k < 16; k++) d.PushFloat(k % 5 == 0 ? 1f : 0f); });
                    break;
                default:
                    add(name, VFXValueType.Float, d => d.PushFloat(0f));
                    break;
            }
        }

        private static MonoScript ResolveCustomSpawnerScript(VFXSpawnerCustomWrapper custom)
        {
            var script = VFXSlotHelpers.GetFieldValue<MonoScript>(custom, "m_customScript");
            if (script != null)
                return script;

            var customType = VFXSlotHelpers.GetFieldValue<SerializableType>(custom, "m_customType");
            var t = customType?.Type;
            if (t != null && typeof(VFXSpawnerCallbacks).IsAssignableFrom(t) && !t.IsAbstract)
            {
                var tmp = ScriptableObject.CreateInstance(t);
                if (tmp != null)
                {
                    try
                    {
                        return MonoScript.FromScriptableObject(tmp);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(tmp);
                    }
                }
            }
            return null;
        }

        private static VFXSlot FindSlotByNameIgnoreCase(List<VFXSlot> slots, params string[] names)
        {
            if (slots == null || names == null) return null;
            for (int n = 0; n < names.Length; n++)
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    if (string.Equals(VFXSlotHelpers.GetSlotPropertyName(slots[i]), names[n], StringComparison.OrdinalIgnoreCase))
                        return slots[i];
                }
            }
            return null;
        }

        private static VFXMapping[] BuildSpawnerLoopValues(
            VFXBasicSpawner sp,
            SheetBuilder sheet,
            ExpressionCompiler exprCompiler)
        {
            var spInputs = VFXSlotHelpers.GetInputSlots(sp);
            var vals = new List<VFXMapping>();
            var ranges = new List<(int start, int end)>();

            var durMode = VFXSlotHelpers.GetFieldValue(sp, "loopDuration", VFXBasicSpawner.LoopMode.Infinite);
            if (durMode != VFXBasicSpawner.LoopMode.Infinite)
            {
                var slot = FindSlotByNameIgnoreCase(spInputs, "LoopDuration", "duration");
                if (durMode == VFXBasicSpawner.LoopMode.Random)
                {
                    var range = ReadRange(slot, 1f);
                    int rStart = sheet.Expressions.Count;
                    int rand = sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    int minE = sheet.AddValue(VFXValueType.Float, range.x);
                    int diffE = sheet.AddValue(VFXValueType.Float, range.y - range.x);
                    int mulE = sheet.AddOp(VFXExpressionOperation.Mul, rand, diffE, 0, (int)VFXValueType.Float);
                    int addE = sheet.AddOp(VFXExpressionOperation.Add, minE, mulE, 0, (int)VFXValueType.Float);
                    int rEnd = sheet.Expressions.Count;
                    vals.Add(new VFXMapping("LoopDuration", addE));
                    ranges.Add((rStart, rEnd));
                }
                else
                {
                    int expr = TryResolveFloatExpr(slot, exprCompiler)
                        ?? sheet.AddValue(VFXValueType.Float, slot != null ? VFXSlotHelpers.ReadFloat(slot, 1f) : 1f);
                    vals.Add(new VFXMapping("LoopDuration", expr));
                }
            }

            var cntMode = VFXSlotHelpers.GetFieldValue(sp, "loopCount", VFXBasicSpawner.LoopMode.Infinite);
            if (cntMode != VFXBasicSpawner.LoopMode.Infinite)
            {
                var slot = FindSlotByNameIgnoreCase(spInputs, "LoopCount", "count");
                if (cntMode == VFXBasicSpawner.LoopMode.Random)
                {
                    var range = ReadRange(slot, 1f);
                    int rStart = sheet.Expressions.Count;
                    int rand = sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    int minE = sheet.AddValue(VFXValueType.Float, range.x);
                    int diffE = sheet.AddValue(VFXValueType.Float, range.y - range.x);
                    int mulE = sheet.AddOp(VFXExpressionOperation.Mul, rand, diffE, 0, (int)VFXValueType.Float);
                    int addE = sheet.AddOp(VFXExpressionOperation.Add, minE, mulE, 0, (int)VFXValueType.Float);
                    int rndE = sheet.AddOp(VFXExpressionOperation.Round, addE, 0, 0, (int)VFXValueType.Float);
                    int intE = sheet.AddOp(VFXExpressionOperation.CastFloatToInt, rndE);
                    int rEnd = sheet.Expressions.Count;
                    vals.Add(new VFXMapping("LoopCount", intE));
                    ranges.Add((rStart, rEnd));
                }
                else
                {
                    int expr;
                    if (exprCompiler.TryCompileLinkedSlot(slot, out var found))
                    {
                        expr = found.valueType == VFXValueType.Int32
                            ? found.exprIdx
                            : (found.valueType == VFXValueType.Uint32
                                ? sheet.AddOp(VFXExpressionOperation.CastUintToInt, found.exprIdx)
                                : sheet.AddOp(VFXExpressionOperation.CastFloatToInt, found.exprIdx));
                    }
                    else
                    {
                        expr = sheet.AddValue(VFXValueType.Int32, slot != null ? VFXSlotHelpers.ReadInt(slot, 1) : 1);
                    }
                    vals.Add(new VFXMapping("LoopCount", expr));
                }
            }

            var beforeMode = VFXSlotHelpers.GetFieldValue(sp, "delayBeforeLoop", VFXBasicSpawner.DelayMode.None);
            if (beforeMode != VFXBasicSpawner.DelayMode.None)
            {
                var slot = FindSlotByNameIgnoreCase(spInputs, "DelayBeforeLoop", "delay");
                if (beforeMode == VFXBasicSpawner.DelayMode.Random)
                {
                    var range = ReadRange(slot, 0f);
                    int rStart = sheet.Expressions.Count;
                    int rand = sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    int minE = sheet.AddValue(VFXValueType.Float, range.x);
                    int diffE = sheet.AddValue(VFXValueType.Float, range.y - range.x);
                    int mulE = sheet.AddOp(VFXExpressionOperation.Mul, rand, diffE, 0, (int)VFXValueType.Float);
                    int addE = sheet.AddOp(VFXExpressionOperation.Add, minE, mulE, 0, (int)VFXValueType.Float);
                    int rEnd = sheet.Expressions.Count;
                    vals.Add(new VFXMapping("DelayBeforeLoop", addE));
                    ranges.Add((rStart, rEnd));
                }
                else
                {
                    int expr = TryResolveFloatExpr(slot, exprCompiler)
                        ?? sheet.AddValue(VFXValueType.Float, slot != null ? VFXSlotHelpers.ReadFloat(slot, 0f) : 0f);
                    vals.Add(new VFXMapping("DelayBeforeLoop", expr));
                }
            }

            var afterMode = VFXSlotHelpers.GetFieldValue(sp, "delayAfterLoop", VFXBasicSpawner.DelayMode.None);
            if (afterMode != VFXBasicSpawner.DelayMode.None)
            {
                var slot = FindSlotByNameIgnoreCase(spInputs, "DelayAfterLoop");
                if (afterMode == VFXBasicSpawner.DelayMode.Random)
                {
                    var range = ReadRange(slot, 0f);
                    int rStart = sheet.Expressions.Count;
                    int rand = sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    int minE = sheet.AddValue(VFXValueType.Float, range.x);
                    int diffE = sheet.AddValue(VFXValueType.Float, range.y - range.x);
                    int mulE = sheet.AddOp(VFXExpressionOperation.Mul, rand, diffE, 0, (int)VFXValueType.Float);
                    int addE = sheet.AddOp(VFXExpressionOperation.Add, minE, mulE, 0, (int)VFXValueType.Float);
                    int rEnd = sheet.Expressions.Count;
                    vals.Add(new VFXMapping("DelayAfterLoop", addE));
                    ranges.Add((rStart, rEnd));
                }
                else
                {
                    int expr = TryResolveFloatExpr(slot, exprCompiler)
                        ?? sheet.AddValue(VFXValueType.Float, slot != null ? VFXSlotHelpers.ReadFloat(slot, 0f) : 0f);
                    vals.Add(new VFXMapping("DelayAfterLoop", expr));
                }
            }

            for (int ri = 0; ri < ranges.Count; ri++)
            {
                char tag = (char)('a' + ri);
                vals.Add(new VFXMapping($"start_{tag}", ranges[ri].start));
                vals.Add(new VFXMapping($"end_{tag}", ranges[ri].end));
            }

            return vals.Count > 0 ? vals.ToArray() : Array.Empty<VFXMapping>();
        }

        private static int ResolveSpawnerAttributeValueExpr(
            SheetBuilder sheet,
            VFXSlot slot,
            VFXValueType targetType,
            ExpressionCompiler exprCompiler)
        {
            if (exprCompiler.TryCompileLinkedSlot(slot, out var found) && found.valueType == targetType)
                return found.exprIdx;

            switch (targetType)
            {
                case VFXValueType.Float: return sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(slot, 0f));
                case VFXValueType.Float2: return sheet.AddValue(VFXValueType.Float2, VFXSlotHelpers.ReadVector2(slot, Vector2.zero));
                case VFXValueType.Float3: return sheet.AddValue(VFXValueType.Float3, VFXSlotHelpers.ReadVector3(slot, Vector3.zero));
                case VFXValueType.Float4: return sheet.AddValue(VFXValueType.Float4, VFXSlotHelpers.ReadVector4(slot, Vector4.zero));
                case VFXValueType.Int32: return sheet.AddValue(VFXValueType.Int32, VFXSlotHelpers.ReadInt(slot, 0));
                case VFXValueType.Uint32: return sheet.AddValue(VFXValueType.Uint32, VFXSlotHelpers.ReadUInt(slot, 0u));
                case VFXValueType.Boolean: return sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(slot, 0f) != 0f);
                default: return -1;
            }
        }

        private static bool HasLifetimeOrKill(VFXBasicInitialize initCtx, VFXBasicUpdate updCtx)
        {
            if (CheckContextHasLifetimeOrKill(initCtx)) return true;
            if (CheckContextHasLifetimeOrKill(updCtx)) return true;
            return false;
        }

        private static bool CheckContextHasLifetimeOrKill(VFXContext ctx)
        {
            var children = VFXSlotHelpers.GetChildren(ctx);
            if (children == null) return false;
            foreach (var ch in children)
            {
                if (ch is VFXBlock blk && !VFXSlotHelpers.IsBlockEnabled(blk, out _))
                    continue;
                if (ch is SetAttribute sa && (sa.attribute == "lifetime" || sa.attribute == "alive"))
                    return true;
                if (ch is CollisionBase cb && cb.behavior == CollisionBase.Behavior.Kill)
                    return true;
                if (ch != null && ch.GetType().Name.Contains("Kill"))
                    return true;
            }
            return false;
        }

        private static void CollectBakedCurvesAndGradients(
            VFXContext ctx,
            SheetBuilder sheet,
            VFXShaderCodeGen.SystemCompileInfo sys,
            Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> paramSlotExprMap,
            Func<int, int, int> addGraphVal)
        {
            var children = VFXSlotHelpers.GetChildren(ctx);
            if (children == null) return;
            foreach (var ch in children)
            {
                if (ch is VFXBlock blk && !VFXSlotHelpers.IsBlockEnabled(blk, out _))
                    continue;
                if (ch is ColorOverLife)
                {
                    var inputs = VFXSlotHelpers.GetInputSlots(ch);
                    if (inputs == null || inputs.Count == 0) continue;
                    var gradSlot = VFXSlotHelpers.FindSlotByName(inputs, "gradient") ?? inputs[0];
                    if (gradSlot == null) continue;
                    int gradValExpr;
                    if (TryFindParamExpr(gradSlot, paramSlotExprMap, out var found) && found.valueType == VFXValueType.ColorGradient)
                    {
                        gradValExpr = found.exprIdx;
                    }
                    else
                    {
                        var grad = VFXSlotHelpers.ReadGradient(gradSlot) ?? new Gradient();
                        gradValExpr = sheet.AddValue(VFXValueType.ColorGradient, grad);
                    }
                    int bakeExpr = sheet.AddOp(VFXExpressionOperation.BakeGradient, gradValExpr);
                    int wordOff = addGraphVal(bakeExpr, 3);
                    sys.BakedGradientWordOffsets[gradSlot] = wordOff;
                    continue;
                }
                if (ch == null || ch.GetType().Name != "AttributeFromCurve") continue;
                var afcInputs = VFXSlotHelpers.GetInputSlots(ch);
                if (afcInputs == null || afcInputs.Count == 0 || afcInputs[0] == null) continue;
                var slot0 = afcInputs[0];
                var slotType = VFXSlotHelpers.GetSlotPropertyType(slot0);
                if (slotType == typeof(Gradient) || VFXSlotHelpers.ReadGradient(slot0) != null)
                {
                    int gradValExpr;
                    if (TryFindParamExpr(slot0, paramSlotExprMap, out var foundG) && foundG.valueType == VFXValueType.ColorGradient)
                        gradValExpr = foundG.exprIdx;
                    else
                        gradValExpr = sheet.AddValue(VFXValueType.ColorGradient, VFXSlotHelpers.ReadGradient(slot0) ?? new Gradient());
                    int bakeExprG = sheet.AddOp(VFXExpressionOperation.BakeGradient, gradValExpr);
                    sys.BakedGradientWordOffsets[slot0] = addGraphVal(bakeExprG, 3);
                    continue;
                }
                int curveValExpr;
                if (TryFindParamExpr(slot0, paramSlotExprMap, out var foundC) && foundC.valueType == VFXValueType.Curve)
                {
                    curveValExpr = foundC.exprIdx;
                }
                else
                {
                    var curve = VFXSlotHelpers.ReadCurve(slot0) ?? AnimationCurve.Linear(0f, 0f, 1f, 1f);
                    curveValExpr = sheet.AddValue(VFXValueType.Curve, curve);
                }
                int bakeExprC = sheet.AddOp(VFXExpressionOperation.BakeCurve, curveValExpr);
                int wordOffC = addGraphVal(bakeExprC, 4);
                sys.BakedCurveWordOffsets[slot0] = wordOffC;
            }
        }

        private static void CollectDynamicParamBindings(
            VFXContext ctx,
            VFXShaderCodeGen.SystemCompileInfo sys,
            ExpressionCompiler exprCompiler,
            Func<int, int, int> addGraphVal)
        {
            if (ctx == null || exprCompiler == null)
                return;

            BindInputSlotsRecursive(VFXSlotHelpers.GetInputSlots(ctx), sys, exprCompiler, addGraphVal);

            var children = VFXSlotHelpers.GetChildren(ctx);
            if (children == null) return;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is VFXBlock blk && VFXSlotHelpers.IsBlockEnabled(blk, out var dynActSlot))
                {
                    if (dynActSlot != null)
                        BindSlotRecursive(dynActSlot, sys, exprCompiler, addGraphVal);
                    BindInputSlotsRecursive(VFXSlotHelpers.GetInputSlots(blk), sys, exprCompiler, addGraphVal);
                }
            }
        }

        private static void BindInputSlotsRecursive(
            List<VFXSlot> slots,
            VFXShaderCodeGen.SystemCompileInfo sys,
            ExpressionCompiler exprCompiler,
            Func<int, int, int> addGraphVal)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Count; i++)
                BindSlotRecursive(slots[i], sys, exprCompiler, addGraphVal);
        }

        private static void BindSlotRecursive(
            VFXSlot slot,
            VFXShaderCodeGen.SystemCompileInfo sys,
            ExpressionCompiler exprCompiler,
            Func<int, int, int> addGraphVal)
        {
            if (slot == null) return;
            if (exprCompiler.TryCompileLinkedSlot(slot, out var found)
                || exprCompiler.TryCompileDynamicCompositeSlot(slot, out found))
            {
                int words = GetGraphValueWordCount(found.valueType);
                if (words > 0)
                {
                    int off = addGraphVal(found.exprIdx, words);
                    sys.SlotGraphBindings[slot] = (off, found.valueType);
                }
            }

            var sub = VFXSlotHelpers.GetChildren(slot);
            if (sub != null)
            {
                for (int i = 0; i < sub.Count; i++)
                {
                    if (sub[i] is VFXSlot cs)
                        BindSlotRecursive(cs, sys, exprCompiler, addGraphVal);
                }
            }
        }

        private static int GetGraphValueWordCount(VFXValueType vt)
        {
            switch (vt)
            {
                case VFXValueType.Float:
                case VFXValueType.Int32:
                case VFXValueType.Uint32:
                case VFXValueType.Boolean:
                    return 1;
                case VFXValueType.Float2:
                    return 2;
                case VFXValueType.Float3:
                    return 3;
                case VFXValueType.Float4:
                    return 4;
                case VFXValueType.Matrix4x4:
                    return 16;
                default:
                    return 0;
            }
        }

        private static bool IsTextureValueType(VFXValueType vt)
        {
            return vt == VFXValueType.Texture2D
                || vt == VFXValueType.Texture2DArray
                || vt == VFXValueType.Texture3D
                || vt == VFXValueType.TextureCube
                || vt == VFXValueType.TextureCubeArray;
        }

        private static int AddTypedSlotValue(SheetBuilder sheet, VFXSlot slot)
        {
            var t = VFXSlotHelpers.GetSlotPropertyType(slot);
            var vt = VFXSlotHelpers.ClrTypeToVFXValueType(t);
            switch (vt)
            {
                case VFXValueType.Int32: return sheet.AddValue(VFXValueType.Int32, VFXSlotHelpers.ReadInt(slot, 0));
                case VFXValueType.Uint32: return sheet.AddValue(VFXValueType.Uint32, VFXSlotHelpers.ReadUInt(slot, 0u));
                case VFXValueType.Boolean: return sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(slot, 0f) != 0f);
                case VFXValueType.Float2: return sheet.AddValue(VFXValueType.Float2, VFXSlotHelpers.ReadVector2(slot, Vector2.zero));
                case VFXValueType.Float3: return sheet.AddValue(VFXValueType.Float3, VFXSlotHelpers.ReadVector3(slot, Vector3.zero));
                case VFXValueType.Float4: return sheet.AddValue(VFXValueType.Float4, VFXSlotHelpers.ReadVector4(slot, Vector4.zero));
                default: return sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(slot, 0f));
            }
        }

        private static int? TryResolveFloatExpr(VFXSlot slot, ExpressionCompiler exprCompiler)
        {
            if (exprCompiler == null || !exprCompiler.TryCompileLinkedSlot(slot, out var found))
                return null;
            return exprCompiler.CastToFloat(found);
        }

        private static int? TryResolveRangeExpr(VFXSlot slot, ExpressionCompiler exprCompiler)
        {
            if (exprCompiler == null || !exprCompiler.TryCompileLinkedSlot(slot, out var found))
                return null;
            if (found.valueType == VFXValueType.Float2)
                return found.exprIdx;
            int? scalar = exprCompiler.CastToFloat(found);
            if (scalar.HasValue)
                return exprCompiler.Sheet.AddOp(VFXExpressionOperation.Combine2f, scalar.Value, scalar.Value);
            return null;
        }

        private sealed class ExpressionCompiler
        {
            public readonly SheetBuilder Sheet;
            private readonly Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> m_ParamMap;
            private readonly Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> m_OutputCache = new Dictionary<VFXSlot, (int, VFXValueType)>();
            private readonly HashSet<VFXSlot> m_Visiting = new HashSet<VFXSlot>();
            private int m_MainCameraMatrixExpr = -1;

            public ExpressionCompiler(SheetBuilder sheet, Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> paramMap)
            {
                Sheet = sheet;
                m_ParamMap = paramMap;
            }

            public bool TryCompileLinkedSlot(VFXSlot inputSlot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                if (inputSlot == null || VFXSlotHelpers.IsOutputSlot(inputSlot)) return false;
                var linked = VFXSlotHelpers.GetLinkedSlots(inputSlot);
                if (linked != null && linked.Count > 0 && linked[0] != null)
                    return TryCompileOutputSlot(linked[0], out result);

                // Check if an ancestor composite slot (e.g. AABox/OrientedBox/Transform) is linked to a matching output slot
                var path = new List<string>();
                var cur = inputSlot;
                while (cur != null)
                {
                    var parent = VFXSlotHelpers.GetParent(cur) as VFXSlot;
                    if (parent == null) break;
                    string pn = VFXSlotHelpers.GetSlotPropertyName(cur);
                    if (string.IsNullOrEmpty(pn)) break;
                    path.Add(pn);
                    var pLinked = VFXSlotHelpers.GetLinkedSlots(parent);
                    if (pLinked != null && pLinked.Count > 0 && pLinked[0] != null)
                    {
                        var src = pLinked[0];
                        for (int i = path.Count - 1; i >= 0 && src != null; i--)
                            src = FindChildSlot(src, path[i]);
                        if (src != null)
                            return TryCompileOutputSlot(src, out result);
                        break;
                    }
                    cur = parent;
                }
                return false;
            }

            public int? TryCompileAsBool(VFXSlot inputSlot)
            {
                if (!TryCompileLinkedSlot(inputSlot, out var res))
                    return null;
                switch (res.valueType)
                {
                    case VFXValueType.Boolean: return res.exprIdx;
                    case VFXValueType.Int32: return Sheet.AddOp(VFXExpressionOperation.CastIntToBool, res.exprIdx);
                    case VFXValueType.Uint32: return Sheet.AddOp(VFXExpressionOperation.CastUintToBool, res.exprIdx);
                    case VFXValueType.Float: return Sheet.AddOp(VFXExpressionOperation.CastFloatToBool, res.exprIdx);
                    default: return null;
                }
            }

            public int? CastToFloat((int exprIdx, VFXValueType valueType) v)
            {
                switch (v.valueType)
                {
                    case VFXValueType.Float: return v.exprIdx;
                    case VFXValueType.Int32: return Sheet.AddOp(VFXExpressionOperation.CastIntToFloat, v.exprIdx);
                    case VFXValueType.Uint32: return Sheet.AddOp(VFXExpressionOperation.CastUintToFloat, v.exprIdx);
                    case VFXValueType.Boolean: return Sheet.AddOp(VFXExpressionOperation.CastBoolToFloat, v.exprIdx);
                    default: return null;
                }
            }

            public bool TryCompileDynamicCompositeSlot(VFXSlot slot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                if (slot == null || !HasAnyLinkedDescendant(slot))
                    return false;
                var slotType = VFXSlotHelpers.GetSlotPropertyType(slot);
                var vt = ResolveNumericValueType(slot, slotType);
                if (vt != VFXValueType.Float2 && vt != VFXValueType.Float3 && vt != VFXValueType.Float4)
                    return false;
                return TryCompileInputOrConstant(slot, out result);
            }

            private bool TryCompileInputOrConstant(VFXSlot slot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                if (slot == null) return false;
                if (TryCompileLinkedSlot(slot, out result))
                    return true;

                // Check if composite children (e.g. x/y/z or position wrapper) have links
                var slotType = VFXSlotHelpers.GetSlotPropertyType(slot);
                var vt = ResolveNumericValueType(slot, slotType);
                var children = VFXSlotHelpers.GetChildren(slot);

                // Wrapper structs (Position, Vector, DirectionType) hold one child Vector3 slot
                if (children != null && children.Count == 1 && children[0] is VFXSlot onlyChild
                    && (slotType == typeof(Position) || slotType == typeof(Vector) || slotType == typeof(DirectionType)))
                {
                    return TryCompileInputOrConstant(onlyChild, out result);
                }

                // Vector2/Vector3/Vector4/Color with linked scalar sub-slots (x, y, z, w)
                if ((vt == VFXValueType.Float2 || vt == VFXValueType.Float3 || vt == VFXValueType.Float4)
                    && children != null && children.Count >= GetVectorDim(vt) && HasAnyLinkedDescendant(slot))
                {
                    int dim = GetVectorDim(vt);
                    int[] comps = new int[dim];
                    for (int i = 0; i < dim; i++)
                    {
                        if (children[i] is VFXSlot cs && TryCompileInputOrConstant(cs, out var cv))
                            comps[i] = CastToFloat(cv) ?? Sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(cs, 0f));
                        else
                            comps[i] = Sheet.AddValue(VFXValueType.Float, 0f);
                    }
                    if (dim == 2) result = (Sheet.AddOp(VFXExpressionOperation.Combine2f, comps[0], comps[1]), VFXValueType.Float2);
                    else if (dim == 3) result = (Sheet.AddOp(VFXExpressionOperation.Combine3f, comps[0], comps[1], comps[2]), VFXValueType.Float3);
                    else result = (Sheet.AddOp(VFXExpressionOperation.Combine4f, comps[0], comps[1], comps[2], comps[3]), VFXValueType.Float4);
                    return true;
                }

                return TryEmitSlotConstant(slot, out result);
            }

            private static bool HasAnyLinkedDescendant(VFXSlot slot)
            {
                if (slot == null) return false;
                var linked = VFXSlotHelpers.GetLinkedSlots(slot);
                if (linked != null && linked.Count > 0 && linked[0] != null) return true;
                var children = VFXSlotHelpers.GetChildren(slot);
                if (children == null) return false;
                for (int i = 0; i < children.Count; i++)
                {
                    if (children[i] is VFXSlot cs && HasAnyLinkedDescendant(cs))
                        return true;
                }
                return false;
            }

            private bool TryEmitSlotConstant(VFXSlot slot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                if (slot == null) return false;
                var t = VFXSlotHelpers.GetSlotPropertyType(slot);
                var vt = ResolveNumericValueType(slot, t);
                switch (vt)
                {
                    case VFXValueType.Float:
                        result = (Sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(slot, 0f)), VFXValueType.Float);
                        return true;
                    case VFXValueType.Float2:
                        result = (Sheet.AddValue(VFXValueType.Float2, VFXSlotHelpers.ReadVector2(slot, Vector2.zero)), VFXValueType.Float2);
                        return true;
                    case VFXValueType.Float3:
                        result = (Sheet.AddValue(VFXValueType.Float3, VFXSlotHelpers.ReadVector3(slot, Vector3.zero)), VFXValueType.Float3);
                        return true;
                    case VFXValueType.Float4:
                        result = (Sheet.AddValue(VFXValueType.Float4, VFXSlotHelpers.ReadVector4(slot, Vector4.zero)), VFXValueType.Float4);
                        return true;
                    case VFXValueType.Int32:
                        result = (Sheet.AddValue(VFXValueType.Int32, VFXSlotHelpers.ReadInt(slot, 0)), VFXValueType.Int32);
                        return true;
                    case VFXValueType.Uint32:
                        result = (Sheet.AddValue(VFXValueType.Uint32, VFXSlotHelpers.ReadUInt(slot, 0u)), VFXValueType.Uint32);
                        return true;
                    case VFXValueType.Boolean:
                        result = (Sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(slot, 0f) != 0f), VFXValueType.Boolean);
                        return true;
                    case VFXValueType.Matrix4x4:
                    {
                        object v = VFXSlotHelpers.ResolveValue(slot);
                        result = (Sheet.AddValue(VFXValueType.Matrix4x4, v is Matrix4x4 m ? m : Matrix4x4.identity), VFXValueType.Matrix4x4);
                        return true;
                    }
                    default:
                        return false;
                }
            }

            private static VFXValueType ResolveNumericValueType(VFXSlot slot, Type t)
            {
                var vt = VFXSlotHelpers.ClrTypeToVFXValueType(t);
                if (vt != VFXValueType.None) return vt;
                if (t == typeof(Position) || t == typeof(Vector) || t == typeof(DirectionType))
                    return VFXValueType.Float3;
                if (t == typeof(FlipBook))
                    return VFXValueType.Float2;
                object val = VFXSlotHelpers.ExtractSlotValue(slot);
                if (val is float) return VFXValueType.Float;
                if (val is Vector2 || val is FlipBook) return VFXValueType.Float2;
                if (val is Vector3 || val is Position || val is Vector || val is DirectionType) return VFXValueType.Float3;
                if (val is Vector4 || val is Color) return VFXValueType.Float4;
                if (val is int) return VFXValueType.Int32;
                if (val is uint) return VFXValueType.Uint32;
                if (val is bool) return VFXValueType.Boolean;
                if (val is Matrix4x4) return VFXValueType.Matrix4x4;
                return VFXValueType.None;
            }

            private bool TryCompileOutputSlot(VFXSlot outSlot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                if (outSlot == null) return false;
                if (m_ParamMap != null && m_ParamMap.TryGetValue(outSlot, out result))
                    return true;
                if (m_OutputCache.TryGetValue(outSlot, out result))
                    return true;
                if (!m_Visiting.Add(outSlot))
                    return false;

                try
                {
                    var owner = VFXSlotHelpers.GetSlotOwner(outSlot);
                    if (owner is VFXParameter)
                    {
                        if (TryExtractFromParentSlot(outSlot, out result))
                        {
                            m_OutputCache[outSlot] = result;
                            return true;
                        }
                        if (TryEmitSlotConstant(outSlot, out result))
                        {
                            m_OutputCache[outSlot] = result;
                            return true;
                        }
                        return false;
                    }

                    if (owner is VFXOperator op)
                    {
                        if (TryCompileOperatorOutput(op, outSlot, out result))
                        {
                            m_OutputCache[outSlot] = result;
                            return true;
                        }
                        if (TryExtractFromParentSlot(outSlot, out result))
                        {
                            m_OutputCache[outSlot] = result;
                            return true;
                        }
                        return false;
                    }

                    // Fallback: sub-slot extraction from parent output slot, or constant slot value
                    if (TryExtractFromParentSlot(outSlot, out result) || TryEmitSlotConstant(outSlot, out result))
                    {
                        m_OutputCache[outSlot] = result;
                        return true;
                    }
                    return false;
                }
                finally
                {
                    m_Visiting.Remove(outSlot);
                }
            }

            private bool TryExtractFromParentSlot(VFXSlot subSlot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                var parent = VFXSlotHelpers.GetParent(subSlot) as VFXSlot;
                if (parent == null) return false;
                if (!TryCompileOutputSlot(parent, out var parentRes)) return false;

                string propName = VFXSlotHelpers.GetSlotPropertyName(subSlot);
                if (parentRes.valueType == VFXValueType.Matrix4x4)
                {
                    if (propName == "position")
                    {
                        result = (Sheet.AddOp(VFXExpressionOperation.ExtractPositionFromMatrix, parentRes.exprIdx), VFXValueType.Float3);
                        return true;
                    }
                    if (propName == "angles")
                    {
                        result = (Sheet.AddOp(VFXExpressionOperation.ExtractAnglesFromMatrix, parentRes.exprIdx), VFXValueType.Float3);
                        return true;
                    }
                    if (propName == "scale")
                    {
                        result = (Sheet.AddOp(VFXExpressionOperation.ExtractScaleFromMatrix, parentRes.exprIdx), VFXValueType.Float3);
                        return true;
                    }
                }

                // Wrapper sub-slot (Position.position, Vector.vector, DirectionType.direction)
                if ((propName == "position" || propName == "vector" || propName == "direction") && parentRes.valueType == VFXValueType.Float3)
                {
                    result = parentRes;
                    return true;
                }

                int compIdx = GetComponentIndex(propName);
                int parentDim = GetVectorDim(parentRes.valueType);
                if (compIdx >= 0 && compIdx < parentDim && parentDim >= 2 && parentDim <= 4)
                {
                    result = (Sheet.AddOp(VFXExpressionOperation.ExtractComponent, parentRes.exprIdx, 0, compIdx, parentDim), VFXValueType.Float);
                    return true;
                }
                return false;
            }

            private int GetMainCameraMatrixExpr()
            {
                if (m_MainCameraMatrixExpr < 0)
                    m_MainCameraMatrixExpr = Sheet.AddOp(VFXExpressionOperation.ExtractMatrixFromMainCamera);
                return m_MainCameraMatrixExpr;
            }

            private static List<string> GetSlotPathFromMaster(VFXSlot slot)
            {
                var path = new List<string>();
                var master = VFXSlotHelpers.GetFieldValue(slot, "m_MasterSlot") as VFXSlot;
                var cur = slot;
                while (cur != null && !ReferenceEquals(cur, master))
                {
                    string pn = VFXSlotHelpers.GetSlotPropertyName(cur);
                    if (!string.IsNullOrEmpty(pn))
                        path.Add(pn);
                    cur = VFXSlotHelpers.GetParent(cur) as VFXSlot;
                }
                path.Reverse();
                return path;
            }

            private bool TryCompileMainCamera(VFXSlot outSlot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                var path = GetSlotPathFromMaster(outSlot);
                if (path.Count == 0) return false;

                int idx = 0;
                (int exprIdx, VFXValueType valueType) cur;
                switch (path[0])
                {
                    case "transform":
                        cur = (GetMainCameraMatrixExpr(), VFXValueType.Matrix4x4);
                        idx = 1;
                        if (idx < path.Count)
                        {
                            if (path[idx] == "position") { cur = (Sheet.AddOp(VFXExpressionOperation.ExtractPositionFromMatrix, cur.exprIdx), VFXValueType.Float3); idx++; }
                            else if (path[idx] == "angles") { cur = (Sheet.AddOp(VFXExpressionOperation.ExtractAnglesFromMatrix, cur.exprIdx), VFXValueType.Float3); idx++; }
                            else if (path[idx] == "scale") { cur = (Sheet.AddOp(VFXExpressionOperation.ExtractScaleFromMatrix, cur.exprIdx), VFXValueType.Float3); idx++; }
                        }
                        break;
                    case "orthographic":
                        cur = (Sheet.AddOp(VFXExpressionOperation.IsMainCameraOrthographic), VFXValueType.Boolean);
                        idx = 1;
                        break;
                    case "fieldOfView":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractFOVFromMainCamera), VFXValueType.Float);
                        idx = 1;
                        break;
                    case "nearPlane":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractNearPlaneFromMainCamera), VFXValueType.Float);
                        idx = 1;
                        break;
                    case "farPlane":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractFarPlaneFromMainCamera), VFXValueType.Float);
                        idx = 1;
                        break;
                    case "orthographicSize":
                        cur = (Sheet.AddOp(VFXExpressionOperation.GetOrthographicSizeFromMainCamera), VFXValueType.Float);
                        idx = 1;
                        break;
                    case "aspectRatio":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractAspectRatioFromMainCamera), VFXValueType.Float);
                        idx = 1;
                        break;
                    case "pixelDimensions":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractPixelDimensionsFromMainCamera), VFXValueType.Float2);
                        idx = 1;
                        break;
                    case "scaledPixelDimensions":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractScaledPixelDimensionsFromMainCamera), VFXValueType.Float2);
                        idx = 1;
                        break;
                    case "lensShift":
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractLensShiftFromMainCamera), VFXValueType.Float2);
                        idx = 1;
                        break;
                    default:
                        return false;
                }

                if (idx < path.Count)
                {
                    int comp = GetComponentIndex(path[idx]);
                    int dim = GetVectorDim(cur.valueType);
                    if (comp >= 0 && comp < dim && dim >= 2 && dim <= 4)
                        cur = (Sheet.AddOp(VFXExpressionOperation.ExtractComponent, cur.exprIdx, 0, comp, dim), VFXValueType.Float);
                }

                result = cur;
                return true;
            }

            private bool TryCompileAsMatrix4x4(VFXSlot transformSlot, out int matExpr)
            {
                matExpr = -1;
                if (transformSlot == null) return false;
                if (TryCompileLinkedSlot(transformSlot, out var linked) && linked.valueType == VFXValueType.Matrix4x4)
                {
                    matExpr = linked.exprIdx;
                    return true;
                }

                var posSlot = FindChildSlot(transformSlot, "position");
                var angSlot = FindChildSlot(transformSlot, "angles");
                var sclSlot = FindChildSlot(transformSlot, "scale");

                int posE = posSlot != null && TryCompileInputOrConstant(posSlot, out var pv) && pv.valueType == VFXValueType.Float3
                    ? pv.exprIdx
                    : Sheet.AddValue(VFXValueType.Float3, posSlot != null ? VFXSlotHelpers.ReadVector3(posSlot, Vector3.zero) : Vector3.zero);
                int angE = angSlot != null && TryCompileInputOrConstant(angSlot, out var av) && av.valueType == VFXValueType.Float3
                    ? av.exprIdx
                    : Sheet.AddValue(VFXValueType.Float3, angSlot != null ? VFXSlotHelpers.ReadVector3(angSlot, Vector3.zero) : Vector3.zero);
                int sclE = sclSlot != null && TryCompileInputOrConstant(sclSlot, out var sv) && sv.valueType == VFXValueType.Float3
                    ? sv.exprIdx
                    : Sheet.AddValue(VFXValueType.Float3, sclSlot != null ? VFXSlotHelpers.ReadVector3(sclSlot, Vector3.one) : Vector3.one);

                matExpr = Sheet.AddOp(VFXExpressionOperation.TRSToMatrix, posE, angE, sclE);
                return true;
            }

            private static VFXSlot FindChildSlot(VFXSlot parent, string name)
            {
                var children = VFXSlotHelpers.GetChildren(parent);
                if (children == null) return null;
                for (int i = 0; i < children.Count; i++)
                {
                    if (children[i] is VFXSlot cs && string.Equals(VFXSlotHelpers.GetSlotPropertyName(cs), name, StringComparison.Ordinal))
                        return cs;
                }
                return null;
            }

            private bool TryCompileOperatorOutput(VFXOperator op, VFXSlot outSlot, out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                string typeName = op.GetType().Name;

                if (typeName == "MainCamera")
                    return TryCompileMainCamera(outSlot, out result);

                // If outSlot is a sub-slot of an operator's master output, compile the master output first then extract component
                var master = VFXSlotHelpers.GetFieldValue(outSlot, "m_MasterSlot") as VFXSlot;
                if (master != null && !ReferenceEquals(master, outSlot))
                    return TryExtractFromParentSlot(outSlot, out result);

                if (op is VFXBuiltInParameter)
                {
                    var exprOp = VFXSlotHelpers.GetFieldValue(op, "m_expressionOp", VFXExpressionOperation.None);
                    if (IsZeroArgBuiltInOp(exprOp))
                    {
                        var vt = VFXExpressionHelper.GetTypeOfOperation(exprOp, 0, 0, 0, 0);
                        if (vt != VFXValueType.None && vt <= VFXValueType.SkinnedMeshRenderer)
                        {
                            result = (Sheet.AddOp(exprOp), vt);
                            return true;
                        }
                    }
                    return false;
                }

                var inputs = VFXSlotHelpers.GetInputSlots(op);
                if (inputs == null || inputs.Count == 0)
                    return false;

                if (typeName == "VFXInlineOperator")
                    return TryCompileInputOrConstant(inputs[0], out result);

                if ((typeName == "TransformVector" || typeName == "TransformPosition" || typeName == "TransformDirection" || typeName == "TransformVector4") && inputs.Count >= 2)
                {
                    if (!TryCompileAsMatrix4x4(inputs[0], out int matE)) return false;
                    if (!TryCompileInputOrConstant(inputs[1], out var vec)) return false;
                    if (typeName == "TransformVector4")
                    {
                        var v4 = ConvertVector(vec, VFXValueType.Float4);
                        if (!v4.HasValue) return false;
                        result = (Sheet.AddOp(VFXExpressionOperation.TransformVector4, matE, v4.Value), VFXValueType.Float4);
                        return true;
                    }
                    var v3 = ConvertVector(vec, VFXValueType.Float3);
                    if (!v3.HasValue) return false;
                    var xOp = typeName == "TransformPosition"
                        ? VFXExpressionOperation.TransformPos
                        : (typeName == "TransformDirection" ? VFXExpressionOperation.TransformDir : VFXExpressionOperation.TransformVec);
                    result = (Sheet.AddOp(xOp, matE, v3.Value), VFXValueType.Float3);
                    return true;
                }

                if ((typeName == "Add" || typeName == "Subtract" || typeName == "Multiply" || typeName == "Divide"
                    || typeName == "Minimum" || typeName == "Maximum" || typeName == "Power" || typeName == "Atan2") && inputs.Count >= 2)
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var acc)) return false;
                    var binOp = typeName switch
                    {
                        "Add" => VFXExpressionOperation.Add,
                        "Subtract" => VFXExpressionOperation.Subtract,
                        "Multiply" => VFXExpressionOperation.Mul,
                        "Divide" => VFXExpressionOperation.Divide,
                        "Minimum" => VFXExpressionOperation.Min,
                        "Maximum" => VFXExpressionOperation.Max,
                        "Power" => VFXExpressionOperation.Pow,
                        _ => VFXExpressionOperation.ATan2,
                    };
                    int count = (typeName == "Add" || typeName == "Multiply") ? inputs.Count : 2;
                    for (int i = 1; i < count; i++)
                    {
                        if (!TryCompileInputOrConstant(inputs[i], out var rhs)) return false;
                        if (!TryEmitBinaryOp(binOp, acc, rhs, out acc)) return false;
                    }
                    result = acc;
                    return true;
                }

                if (typeName == "Negate")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var a)) return false;
                    var zero = EmitZeroOf(a.valueType);
                    if (!zero.HasValue) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Subtract, zero.Value, a, out result);
                }

                if (typeName == "OneMinus")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var a)) return false;
                    var one = EmitScalarConstantOf(a.valueType, 1f);
                    if (!one.HasValue) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Subtract, one.Value, a, out result);
                }

                if (typeName == "Reciprocal")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var a)) return false;
                    var one = EmitScalarConstantOf(a.valueType, 1f);
                    if (!one.HasValue) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Divide, one.Value, a, out result);
                }

                if (typeName == "SquareRoot")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var a)) return false;
                    var half = EmitScalarConstantOf(a.valueType, 0.5f);
                    if (!half.HasValue) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Pow, a, half.Value, out result);
                }

                if (typeName == "Absolute" || typeName == "Sine" || typeName == "Cosine" || typeName == "Tangent"
                    || typeName == "Asin" || typeName == "Acos" || typeName == "Atan" || typeName == "Floor"
                    || typeName == "Ceiling" || typeName == "Round" || typeName == "Fractional" || typeName == "Saturate"
                    || typeName == "Log2" || typeName == "Sign")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var a)) return false;
                    var uOp = typeName switch
                    {
                        "Absolute" => VFXExpressionOperation.Abs,
                        "Sine" => VFXExpressionOperation.Sin,
                        "Cosine" => VFXExpressionOperation.Cos,
                        "Tangent" => VFXExpressionOperation.Tan,
                        "Asin" => VFXExpressionOperation.ASin,
                        "Acos" => VFXExpressionOperation.ACos,
                        "Atan" => VFXExpressionOperation.ATan,
                        "Floor" => VFXExpressionOperation.Floor,
                        "Ceiling" => VFXExpressionOperation.Ceil,
                        "Round" => VFXExpressionOperation.Round,
                        "Fractional" => VFXExpressionOperation.Frac,
                        "Saturate" => VFXExpressionOperation.Saturate,
                        "Log2" => VFXExpressionOperation.Log2,
                        _ => VFXExpressionOperation.Sign,
                    };
                    if (a.valueType == VFXValueType.Int32 && uOp != VFXExpressionOperation.Abs && uOp != VFXExpressionOperation.Sign)
                        a = (Sheet.AddOp(VFXExpressionOperation.CastIntToFloat, a.exprIdx), VFXValueType.Float);
                    else if (a.valueType == VFXValueType.Uint32)
                        a = (Sheet.AddOp(VFXExpressionOperation.CastUintToFloat, a.exprIdx), VFXValueType.Float);
                    else if (a.valueType == VFXValueType.Boolean)
                        a = (Sheet.AddOp(VFXExpressionOperation.CastBoolToFloat, a.exprIdx), VFXValueType.Float);

                    result = (Sheet.AddOp(uOp, a.exprIdx, 0, 0, (int)a.valueType), a.valueType);
                    return true;
                }

                if (typeName == "Lerp" && inputs.Count >= 3)
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var x)
                        || !TryCompileInputOrConstant(inputs[1], out var y)
                        || !TryCompileInputOrConstant(inputs[2], out var s))
                        return false;
                    if (!TryEmitBinaryOp(VFXExpressionOperation.Subtract, y, x, out var diff)) return false;
                    if (!TryEmitBinaryOp(VFXExpressionOperation.Mul, diff, s, out var scaled)) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Add, x, scaled, out result);
                }

                if (typeName == "Clamp" && inputs.Count >= 3)
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var x)
                        || !TryCompileInputOrConstant(inputs[1], out var mn)
                        || !TryCompileInputOrConstant(inputs[2], out var mx))
                        return false;
                    if (!TryEmitBinaryOp(VFXExpressionOperation.Max, x, mn, out var lo)) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Min, lo, mx, out result);
                }

                if ((typeName == "Branch" || typeName == "VFXOperatorDynamicBranch") && inputs.Count >= 3)
                {
                    var condSlot = inputs[0];
                    int? condE = TryCompileAsBool(condSlot);
                    int condExpr = condE ?? Sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(condSlot, 0f) != 0f);
                    if (!TryCompileInputOrConstant(inputs[1], out var tv)
                        || !TryCompileInputOrConstant(inputs[2], out var fv))
                        return false;
                    var targetType = tv.valueType == fv.valueType ? tv.valueType : PromoteFloatVectorType(tv.valueType, fv.valueType);
                    int? te = ConvertVector(tv, targetType);
                    int? fe = ConvertVector(fv, targetType);
                    if (!te.HasValue || !fe.HasValue) return false;
                    result = (Sheet.AddOp(VFXExpressionOperation.Branch, condExpr, te.Value, fe.Value, (int)targetType), targetType);
                    return true;
                }

                if (typeName == "Random" && inputs.Count >= 2)
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var mn) || !TryCompileInputOrConstant(inputs[1], out var mx))
                        return false;
                    int r = Sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    if (!TryEmitBinaryOp(VFXExpressionOperation.Subtract, mx, mn, out var span)) return false;
                    if (!TryEmitBinaryOp(VFXExpressionOperation.Mul, span, (r, VFXValueType.Float), out var scaled)) return false;
                    return TryEmitBinaryOp(VFXExpressionOperation.Add, mn, scaled, out result);
                }

                if (typeName == "Length" || typeName == "Normalize")
                {
                    if (!TryCompileInputOrConstant(inputs[0], out var v)) return false;
                    int dim = GetVectorDim(v.valueType);
                    if (dim < 2 || dim > 4)
                    {
                        var f = CastToFloat(v);
                        if (!f.HasValue) return false;
                        result = typeName == "Length"
                            ? (Sheet.AddOp(VFXExpressionOperation.Abs, f.Value, 0, 0, (int)VFXValueType.Float), VFXValueType.Float)
                            : (Sheet.AddOp(VFXExpressionOperation.Sign, f.Value, 0, 0, (int)VFXValueType.Float), VFXValueType.Float);
                        return true;
                    }
                    int sumSq = -1;
                    for (int c = 0; c < dim; c++)
                    {
                        int comp = Sheet.AddOp(VFXExpressionOperation.ExtractComponent, v.exprIdx, 0, c, dim);
                        int sq = Sheet.AddOp(VFXExpressionOperation.Mul, comp, comp, 0, (int)VFXValueType.Float);
                        sumSq = sumSq < 0 ? sq : Sheet.AddOp(VFXExpressionOperation.Add, sumSq, sq, 0, (int)VFXValueType.Float);
                    }
                    int halfE = Sheet.AddValue(VFXValueType.Float, 0.5f);
                    int lenE = Sheet.AddOp(VFXExpressionOperation.Pow, sumSq, halfE, 0, (int)VFXValueType.Float);
                    if (typeName == "Length")
                    {
                        result = (lenE, VFXValueType.Float);
                        return true;
                    }
                    int epsE = Sheet.AddValue(VFXValueType.Float, 1e-6f);
                    int safeLen = Sheet.AddOp(VFXExpressionOperation.Max, lenE, epsE, 0, (int)VFXValueType.Float);
                    return TryEmitBinaryOp(VFXExpressionOperation.Divide, v, (safeLen, VFXValueType.Float), out result);
                }

                if (typeName == "LogicalNot")
                {
                    int b = TryCompileAsBool(inputs[0]) ?? Sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(inputs[0], 0f) != 0f);
                    result = (Sheet.AddOp(VFXExpressionOperation.LogicalNot, b), VFXValueType.Boolean);
                    return true;
                }
                if ((typeName == "LogicalAnd" || typeName == "LogicalOr") && inputs.Count >= 2)
                {
                    int b0 = TryCompileAsBool(inputs[0]) ?? Sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(inputs[0], 0f) != 0f);
                    int b1 = TryCompileAsBool(inputs[1]) ?? Sheet.AddValue(VFXValueType.Boolean, VFXSlotHelpers.ReadFloat(inputs[1], 0f) != 0f);
                    result = (Sheet.AddOp(typeName == "LogicalAnd" ? VFXExpressionOperation.LogicalAnd : VFXExpressionOperation.LogicalOr, b0, b1), VFXValueType.Boolean);
                    return true;
                }

                if (typeName == "RandomSelector")
                {
                    uint entryCount = Math.Max(1u, VFXSlotHelpers.GetFieldValue(op, "m_EntryCount", 1u));
                    bool weightedField = VFXSlotHelpers.GetFieldValue(op, "m_Weighted", false);
                    bool clampWeight = VFXSlotHelpers.GetFieldValue(op, "m_ClampWeight", false);

                    var namedValues = new Dictionary<int, VFXSlot>();
                    var namedWeights = new Dictionary<int, VFXSlot>();
                    var fallbackSlots = new List<VFXSlot>();
                    VFXSlot customSelectorSlot = null;

                    for (int i = 0; i < inputs.Count; i++)
                    {
                        var s = inputs[i];
                        if (s == null) continue;
                        string sname = VFXSlotHelpers.GetSlotPropertyName(s) ?? string.Empty;
                        if (string.Equals(sname, "seed", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(sname, "hash", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        if (string.Equals(sname, "S", StringComparison.Ordinal)
                            || string.Equals(sname, "Rand", StringComparison.OrdinalIgnoreCase))
                        {
                            customSelectorSlot = s;
                            continue;
                        }
                        if (sname.StartsWith("Value ", StringComparison.OrdinalIgnoreCase)
                            && int.TryParse(sname.Substring(6).Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int vIdx)
                            && vIdx >= 0)
                        {
                            namedValues[vIdx] = s;
                            continue;
                        }
                        if (sname.StartsWith("Weight ", StringComparison.OrdinalIgnoreCase)
                            && int.TryParse(sname.Substring(7).Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int wIdx)
                            && wIdx >= 0)
                        {
                            namedWeights[wIdx] = s;
                            continue;
                        }
                        fallbackSlots.Add(s);
                    }

                    bool hasNamedValues = namedValues.Count > 0;
                    bool weighted = namedWeights.Count > 0 || weightedField;
                    var valueSlots = new List<VFXSlot>();
                    var weightSlots = new List<VFXSlot>();

                    if (hasNamedValues)
                    {
                        for (int i = 0; i < (int)entryCount; i++)
                        {
                            if (!namedValues.TryGetValue(i, out var vs))
                                break;
                            valueSlots.Add(vs);
                            if (weighted)
                                weightSlots.Add(namedWeights.TryGetValue(i, out var ws) ? ws : null);
                        }
                    }
                    else
                    {
                        int stride = weighted ? 2 : 1;
                        int countFb = (int)Math.Min(entryCount, (uint)(fallbackSlots.Count / stride));
                        for (int i = 0; i < countFb; i++)
                        {
                            valueSlots.Add(fallbackSlots[i * stride]);
                            if (weighted)
                                weightSlots.Add(fallbackSlots[i * stride + 1]);
                        }
                    }

                    int count = valueSlots.Count;
                    if (count <= 0) return false;

                    var vals = new List<(int exprIdx, VFXValueType valueType)>(count);
                    var weights = new List<int>(count);
                    for (int i = 0; i < count; i++)
                    {
                        if (!TryCompileInputOrConstant(valueSlots[i], out var v))
                            return false;
                        vals.Add(v);
                        if (weighted)
                        {
                            var ws = i < weightSlots.Count ? weightSlots[i] : null;
                            int wExpr = ws != null && TryCompileInputOrConstant(ws, out var wv)
                                ? (CastToFloat(wv) ?? Sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(ws, 1f)))
                                : Sheet.AddValue(VFXValueType.Float, ws != null ? VFXSlotHelpers.ReadFloat(ws, 1f) : 1f);
                            int zeroF = Sheet.AddValue(VFXValueType.Float, 0f);
                            int nonNeg = Sheet.AddOp(VFXExpressionOperation.Max, wExpr, zeroF, 0, (int)VFXValueType.Float);
                            if (clampWeight)
                            {
                                int oneF = Sheet.AddValue(VFXValueType.Float, 1f);
                                nonNeg = Sheet.AddOp(VFXExpressionOperation.Min, nonNeg, oneF, 0, (int)VFXValueType.Float);
                            }
                            weights.Add(nonNeg);
                        }
                    }

                    if (count == 1)
                    {
                        result = vals[0];
                        return true;
                    }

                    var targetType = vals[0].valueType;
                    for (int i = 1; i < count; i++)
                        if (vals[i].valueType != targetType)
                            targetType = PromoteFloatVectorType(targetType, vals[i].valueType);

                    var convVals = new int[count];
                    for (int i = 0; i < count; i++)
                    {
                        var cv = ConvertVector(vals[i], targetType);
                        if (!cv.HasValue) return false;
                        convVals[i] = cv.Value;
                    }

                    int randExpr;
                    if (customSelectorSlot != null && TryCompileInputOrConstant(customSelectorSlot, out var sv))
                    {
                        int sFloat = CastToFloat(sv) ?? Sheet.AddValue(VFXValueType.Float, VFXSlotHelpers.ReadFloat(customSelectorSlot, 0f));
                        int zeroF = Sheet.AddValue(VFXValueType.Float, 0f);
                        int oneF = Sheet.AddValue(VFXValueType.Float, 1f);
                        randExpr = Sheet.AddOp(VFXExpressionOperation.Min,
                            Sheet.AddOp(VFXExpressionOperation.Max, sFloat, zeroF, 0, (int)VFXValueType.Float),
                            oneF, 0, (int)VFXValueType.Float);
                    }
                    else
                    {
                        randExpr = Sheet.AddOp(VFXExpressionOperation.GenerateRandom);
                    }
                    int selExpr;
                    if (weighted)
                    {
                        int totalW = weights[0];
                        var cumW = new int[count];
                        cumW[0] = weights[0];
                        for (int i = 1; i < count; i++)
                        {
                            totalW = Sheet.AddOp(VFXExpressionOperation.Add, totalW, weights[i], 0, (int)VFXValueType.Float);
                            cumW[i] = totalW;
                        }
                        int scaledR = Sheet.AddOp(VFXExpressionOperation.Mul, randExpr, totalW, 0, (int)VFXValueType.Float);
                        selExpr = convVals[count - 1];
                        for (int i = count - 2; i >= 0; i--)
                        {
                            // Comparison.Less == 2
                            int cond = Sheet.AddOp(VFXExpressionOperation.Condition, scaledR, cumW[i], (int)VFXValueType.Float, 2);
                            selExpr = Sheet.AddOp(VFXExpressionOperation.Branch, cond, convVals[i], selExpr, (int)targetType);
                        }
                    }
                    else
                    {
                        int scaledR = Sheet.AddOp(VFXExpressionOperation.Mul, randExpr, Sheet.AddValue(VFXValueType.Float, (float)count), 0, (int)VFXValueType.Float);
                        selExpr = convVals[count - 1];
                        for (int i = count - 2; i >= 0; i--)
                        {
                            int thresh = Sheet.AddValue(VFXValueType.Float, (float)(i + 1));
                            int cond = Sheet.AddOp(VFXExpressionOperation.Condition, scaledR, thresh, (int)VFXValueType.Float, 2);
                            selExpr = Sheet.AddOp(VFXExpressionOperation.Branch, cond, convVals[i], selExpr, (int)targetType);
                        }
                    }

                    result = (selExpr, targetType);
                    return true;
                }

                return false;
            }

            private bool TryEmitBinaryOp(
                VFXExpressionOperation op,
                (int exprIdx, VFXValueType valueType) a,
                (int exprIdx, VFXValueType valueType) b,
                out (int exprIdx, VFXValueType valueType) result)
            {
                result = default;
                bool intOpAllowed = op != VFXExpressionOperation.Pow && op != VFXExpressionOperation.ATan2;
                if (intOpAllowed && a.valueType == VFXValueType.Int32 && b.valueType == VFXValueType.Int32)
                {
                    result = (Sheet.AddOp(op, a.exprIdx, b.exprIdx, 0, (int)VFXValueType.Int32), VFXValueType.Int32);
                    return true;
                }
                if (intOpAllowed && a.valueType == VFXValueType.Uint32 && b.valueType == VFXValueType.Uint32)
                {
                    result = (Sheet.AddOp(op, a.exprIdx, b.exprIdx, 0, (int)VFXValueType.Uint32), VFXValueType.Uint32);
                    return true;
                }

                var targetType = PromoteFloatVectorType(a.valueType, b.valueType);
                int? ae = ConvertVector(a, targetType);
                int? be = ConvertVector(b, targetType);
                if (!ae.HasValue || !be.HasValue) return false;
                result = (Sheet.AddOp(op, ae.Value, be.Value, 0, (int)targetType), targetType);
                return true;
            }

            private (int exprIdx, VFXValueType valueType)? EmitZeroOf(VFXValueType vt)
            {
                switch (vt)
                {
                    case VFXValueType.Int32: return (Sheet.AddValue(VFXValueType.Int32, 0), VFXValueType.Int32);
                    case VFXValueType.Float: return (Sheet.AddValue(VFXValueType.Float, 0f), VFXValueType.Float);
                    case VFXValueType.Float2: return (Sheet.AddValue(VFXValueType.Float2, Vector2.zero), VFXValueType.Float2);
                    case VFXValueType.Float3: return (Sheet.AddValue(VFXValueType.Float3, Vector3.zero), VFXValueType.Float3);
                    case VFXValueType.Float4: return (Sheet.AddValue(VFXValueType.Float4, Vector4.zero), VFXValueType.Float4);
                    default: return (Sheet.AddValue(VFXValueType.Float, 0f), VFXValueType.Float);
                }
            }

            private (int exprIdx, VFXValueType valueType)? EmitScalarConstantOf(VFXValueType vt, float val)
            {
                switch (vt)
                {
                    case VFXValueType.Float2: return (Sheet.AddValue(VFXValueType.Float2, new Vector2(val, val)), VFXValueType.Float2);
                    case VFXValueType.Float3: return (Sheet.AddValue(VFXValueType.Float3, new Vector3(val, val, val)), VFXValueType.Float3);
                    case VFXValueType.Float4: return (Sheet.AddValue(VFXValueType.Float4, new Vector4(val, val, val, val)), VFXValueType.Float4);
                    default: return (Sheet.AddValue(VFXValueType.Float, val), VFXValueType.Float);
                }
            }

            private int? ConvertVector((int exprIdx, VFXValueType valueType) src, VFXValueType target)
            {
                if (src.valueType == target) return src.exprIdx;
                if (target == VFXValueType.Float)
                    return CastToFloat(src);

                int srcDim = GetVectorDim(src.valueType);
                int dstDim = GetVectorDim(target);
                if (dstDim < 2 || dstDim > 4) return null;

                if (srcDim == 1)
                {
                    int? sf = CastToFloat(src);
                    if (!sf.HasValue) return null;
                    if (dstDim == 2) return Sheet.AddOp(VFXExpressionOperation.Combine2f, sf.Value, sf.Value);
                    if (dstDim == 3) return Sheet.AddOp(VFXExpressionOperation.Combine3f, sf.Value, sf.Value, sf.Value);
                    return Sheet.AddOp(VFXExpressionOperation.Combine4f, sf.Value, sf.Value, sf.Value, sf.Value);
                }

                if (srcDim >= 2 && srcDim <= 4)
                {
                    int[] comps = new int[dstDim];
                    int zero = -1;
                    for (int c = 0; c < dstDim; c++)
                    {
                        if (c < srcDim)
                            comps[c] = Sheet.AddOp(VFXExpressionOperation.ExtractComponent, src.exprIdx, 0, c, srcDim);
                        else
                        {
                            if (zero < 0) zero = Sheet.AddValue(VFXValueType.Float, 0f);
                            comps[c] = zero;
                        }
                    }
                    if (dstDim == 2) return Sheet.AddOp(VFXExpressionOperation.Combine2f, comps[0], comps[1]);
                    if (dstDim == 3) return Sheet.AddOp(VFXExpressionOperation.Combine3f, comps[0], comps[1], comps[2]);
                    return Sheet.AddOp(VFXExpressionOperation.Combine4f, comps[0], comps[1], comps[2], comps[3]);
                }
                return null;
            }

            private static VFXValueType PromoteFloatVectorType(VFXValueType a, VFXValueType b)
            {
                int dim = Math.Max(GetVectorDim(a), GetVectorDim(b));
                switch (dim)
                {
                    case 2: return VFXValueType.Float2;
                    case 3: return VFXValueType.Float3;
                    case 4: return VFXValueType.Float4;
                    default: return VFXValueType.Float;
                }
            }

            private static int GetVectorDim(VFXValueType vt)
            {
                switch (vt)
                {
                    case VFXValueType.Float:
                    case VFXValueType.Int32:
                    case VFXValueType.Uint32:
                    case VFXValueType.Boolean:
                        return 1;
                    case VFXValueType.Float2: return 2;
                    case VFXValueType.Float3: return 3;
                    case VFXValueType.Float4: return 4;
                    default: return 0;
                }
            }

            private static bool IsZeroArgBuiltInOp(VFXExpressionOperation op)
            {
                switch (op)
                {
                    case VFXExpressionOperation.DeltaTime:
                    case VFXExpressionOperation.TotalTime:
                    case VFXExpressionOperation.SystemSeed:
                    case VFXExpressionOperation.LocalToWorld:
                    case VFXExpressionOperation.WorldToLocal:
                    case VFXExpressionOperation.FrameIndex:
                    case VFXExpressionOperation.PlayRate:
                    case VFXExpressionOperation.UnscaledDeltaTime:
                    case VFXExpressionOperation.ManagerMaxDeltaTime:
                    case VFXExpressionOperation.ManagerFixedTimeStep:
                    case VFXExpressionOperation.GameDeltaTime:
                    case VFXExpressionOperation.GameUnscaledDeltaTime:
                    case VFXExpressionOperation.GameSmoothDeltaTime:
                    case VFXExpressionOperation.GameTotalTime:
                    case VFXExpressionOperation.GameUnscaledTotalTime:
                    case VFXExpressionOperation.GameTotalTimeSinceSceneLoad:
                    case VFXExpressionOperation.GameTimeScale:
                        return true;
                    default:
                        return false;
                }
            }

            private static int GetComponentIndex(string propName)
            {
                if (string.IsNullOrEmpty(propName) || propName.Length != 1) return -1;
                switch (propName[0])
                {
                    case 'x': case 'r': return 0;
                    case 'y': case 'g': return 1;
                    case 'z': case 'b': return 2;
                    case 'w': case 'a': return 3;
                    default: return -1;
                }
            }
        }

        private static VFXTaskType ResolveOutputTaskType(VFXAbstractRenderedOutput outCtx, bool isStrip)
        {
            if (isStrip)
                return VFXTaskType.ParticleQuadOutput;

            if (outCtx is VFXPlanarPrimitiveOutput planar)
            {
                var pt = VFXSlotHelpers.GetFieldValue(planar, "primitiveType", VFXPrimitiveType.Quad);
                return VFXPlanarPrimitiveHelper.GetTaskType(pt);
            }
            if (outCtx is VFXAbstractComposedParticleOutput comp)
            {
                var topo = VFXSlotHelpers.GetFieldValue(comp, "m_Topology");
                if (topo is ParticleTopologyPlanarPrimitive ptTopo)
                {
                    var pt = VFXSlotHelpers.GetFieldValue(ptTopo, "primitiveType", VFXPrimitiveType.Quad);
                    return VFXPlanarPrimitiveHelper.GetTaskType(pt);
                }
                if (topo is ParticleTopologyMesh)
                    return VFXTaskType.ParticleMeshOutput;
            }
            if (outCtx is VFXMeshOutput || outCtx is VFXStaticMeshOutput || outCtx.GetType().Name.Contains("Mesh"))
                return VFXTaskType.ParticleMeshOutput;
            if (outCtx is VFXLineOutput)
                return VFXTaskType.ParticleLineOutput;
            if (outCtx is VFXPointOutput)
                return VFXTaskType.ParticlePointOutput;
            if (outCtx is VFXBasicCubeOutput || outCtx is VFXDecalOutput || outCtx.GetType().Name.Contains("Decal"))
                return VFXTaskType.ParticleHexahedronOutput;

            return outCtx.taskType;
        }

        private static List<VFXBasicSpawner> FindLinkedSpawners(VFXContext target)
        {
            var result = new List<VFXBasicSpawner>();
            var inFlow = VFXSlotHelpers.GetFieldValue<VFXContextSlot[]>(target, "m_InputFlowSlot");
            if (inFlow != null)
            {
                for (int i = 0; i < inFlow.Length; i++)
                {
                    var links = inFlow[i]?.link;
                    if (links == null) continue;
                    for (int j = 0; j < links.Count; j++)
                    {
                        if (links[j]?.context is VFXBasicSpawner sp && !result.Contains(sp))
                            result.Add(sp);
                    }
                }
            }
            return result;
        }

        private static bool TryFindParamExpr(
            VFXSlot slot,
            Dictionary<VFXSlot, (int exprIdx, VFXValueType valueType)> paramSlotExprMap,
            out (int exprIdx, VFXValueType valueType) found,
            int depth = 0)
        {
            found = default;
            if (slot == null || depth > 8) return false;
            var linked = VFXSlotHelpers.GetLinkedSlots(slot);
            if (linked == null || linked.Count == 0 || linked[0] == null)
                return false;

            var srcSlot = linked[0];
            if (paramSlotExprMap.TryGetValue(srcSlot, out found))
                return true;

            // Unwrap pass-through VFXInlineOperator
            var owner = VFXSlotHelpers.GetSlotOwner(srcSlot);
            if (owner != null && owner.GetType().Name == "VFXInlineOperator")
            {
                var opInputs = VFXSlotHelpers.GetInputSlots(owner);
                if (opInputs != null && opInputs.Count > 0)
                    return TryFindParamExpr(opInputs[0], paramSlotExprMap, out found, depth + 1);
            }
            return false;
        }

        private static Vector2 ReadRange(VFXSlot slot, float fallback)
        {
            if (slot == null) return new Vector2(fallback, fallback);
            var val = VFXSlotHelpers.ResolveValue(slot);
            if (val is Vector2 v2) return v2;
            float f = VFXSlotHelpers.ReadFloat(slot, fallback);
            return new Vector2(f, f);
        }
    }
}
