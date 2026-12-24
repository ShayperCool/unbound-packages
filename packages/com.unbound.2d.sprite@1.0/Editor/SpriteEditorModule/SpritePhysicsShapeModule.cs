#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    [RequireSpriteDataProvider(typeof(ISpritePhysicsOutlineDataProvider), typeof(ITextureDataProvider))]
    internal class SpritePhysicsShapeModule : SpriteOutlineModule
    {
        public SpritePhysicsShapeModule(ISpriteEditor sw, IEventSystem es, IUndoSystem us, IAssetDatabase ad)
            : base(sw, es, us, ad)
        {
        }

        public override string moduleName => "Custom Physics Shape";

        protected override List<Vector2[]> LoadOutlines(GUID guid)
        {
            var dp = spriteEditor?.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            return dp != null ? dp.GetOutlines(guid) : new List<Vector2[]>();
        }

        protected override float LoadTessellationDetail(GUID guid)
        {
            var dp = spriteEditor?.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            return dp != null ? dp.GetTessellationDetail(guid) : 0f;
        }

        protected override void SaveOutlines(GUID guid, List<Vector2[]> paths, float tessellationDetail)
        {
            var dp = spriteEditor?.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            if (dp != null)
            {
                dp.SetOutlines(guid, paths);
                dp.SetTessellationDetail(guid, tessellationDetail);
            }
        }
    }
}
#endif
