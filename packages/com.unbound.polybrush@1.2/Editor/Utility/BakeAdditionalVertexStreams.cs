// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BakeAdditionalVertexStreams : EditorWindow
    {
        private bool m_OnlySelected = true;
        private bool m_RemovePolybrushComponentAfterBake = false;
        private Vector2 m_ScrollPosition;

        internal static void OpenWindow()
        {
            var window = GetWindow<BakeAdditionalVertexStreams>(true, "Bake Vertex Streams");
            window.minSize = new Vector2(360f, 220f);
            window.Show();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Bake Polybrush Vertex Streams", PolyGUI.headerStyle);
            EditorGUILayout.HelpBox(
                "Bakes Polybrush Additional Vertex Streams into standalone Mesh assets and assigns them to the target MeshFilter.",
                MessageType.Info);

            m_OnlySelected = EditorGUILayout.ToggleLeft("Bake Selected Objects Only", m_OnlySelected);
            m_RemovePolybrushComponentAfterBake = EditorGUILayout.ToggleLeft(
                "Remove PolybrushMesh Component After Baking",
                m_RemovePolybrushComponentAfterBake);

            List<PolybrushMesh> targets = CollectTargets();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Eligible PolybrushMesh Objects: {targets.Count}", EditorStyles.boldLabel);

            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition, GUILayout.ExpandHeight(true));
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null) continue;
                EditorGUILayout.ObjectField(t.gameObject, typeof(GameObject), true);
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(targets.Count == 0))
            {
                if (GUILayout.Button("Bake To Mesh Assets", GUILayout.Height(28f)))
                    BakeAll(targets);
            }
        }

        List<PolybrushMesh> CollectTargets()
        {
            var result = new List<PolybrushMesh>();
            if (m_OnlySelected)
            {
                var selected = Selection.gameObjects;
                for (int i = 0; i < selected.Length; i++)
                {
                    var pbm = selected[i].GetComponent<PolybrushMesh>();
                    if (pbm != null && pbm.polyMesh != null && pbm.polyMesh.IsValid())
                        result.Add(pbm);
                }
            }
            else
            {
                var all = Object.FindObjectsByType<PolybrushMesh>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].polyMesh != null && all[i].polyMesh.IsValid())
                        result.Add(all[i]);
                }
            }
            return result;
        }

        void BakeAll(List<PolybrushMesh> targets)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                var pbm = targets[i];
                if (pbm == null || pbm.polyMesh == null || !pbm.polyMesh.IsValid())
                    continue;

                Mesh baked = PolyEditorUtility.SaveMeshAsset(pbm.polyMesh.ToUnityMesh(), pbm.gameObject.name + "_Baked");
                if (baked == null)
                    continue;

                pbm.RemoveAdditionalVertexStreams();

                if (m_RemovePolybrushComponentAfterBake)
                {
                    GameObject go = pbm.gameObject;
                    MeshFilter mf = go.GetComponent<MeshFilter>();
                    SkinnedMeshRenderer smr = go.GetComponent<SkinnedMeshRenderer>();

                    // Destroy PolybrushMesh before assigning the baked asset so OnDestroy's
                    // original-mesh restoration does not overwrite the baked MeshFilter mesh.
                    Undo.DestroyObjectImmediate(pbm);

                    if (mf != null)
                    {
                        Undo.RecordObject(mf, "Bake Vertex Streams");
                        mf.sharedMesh = baked;
                        EditorUtility.SetDirty(mf);
                    }
                    else if (smr != null)
                    {
                        Undo.RecordObject(smr, "Bake Vertex Streams");
                        smr.sharedMesh = baked;
                        EditorUtility.SetDirty(smr);
                    }
                }
                else
                {
                    pbm.SetMesh(baked);
                }
            }
        }
    }
}
