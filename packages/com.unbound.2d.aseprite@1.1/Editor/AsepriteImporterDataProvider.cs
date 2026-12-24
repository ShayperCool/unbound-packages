#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.U2D.Aseprite.Common;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.Aseprite
{
    internal abstract class AsepriteDataProviderBase
    {
        protected readonly AsepriteImporter dataProvider;

        protected AsepriteDataProviderBase(AsepriteImporter importer)
        {
            dataProvider = importer;
        }
    }

    internal class SpriteBoneDataProvider : AsepriteDataProviderBase, ISpriteBoneDataProvider
    {
        public SpriteBoneDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public List<SpriteBone> GetBones(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta?.spriteBone ?? new List<SpriteBone>();
        }

        public void SetBones(GUID guid, List<SpriteBone> bones)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.spriteBone = bones != null ? new List<SpriteBone>(bones) : new List<SpriteBone>();
            EditorUtility.SetDirty(dataProvider);
        }
    }

    internal class SpriteMeshDataProvider : AsepriteDataProviderBase, ISpriteMeshDataProvider
    {
        public SpriteMeshDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public Vertex2DMetaData[] GetVertices(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta?.vertices != null ? meta.vertices.ToArray() : Array.Empty<Vertex2DMetaData>();
        }

        public void SetVertices(GUID guid, Vertex2DMetaData[] vertices)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.vertices = vertices != null ? new List<Vertex2DMetaData>(vertices) : new List<Vertex2DMetaData>();
            EditorUtility.SetDirty(dataProvider);
        }

        public int[] GetIndices(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta?.indices ?? Array.Empty<int>();
        }

        public void SetIndices(GUID guid, int[] indices)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.indices = indices != null ? (int[])indices.Clone() : Array.Empty<int>();
            EditorUtility.SetDirty(dataProvider);
        }

        public Vector2Int[] GetEdges(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta?.edges ?? Array.Empty<Vector2Int>();
        }

        public void SetEdges(GUID guid, Vector2Int[] edges)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.edges = edges != null ? (Vector2Int[])edges.Clone() : Array.Empty<Vector2Int>();
            EditorUtility.SetDirty(dataProvider);
        }
    }

    internal class SpriteOutlineDataProvider : AsepriteDataProviderBase, ISpriteOutlineDataProvider
    {
        public SpriteOutlineDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            var result = new List<Vector2[]>();
            if (meta?.spriteOutline != null)
            {
                for (int i = 0; i < meta.spriteOutline.Count; i++)
                {
                    if (meta.spriteOutline[i]?.outline != null)
                        result.Add(meta.spriteOutline[i].outline);
                }
            }
            return result;
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            var list = new List<SpriteOutline>();
            if (data != null)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    if (data[i] != null)
                        list.Add(new SpriteOutline { outline = data[i] });
                }
            }
            meta.spriteOutline = list;
            EditorUtility.SetDirty(dataProvider);
        }

        public float GetTessellationDetail(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta != null ? meta.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.tessellationDetail = value;
            EditorUtility.SetDirty(dataProvider);
        }
    }

    internal class SpritePhysicsOutlineDataProvider : AsepriteDataProviderBase, ISpritePhysicsOutlineDataProvider
    {
        public SpritePhysicsOutlineDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public List<Vector2[]> GetOutlines(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            var result = new List<Vector2[]>();
            if (meta?.spritePhysicsOutline != null)
            {
                for (int i = 0; i < meta.spritePhysicsOutline.Count; i++)
                {
                    if (meta.spritePhysicsOutline[i]?.outline != null)
                        result.Add(meta.spritePhysicsOutline[i].outline);
                }
            }
            return result;
        }

        public void SetOutlines(GUID guid, List<Vector2[]> data)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            var list = new List<SpriteOutline>();
            if (data != null)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    if (data[i] != null)
                        list.Add(new SpriteOutline { outline = data[i] });
                }
            }
            meta.spritePhysicsOutline = list;
            EditorUtility.SetDirty(dataProvider);
        }

        public float GetTessellationDetail(GUID guid)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            return meta != null ? meta.tessellationDetail : 0f;
        }

        public void SetTessellationDetail(GUID guid, float value)
        {
            var meta = dataProvider.FindSpriteMetaData(guid);
            if (meta == null)
                return;
            meta.tessellationDetail = value;
            EditorUtility.SetDirty(dataProvider);
        }
    }

    internal class TextureDataProvider : AsepriteDataProviderBase, ITextureDataProvider
    {
        public TextureDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public Texture2D texture => dataProvider.GetImportedTexture2D();

        public Texture2D previewTexture => texture;

        public Texture2D GetReadableTexture2D()
        {
            var tex = texture;
            if (tex == null)
                return null;
            if (tex.isReadable)
                return tex;
            return InternalEditorBridge.CreateTemporaryDuplicate(tex, tex.width, tex.height);
        }

        public void GetTextureActualWidthAndHeight(out int width, out int height)
        {
            var importData = dataProvider.GetImportData();
            if (importData != null && importData.textureActualWidth > 0 && importData.textureActualHeight > 0)
            {
                width = importData.textureActualWidth;
                height = importData.textureActualHeight;
                return;
            }

            var tex = texture;
            if (tex != null)
            {
                width = tex.width;
                height = tex.height;
                return;
            }

            width = 0;
            height = 0;
        }
    }

    internal class SecondaryTextureDataProvider : AsepriteDataProviderBase, ISecondaryTextureDataProvider
    {
        public SecondaryTextureDataProvider(AsepriteImporter importer) : base(importer)
        {
        }

        public SecondarySpriteTexture[] textures
        {
            get => dataProvider.secondarySpriteTextures ?? Array.Empty<SecondarySpriteTexture>();
            set => dataProvider.secondarySpriteTextures = value;
        }
    }
}
#endif
