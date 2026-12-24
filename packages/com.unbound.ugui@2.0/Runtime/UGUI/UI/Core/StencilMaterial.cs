// Clean-room Unbound UGUI StencilMaterial (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.UI
{
    public static partial class StencilMaterial
    {
        private class MatEntry
        {
            public Material baseMat;
            public Material customMat;
            public int count;
            public int stencilId;
            public StencilOp operation = StencilOp.Keep;
            public CompareFunction compareFunction = CompareFunction.Always;
            public int readMask;
            public int writeMask;
            public bool useAlphaClip;
            public ColorWriteMask colorMask;
        }

        private static readonly List<MatEntry> m_List = new List<MatEntry>();

        [Obsolete("Use Material.Add instead.", true)]
        public static Material Add(Material baseMat, int stencilID) => null;

        public static Material Add(Material baseMat, int stencilID, StencilOp operation, CompareFunction compareFunction, ColorWriteMask colorWriteMask)
        {
            return Add(baseMat, stencilID, operation, compareFunction, colorWriteMask, 255, 255);
        }

        public static Material Add(Material baseMat, int stencilID, StencilOp operation, CompareFunction compareFunction, ColorWriteMask colorWriteMask, int readMask, int writeMask)
        {
            if ((stencilID <= 0 && colorWriteMask == ColorWriteMask.All) || baseMat == null)
                return baseMat;

            for (int i = 0; i < m_List.Count; ++i)
            {
                var ent = m_List[i];
                if (ent.baseMat == baseMat &&
                    ent.stencilId == stencilID &&
                    ent.operation == operation &&
                    ent.compareFunction == compareFunction &&
                    ent.readMask == readMask &&
                    ent.writeMask == writeMask &&
                    ent.colorMask == colorWriteMask)
                {
                    ++ent.count;
                    return ent.customMat;
                }
            }

            var newEnt = new MatEntry
            {
                count = 1,
                baseMat = baseMat,
                customMat = new Material(baseMat),
                stencilId = stencilID,
                operation = operation,
                compareFunction = compareFunction,
                readMask = readMask,
                writeMask = writeMask,
                colorMask = colorWriteMask,
                useAlphaClip = operation != StencilOp.Keep && writeMask > 0
            };

            newEnt.customMat.hideFlags = HideFlags.HideAndDontSave;
            newEnt.customMat.name = $"Stencil Id:{stencilID}, Op:{operation}, Comp:{compareFunction}, WriteMask:{writeMask}, ReadMask:{readMask}, ColorMask:{colorWriteMask} ({baseMat.name})";

            if (newEnt.customMat.HasProperty("_Stencil")) newEnt.customMat.SetInt("_Stencil", stencilID);
            if (newEnt.customMat.HasProperty("_StencilOp")) newEnt.customMat.SetInt("_StencilOp", (int)operation);
            if (newEnt.customMat.HasProperty("_StencilComp")) newEnt.customMat.SetInt("_StencilComp", (int)compareFunction);
            if (newEnt.customMat.HasProperty("_StencilReadMask")) newEnt.customMat.SetInt("_StencilReadMask", readMask);
            if (newEnt.customMat.HasProperty("_StencilWriteMask")) newEnt.customMat.SetInt("_StencilWriteMask", writeMask);
            if (newEnt.customMat.HasProperty("_ColorMask")) newEnt.customMat.SetInt("_ColorMask", (int)colorWriteMask);
            if (newEnt.customMat.HasProperty("_UseUIAlphaClip")) newEnt.customMat.SetInt("_UseUIAlphaClip", newEnt.useAlphaClip ? 1 : 0);

            if (newEnt.useAlphaClip)
                newEnt.customMat.EnableKeyword("UNITY_UI_ALPHACLIP");
            else
                newEnt.customMat.DisableKeyword("UNITY_UI_ALPHACLIP");

            m_List.Add(newEnt);
            return newEnt.customMat;
        }

        public static void Remove(Material customMat)
        {
            if (customMat == null) return;
            for (int i = 0; i < m_List.Count; ++i)
            {
                var ent = m_List[i];
                if (ent.customMat != customMat) continue;
                if (--ent.count == 0)
                {
                    Misc.DestroyImmediate(ent.customMat);
                    ent.baseMat = null;
                    m_List.RemoveAt(i);
                }
                return;
            }
        }

        public static void ClearAll()
        {
            for (int i = 0; i < m_List.Count; ++i)
            {
                var ent = m_List[i];
                Misc.DestroyImmediate(ent.customMat);
                ent.baseMat = null;
            }
            m_List.Clear();
        }

        internal static void ResetStaticsForDomainReload()
        {
            ClearAll();
        }
    }
}
