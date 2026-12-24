#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Sprites
{
    internal abstract class SpriteDataProviderBase
    {
        protected readonly TextureImporterDataProvider dataProvider;

        protected SpriteDataProviderBase(TextureImporterDataProvider dp)
        {
            dataProvider = dp;
        }
    }

    internal class SpriteBoneDataTransfer : SpriteDataProviderBase, ISpriteBoneDataProvider
    {
        public SpriteBoneDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public List<SpriteBone> GetBones(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return LoadBonesFromProperty(sp);
        }

        public void SetBones(GUID guid, List<SpriteBone> bones)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.spriteBone = bones != null ? new List<SpriteBone>(bones) : new List<SpriteBone>();
        }

        internal static List<SpriteBone> LoadBonesFromProperty(SerializedProperty containerProp)
        {
            SerializedProperty bonesProp = containerProp?.FindPropertyRelative("m_Bones");
            int count = bonesProp != null ? bonesProp.arraySize : 0;
            var list = new List<SpriteBone>(count);
            for (int i = 0; i < count; i++)
            {
                SerializedProperty elem = bonesProp.GetArrayElementAtIndex(i);
                var bone = new SpriteBone
                {
                    name = elem.FindPropertyRelative("name")?.stringValue ?? string.Empty,
                    guid = elem.FindPropertyRelative("guid")?.stringValue ?? string.Empty,
                    position = elem.FindPropertyRelative("position")?.vector3Value ?? Vector3.zero,
                    rotation = elem.FindPropertyRelative("rotation")?.quaternionValue ?? Quaternion.identity,
                    length = elem.FindPropertyRelative("length")?.floatValue ?? 0f,
                    parentId = elem.FindPropertyRelative("parentId")?.intValue ?? -1,
                    color = (Color32)(elem.FindPropertyRelative("color")?.colorValue ?? Color.white)
                };
                list.Add(bone);
            }
            return list;
        }

        internal static void ApplyBonesToProperty(SerializedProperty containerProp, List<SpriteBone> bones)
        {
            SerializedProperty bonesProp = containerProp?.FindPropertyRelative("m_Bones");
            if (bonesProp == null)
                return;

            int count = bones != null ? bones.Count : 0;
            bonesProp.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                SpriteBone b = bones[i];
                SerializedProperty elem = bonesProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = elem.FindPropertyRelative("name");
                SerializedProperty guidProp = elem.FindPropertyRelative("guid");
                SerializedProperty posProp = elem.FindPropertyRelative("position");
                SerializedProperty rotProp = elem.FindPropertyRelative("rotation");
                SerializedProperty lenProp = elem.FindPropertyRelative("length");
                SerializedProperty parentProp = elem.FindPropertyRelative("parentId");
                SerializedProperty colorProp = elem.FindPropertyRelative("color");

                if (nameProp != null) nameProp.stringValue = b.name ?? string.Empty;
                if (guidProp != null) guidProp.stringValue = b.guid ?? string.Empty;
                if (posProp != null) posProp.vector3Value = b.position;
                if (rotProp != null) rotProp.quaternionValue = b.rotation;
                if (lenProp != null) lenProp.floatValue = b.length;
                if (parentProp != null) parentProp.intValue = b.parentId;
                if (colorProp != null) colorProp.colorValue = b.color;
            }
        }

        internal static void ClearBonesOnProperty(SerializedProperty containerProp)
        {
            SerializedProperty bonesProp = containerProp?.FindPropertyRelative("m_Bones");
            if (bonesProp != null && bonesProp.arraySize > 0)
                bonesProp.arraySize = 0;
        }
    }

    internal class SpriteMeshDataTransfer : SpriteDataProviderBase, ISpriteMeshDataProvider
    {
        public SpriteMeshDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public Vertex2DMetaData[] GetVertices(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return LoadVerticesFromProperty(sp);
        }

        public void SetVertices(GUID guid, Vertex2DMetaData[] vertices)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.vertices = vertices != null ? (Vertex2DMetaData[])vertices.Clone() : Array.Empty<Vertex2DMetaData>();
        }

        public int[] GetIndices(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return LoadIndicesFromProperty(sp);
        }

        public void SetIndices(GUID guid, int[] indices)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.indices = indices != null ? (int[])indices.Clone() : Array.Empty<int>();
        }

        public Vector2Int[] GetEdges(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return LoadEdgesFromProperty(sp);
        }

        public void SetEdges(GUID guid, Vector2Int[] edges)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.edges = edges != null ? (Vector2Int[])edges.Clone() : Array.Empty<Vector2Int>();
        }

        internal static Vertex2DMetaData[] LoadVerticesFromProperty(SerializedProperty containerProp)
        {
            SerializedProperty vertsProp = containerProp?.FindPropertyRelative("m_Vertices");
            SerializedProperty weightsProp = containerProp?.FindPropertyRelative("m_Weights");
            int vertCount = vertsProp != null ? vertsProp.arraySize : 0;
            if (vertCount == 0)
                return Array.Empty<Vertex2DMetaData>();

            int weightCount = weightsProp != null ? weightsProp.arraySize : 0;
            var result = new Vertex2DMetaData[vertCount];
            for (int i = 0; i < vertCount; i++)
            {
                var meta = new Vertex2DMetaData
                {
                    position = vertsProp.GetArrayElementAtIndex(i).vector2Value
                };

                if (i < weightCount)
                {
                    SerializedProperty wElem = weightsProp.GetArrayElementAtIndex(i);
                    meta.boneWeight = new BoneWeight
                    {
                        weight0 = wElem.FindPropertyRelative("weight[0]")?.floatValue ?? 0f,
                        weight1 = wElem.FindPropertyRelative("weight[1]")?.floatValue ?? 0f,
                        weight2 = wElem.FindPropertyRelative("weight[2]")?.floatValue ?? 0f,
                        weight3 = wElem.FindPropertyRelative("weight[3]")?.floatValue ?? 0f,
                        boneIndex0 = wElem.FindPropertyRelative("boneIndex[0]")?.intValue ?? 0,
                        boneIndex1 = wElem.FindPropertyRelative("boneIndex[1]")?.intValue ?? 0,
                        boneIndex2 = wElem.FindPropertyRelative("boneIndex[2]")?.intValue ?? 0,
                        boneIndex3 = wElem.FindPropertyRelative("boneIndex[3]")?.intValue ?? 0
                    };
                }

                result[i] = meta;
            }
            return result;
        }

        internal static int[] LoadIndicesFromProperty(SerializedProperty containerProp)
        {
            SerializedProperty indicesProp = containerProp?.FindPropertyRelative("m_Indices");
            int count = indicesProp != null ? indicesProp.arraySize : 0;
            if (count == 0)
                return Array.Empty<int>();

            var result = new int[count];
            for (int i = 0; i < count; i++)
                result[i] = indicesProp.GetArrayElementAtIndex(i).intValue;
            return result;
        }

        internal static Vector2Int[] LoadEdgesFromProperty(SerializedProperty containerProp)
        {
            SerializedProperty edgesProp = containerProp?.FindPropertyRelative("m_Edges");
            int count = edgesProp != null ? edgesProp.arraySize : 0;
            if (count == 0)
                return Array.Empty<Vector2Int>();

            var result = new Vector2Int[count];
            for (int i = 0; i < count; i++)
                result[i] = edgesProp.GetArrayElementAtIndex(i).vector2IntValue;
            return result;
        }

        internal static void ApplyVerticesToProperty(SerializedProperty containerProp, Vertex2DMetaData[] vertices)
        {
            SerializedProperty vertsProp = containerProp?.FindPropertyRelative("m_Vertices");
            SerializedProperty weightsProp = containerProp?.FindPropertyRelative("m_Weights");
            int count = vertices != null ? vertices.Length : 0;

            if (vertsProp != null)
            {
                vertsProp.arraySize = count;
                for (int i = 0; i < count; i++)
                    vertsProp.GetArrayElementAtIndex(i).vector2Value = vertices[i].position;
            }

            if (weightsProp != null)
            {
                weightsProp.arraySize = count;
                for (int i = 0; i < count; i++)
                {
                    BoneWeight bw = vertices[i].boneWeight;
                    SerializedProperty wElem = weightsProp.GetArrayElementAtIndex(i);
                    SerializedProperty w0 = wElem.FindPropertyRelative("weight[0]");
                    SerializedProperty w1 = wElem.FindPropertyRelative("weight[1]");
                    SerializedProperty w2 = wElem.FindPropertyRelative("weight[2]");
                    SerializedProperty w3 = wElem.FindPropertyRelative("weight[3]");
                    SerializedProperty b0 = wElem.FindPropertyRelative("boneIndex[0]");
                    SerializedProperty b1 = wElem.FindPropertyRelative("boneIndex[1]");
                    SerializedProperty b2 = wElem.FindPropertyRelative("boneIndex[2]");
                    SerializedProperty b3 = wElem.FindPropertyRelative("boneIndex[3]");

                    if (w0 != null) w0.floatValue = bw.weight0;
                    if (w1 != null) w1.floatValue = bw.weight1;
                    if (w2 != null) w2.floatValue = bw.weight2;
                    if (w3 != null) w3.floatValue = bw.weight3;
                    if (b0 != null) b0.intValue = bw.boneIndex0;
                    if (b1 != null) b1.intValue = bw.boneIndex1;
                    if (b2 != null) b2.intValue = bw.boneIndex2;
                    if (b3 != null) b3.intValue = bw.boneIndex3;
                }
            }
        }

        internal static void ClearVerticesOnProperty(SerializedProperty containerProp)
        {
            SerializedProperty vertsProp = containerProp?.FindPropertyRelative("m_Vertices");
            if (vertsProp != null && vertsProp.arraySize > 0)
                vertsProp.arraySize = 0;
            SerializedProperty weightsProp = containerProp?.FindPropertyRelative("m_Weights");
            if (weightsProp != null && weightsProp.arraySize > 0)
                weightsProp.arraySize = 0;
        }

        internal static void ApplyIndicesToProperty(SerializedProperty containerProp, int[] indices)
        {
            SerializedProperty indicesProp = containerProp?.FindPropertyRelative("m_Indices");
            if (indicesProp == null)
                return;

            int count = indices != null ? indices.Length : 0;
            indicesProp.arraySize = count;
            for (int i = 0; i < count; i++)
                indicesProp.GetArrayElementAtIndex(i).intValue = indices[i];
        }

        internal static void ClearIndicesOnProperty(SerializedProperty containerProp)
        {
            SerializedProperty indicesProp = containerProp?.FindPropertyRelative("m_Indices");
            if (indicesProp != null && indicesProp.arraySize > 0)
                indicesProp.arraySize = 0;
        }

        internal static void ApplyEdgesToProperty(SerializedProperty containerProp, Vector2Int[] edges)
        {
            SerializedProperty edgesProp = containerProp?.FindPropertyRelative("m_Edges");
            if (edgesProp == null)
                return;

            int count = edges != null ? edges.Length : 0;
            edgesProp.arraySize = count;
            for (int i = 0; i < count; i++)
                edgesProp.GetArrayElementAtIndex(i).vector2IntValue = edges[i];
        }

        internal static void ClearEdgesOnProperty(SerializedProperty containerProp)
        {
            SerializedProperty edgesProp = containerProp?.FindPropertyRelative("m_Edges");
            if (edgesProp != null && edgesProp.arraySize > 0)
                edgesProp.arraySize = 0;
        }
    }

    internal class SpriteOutlineDataTransfer : SpriteDataProviderBase, ISpriteOutlineDataProvider
    {
        public SpriteOutlineDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return LoadOutlinesFromProperty(sp, "m_Outline");
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.spriteOutline = CloneOutlines(data);
        }

        public float GetTessellationDetail(GUID guid)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            return sprite != null ? sprite.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.tessellationDetail = value;
        }

        internal static List<Vector2[]> CloneOutlines(List<Vector2[]> data)
        {
            if (data == null)
                return new List<Vector2[]>();
            var copy = new List<Vector2[]>(data.Count);
            for (int i = 0; i < data.Count; i++)
            {
                Vector2[] path = data[i];
                copy.Add(path != null ? (Vector2[])path.Clone() : Array.Empty<Vector2>());
            }
            return copy;
        }

        internal static List<Vector2[]> LoadOutlinesFromProperty(SerializedProperty containerProp, string propertyName)
        {
            SerializedProperty outlineProp = containerProp?.FindPropertyRelative(propertyName);
            int pathCount = outlineProp != null ? outlineProp.arraySize : 0;
            var result = new List<Vector2[]>(pathCount);
            for (int i = 0; i < pathCount; i++)
            {
                SerializedProperty pathProp = outlineProp.GetArrayElementAtIndex(i);
                int ptCount = pathProp.arraySize;
                var pts = new Vector2[ptCount];
                for (int j = 0; j < ptCount; j++)
                    pts[j] = pathProp.GetArrayElementAtIndex(j).vector2Value;
                result.Add(pts);
            }
            return result;
        }

        internal static void ApplyOutlinesToProperty(SerializedProperty containerProp, string propertyName, List<Vector2[]> outlines)
        {
            SerializedProperty outlineProp = containerProp?.FindPropertyRelative(propertyName);
            if (outlineProp == null)
                return;

            int pathCount = outlines != null ? outlines.Count : 0;
            outlineProp.arraySize = pathCount;
            for (int i = 0; i < pathCount; i++)
            {
                Vector2[] pts = outlines[i];
                int ptCount = pts != null ? pts.Length : 0;
                SerializedProperty pathProp = outlineProp.GetArrayElementAtIndex(i);
                pathProp.arraySize = ptCount;
                for (int j = 0; j < ptCount; j++)
                    pathProp.GetArrayElementAtIndex(j).vector2Value = pts[j];
            }
        }

        internal static void ClearOutlinesOnProperty(SerializedProperty containerProp, string propertyName)
        {
            SerializedProperty outlineProp = containerProp?.FindPropertyRelative(propertyName);
            if (outlineProp != null && outlineProp.arraySize > 0)
                outlineProp.arraySize = 0;
        }
    }

    internal class SpritePhysicsOutlineDataTransfer : SpriteDataProviderBase, ISpritePhysicsOutlineDataProvider
    {
        public SpritePhysicsOutlineDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            SerializedProperty sp = dataProvider.GetSpriteSerializedProperty(guid);
            return SpriteOutlineDataTransfer.LoadOutlinesFromProperty(sp, "m_PhysicsShape");
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.spritePhysicsOutline = SpriteOutlineDataTransfer.CloneOutlines(data);
        }

        public float GetTessellationDetail(GUID guid)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            return sprite != null ? sprite.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            SpriteDataExt sprite = dataProvider.GetSpriteData(guid);
            if (sprite != null)
                sprite.tessellationDetail = value;
        }
    }

    internal class SpriteTextureDataTransfer : SpriteDataProviderBase, ITextureDataProvider
    {
        private Texture2D m_CachedTexture;
        private Texture2D m_ReadableTexture;
        private bool m_TextureLoaded;

        public SpriteTextureDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        internal void Reset()
        {
            if (m_ReadableTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(m_ReadableTexture);
                m_ReadableTexture = null;
            }
            m_CachedTexture = null;
            m_TextureLoaded = false;
        }

        public Texture2D texture
        {
            get
            {
                if (!m_TextureLoaded)
                {
                    m_TextureLoaded = true;
                    TextureImporter ti = dataProvider.textureImporter;
                    if (ti != null && !string.IsNullOrEmpty(ti.assetPath))
                        m_CachedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ti.assetPath);
                }
                return m_CachedTexture;
            }
        }

        public Texture2D previewTexture => texture;

        public void GetTextureActualWidthAndHeight(out int width, out int height)
        {
            width = 0;
            height = 0;
            TextureImporter ti = dataProvider.textureImporter;
            if (ti != null)
                ti.GetWidthAndHeight(ref width, ref height);
        }

        public Texture2D GetReadableTexture2D()
        {
            if (m_ReadableTexture != null)
                return m_ReadableTexture;

            Texture2D src = texture;
            if (src == null)
                return null;

            Texture2D dup = SpriteUtility.CreateTemporaryDuplicate(src, src.width, src.height);
            if (dup != null)
                dup.filterMode = src.filterMode;
            m_ReadableTexture = dup;
            return m_ReadableTexture;
        }
    }

    internal class SpriteSecondaryTextureDataTransfer : SpriteDataProviderBase, ISecondaryTextureDataProvider
    {
        public SpriteSecondaryTextureDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public SecondarySpriteTexture[] textures
        {
            get => dataProvider.SecondaryTextures;
            set => dataProvider.SecondaryTextures = value;
        }
    }

    internal class SpriteCustomDataTransfer : SpriteDataProviderBase, ISpriteCustomDataProvider
    {
        public SpriteCustomDataTransfer(TextureImporterDataProvider dp) : base(dp)
        {
        }

        public IEnumerable<string> GetKeys() => dataProvider.GetCustomDataKeys();
        public void SetData(string key, string data) => dataProvider.SetCustomData(key, data);
        public void RemoveData(string key) => dataProvider.RemoveCustomData(key);
        public bool GetData(string key, out string data) => dataProvider.TryGetCustomData(key, out data);
    }
}
#endif
