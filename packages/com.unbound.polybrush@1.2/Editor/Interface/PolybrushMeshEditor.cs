// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(PolybrushMesh))]
    public class PolybrushMeshEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var meshComp = target as PolybrushMesh;
            if (meshComp == null)
                return;

            bool isSkinned = meshComp.type == PolybrushMesh.ObjectType.SkinnedMesh;

            using (new EditorGUI.DisabledScope(isSkinned))
            {
                EditorGUI.BeginChangeCheck();
                var newMode = (PolybrushMesh.Mode)EditorGUILayout.EnumPopup("Storage Mode", meshComp.mode);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(meshComp, "Change PolybrushMesh Mode");
                    for (int i = 0; i < targets.Length; i++)
                    {
                        if (targets[i] is PolybrushMesh pbm)
                        {
                            pbm.mode = newMode;
                            EditorUtility.SetDirty(pbm);
                        }
                    }
                }
            }

            if (isSkinned)
            {
                EditorGUILayout.HelpBox(
                    "SkinnedMeshRenderer targets store sculpted geometry in Mesh mode.",
                    MessageType.Info);
            }
            else if (meshComp.mode == PolybrushMesh.Mode.AdditionalVertexStream && !meshComp.CanApplyAdditionalVertexStreams())
            {
                EditorGUILayout.HelpBox(
                    "Additional Vertex Streams cannot be applied because the base mesh vertex count differs from the stored PolyMesh.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Export Mesh Asset"))
            {
                if (meshComp.polyMesh != null && meshComp.polyMesh.IsValid())
                    PolyEditorUtility.SaveMeshAsset(meshComp.polyMesh.ToUnityMesh(), meshComp.gameObject.name + "_Polybrush");
            }

            if (GUILayout.Button("Delete"))
            {
                if (EditorUtility.DisplayDialog(
                    "Delete PolybrushMesh",
                    "Remove the PolybrushMesh component and restore the original mesh?",
                    "Delete",
                    "Cancel"))
                {
                    for (int i = 0; i < targets.Length; i++)
                    {
                        if (targets[i] is PolybrushMesh pbm)
                            Undo.DestroyObjectImmediate(pbm);
                    }
                }
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
