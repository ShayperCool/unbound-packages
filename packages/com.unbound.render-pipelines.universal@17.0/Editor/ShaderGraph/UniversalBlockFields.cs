#if SHADERGRAPH_INSTALLED
using UnityEditor.ShaderGraph;
using UnityEngine;

namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    [GenerateBlocks]
    internal struct UniversalBlockFields
    {
        // Earlier graphs carry RGBA as a single connected block. Dropping it
        // also discards every texture and interpolator reachable only from it.
        public static readonly BlockFieldDescriptor SpriteColor = new BlockFieldDescriptor(
            "SurfaceDescription", "SpriteColor", "Sprite Color", "SURFACEDESCRIPTION_SPRITECOLOR",
            new Vector4Control(Vector4.one), ShaderStage.Fragment);
        public static readonly BlockFieldDescriptor SpriteMask = new BlockFieldDescriptor(
            "SurfaceDescription", "SpriteMask", "Sprite Mask", "SURFACEDESCRIPTION_SPRITEMASK",
            new Vector4Control(Vector4.one), ShaderStage.Fragment);
    }

    // Pass descriptors and the active block list must use the same descriptor
    // objects. A deserialized graph can supply a distinct instance for a
    // legacy slot. Keep a separate list per target so graphs cannot alias it.
    internal sealed class SpriteGraphBlocks
    {
        readonly bool hasMask;
        readonly bool hasNormal;
        internal readonly BlockFieldDescriptor[] pixelBlocks;

        internal SpriteGraphBlocks(bool hasMask, bool hasNormal)
        {
            this.hasMask = hasMask;
            this.hasNormal = hasNormal;
            pixelBlocks = new BlockFieldDescriptor[4 + (hasMask ? 1 : 0) + (hasNormal ? 1 : 0)];
            int i = 0;
            pixelBlocks[i++] = UniversalBlockFields.SpriteColor;
            if (hasMask) pixelBlocks[i++] = UniversalBlockFields.SpriteMask;
            pixelBlocks[i++] = BlockFields.SurfaceDescription.BaseColor;
            if (hasNormal) pixelBlocks[i++] = BlockFields.SurfaceDescription.NormalTS;
            pixelBlocks[i++] = BlockFields.SurfaceDescription.Alpha;
            pixelBlocks[i] = BlockFields.SurfaceDescription.AlphaClipThreshold;
        }

        internal void Activate(ref TargetActiveBlockContext context, bool clip)
        {
            pixelBlocks[0] = UniversalBlockFields.SpriteColor;
            if (hasMask) pixelBlocks[1] = UniversalBlockFields.SpriteMask;
            bool legacy = false;
            if (context.currentBlocks != null)
            {
                foreach (var block in context.currentBlocks)
                {
                    if (block == null || block.tag != "SurfaceDescription") continue;
                    if (block.name == UniversalBlockFields.SpriteColor.name)
                    {
                        pixelBlocks[0] = block;
                        legacy = true;
                    }
                    else if (hasMask && block.name == UniversalBlockFields.SpriteMask.name)
                        pixelBlocks[1] = block;
                }
            }
            context.AddBlock(pixelBlocks[0], legacy);
            context.AddBlock(BlockFields.SurfaceDescription.BaseColor, !legacy);
            if (hasMask) context.AddBlock(pixelBlocks[1]);
            if (hasNormal) context.AddBlock(BlockFields.SurfaceDescription.NormalTS);
            context.AddBlock(BlockFields.SurfaceDescription.Alpha, !legacy);
            context.AddBlock(BlockFields.SurfaceDescription.AlphaClipThreshold, clip);
        }
    }
}
#endif
