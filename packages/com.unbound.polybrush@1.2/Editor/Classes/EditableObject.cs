// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class EditableObject
    {
        internal GameObject gameObject { get; private set; }
        internal PolybrushMesh polybrushMesh { get; private set; }
        internal PolyMesh editMesh { get; private set; }
        internal Mesh originalMesh { get; private set; }
        internal MeshFilter meshFilter { get; private set; }
        internal MeshRenderer meshRenderer { get; private set; }
        internal SkinnedMeshRenderer skinnedMeshRenderer { get; private set; }
        internal MeshCollider meshCollider { get; private set; }
        internal bool isDirty { get; private set; }
        internal bool isProBuilderObject { get; private set; }

        internal EditableObject(GameObject go)
        {
            gameObject = go ?? throw new ArgumentNullException(nameof(go));
            meshFilter = go.GetComponent<MeshFilter>();
            meshRenderer = go.GetComponent<MeshRenderer>();
            skinnedMeshRenderer = go.GetComponent<SkinnedMeshRenderer>();
            meshCollider = go.GetComponent<MeshCollider>();
            isProBuilderObject = ProBuilderBridge.IsProBuilderMesh(go);

            polybrushMesh = go.GetComponent<PolybrushMesh>();
            if (polybrushMesh != null)
            {
                if (!polybrushMesh.isInitialized)
                    polybrushMesh.Initialize();
                originalMesh = polybrushMesh.sourceMesh ?? go.GetMesh();
                editMesh = polybrushMesh.polyMesh;
            }
            else
            {
                originalMesh = go.GetMesh();
                editMesh = new PolyMesh();
                if (originalMesh != null)
                    editMesh.InitializeWithUnityMesh(originalMesh);
            }
        }

        internal bool IsValid()
        {
            return gameObject != null && editMesh != null && editMesh.IsValid();
        }

        internal void EnsurePolybrushComponent()
        {
            if (gameObject == null)
                return;

            if (polybrushMesh == null)
            {
                PolyMesh prevEditMesh = editMesh;
                polybrushMesh = Undo.AddComponent<PolybrushMesh>(gameObject);
                polybrushMesh.Initialize();
                if (prevEditMesh != null && prevEditMesh.IsValid())
                {
                    polybrushMesh.polyMesh.CopyFrom(prevEditMesh);
                    prevEditMesh.ClearBuffers();
                    PolyMeshUtility.ClearCache(prevEditMesh);
                }
                editMesh = polybrushMesh.polyMesh;
            }
        }

        internal bool TryGetWorldBounds(out Bounds bounds)
        {
            if (meshRenderer != null)
            {
                bounds = meshRenderer.bounds;
                return true;
            }

            if (skinnedMeshRenderer != null)
            {
                bounds = skinnedMeshRenderer.bounds;
                return true;
            }

            bounds = default;
            return false;
        }

        internal void RebindAfterUndoRedo()
        {
            if (gameObject == null)
            {
                Cleanup();
                return;
            }

            if (polybrushMesh == null)
                polybrushMesh = gameObject.GetComponent<PolybrushMesh>();

            if (polybrushMesh != null)
            {
                if (!polybrushMesh.isInitialized)
                    polybrushMesh.Initialize();

                if (polybrushMesh.polyMesh != null && !ReferenceEquals(editMesh, polybrushMesh.polyMesh))
                {
                    if (editMesh != null)
                    {
                        editMesh.ClearBuffers();
                        PolyMeshUtility.ClearCache(editMesh);
                    }
                    editMesh = polybrushMesh.polyMesh;
                }

                if (editMesh != null)
                {
                    editMesh.MarkGeometryDirty();
                    polybrushMesh.SynchronizeWithMeshRenderer();
                    editMesh.RefreshComputeBuffers();
                }
            }
            else
            {
                if (editMesh != null)
                {
                    editMesh.ClearBuffers();
                    PolyMeshUtility.ClearCache(editMesh);
                }

                if (meshRenderer != null && meshRenderer.additionalVertexStreams != null)
                    meshRenderer.additionalVertexStreams = null;

                Mesh fallback = gameObject.GetMesh() ?? originalMesh;
                editMesh = new PolyMesh();
                if (fallback != null)
                    editMesh.InitializeWithUnityMesh(fallback);
            }
        }

        internal void Apply(bool rebuildMesh, bool optimize)
        {
            if (gameObject == null || editMesh == null)
                return;

            EnsurePolybrushComponent();

            if (rebuildMesh)
                editMesh.UpdateMeshFromData();

            if (isProBuilderObject)
                ProBuilderBridge.SyncFromPolyMesh(gameObject, editMesh);
            else
                polybrushMesh.SynchronizeWithMeshRenderer();

            editMesh.RefreshComputeBuffers();

            if (optimize && PrefUtility.rebuildColliders.value && meshCollider != null && editMesh.mesh != null)
            {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = editMesh.mesh;
            }

            isDirty = true;
            EditorUtility.SetDirty(gameObject);
            if (polybrushMesh != null)
                EditorUtility.SetDirty(polybrushMesh);
        }

        internal void Revert()
        {
            if (originalMesh != null && editMesh != null)
            {
                editMesh.InitializeWithUnityMesh(originalMesh);
                Apply(true, true);
                isDirty = false;
            }
        }

        internal void Cleanup()
        {
            if (editMesh != null)
            {
                editMesh.ClearBuffers();
                PolyMeshUtility.ClearCache(editMesh);
            }
        }
    }
}
