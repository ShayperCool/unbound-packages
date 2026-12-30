// Clean-room regression tests for UGUI Image late-bound SpriteAtlas tracking.
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace UnityEngine.UI.Tests
{
    [TestFixture]
    public class ImageLateBoundSpriteAtlasRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Owned = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Owned.Count - 1; i >= 0; i--)
            {
                if (m_Owned[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Owned[i]);
            }
            m_Owned.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            m_Owned.Add(obj);
            return obj;
        }

        private static void SetMember(object target, string name, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = target.GetType();
            var prop = type.GetProperty(name, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, value);
                return;
            }
            var field = type.GetField(name, flags);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }
            throw new MissingMemberException(type.FullName, name);
        }

        private static Sprite CreateUnboundSprite(string name, Rect rect)
        {
            var sprite = (Sprite)Activator.CreateInstance(typeof(Sprite), nonPublic: true);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            SetMember(sprite, "m_Rect", rect);
            SetMember(sprite, "m_PixelsPerUnit", 100f);
            return sprite;
        }

        private static void BindSpriteTexture(Sprite sprite, Texture2D tex, Rect atlasRect)
        {
            SetMember(sprite, "m_Texture", tex);
            SetMember(sprite, "m_AtlasRect", (Rect?)atlasRect);
        }

        private static void RaiseAtlasRegistered(SpriteAtlas atlas)
        {
            var eventField = typeof(SpriteAtlasManager).GetField("atlasRegistered", BindingFlags.Static | BindingFlags.NonPublic);
            if (eventField?.GetValue(null) is Action<SpriteAtlas> del)
                del.Invoke(atlas);
        }

        [Test]
        public void Image_WithLateBoundNullTextureSprite_RebuildsOnAtlasRegistered_AndIgnoresUnrelatedControl()
        {
            var canvasGo = Track(new GameObject("Canvas"));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var targetGo = Track(new GameObject("TargetImage"));
            targetGo.transform.SetParent(canvasGo.transform, false);
            var targetImg = targetGo.AddComponent<Image>();

            var controlGo = Track(new GameObject("ControlImage"));
            controlGo.transform.SetParent(canvasGo.transform, false);
            var controlImg = controlGo.AddComponent<Image>();

            var disabledGo = Track(new GameObject("DisabledImage"));
            disabledGo.transform.SetParent(canvasGo.transform, false);
            var disabledImg = disabledGo.AddComponent<Image>();
            disabledGo.SetActive(false);

            var boundTex = Track(new Texture2D(32, 32, TextureFormat.RGBA32, false));
            var boundSprite = Track(CreateUnboundSprite("BoundSprite", new Rect(0, 0, 16, 16)));
            var unrelatedSprite = Track(CreateUnboundSprite("UnrelatedSprite", new Rect(0, 0, 16, 16)));
            var disabledSprite = Track(CreateUnboundSprite("DisabledSprite", new Rect(0, 0, 16, 16)));

            Assert.IsNull(boundSprite.texture, "Precondition: late-bound sprite has null texture before atlas registration");

            targetImg.sprite = boundSprite;
            controlImg.sprite = unrelatedSprite;
            disabledImg.sprite = disabledSprite;

            // Flush initial dirty state so we can observe whether atlasRegistered marks each Image dirty.
            targetImg.Rebuild(CanvasUpdate.PreRender);
            controlImg.Rebuild(CanvasUpdate.PreRender);

            int targetDirtyCount = 0;
            int controlDirtyCount = 0;
            int disabledDirtyCount = 0;
            targetImg.RegisterDirtyMaterialCallback(() => targetDirtyCount++);
            controlImg.RegisterDirtyMaterialCallback(() => controlDirtyCount++);
            disabledImg.RegisterDirtyMaterialCallback(() => disabledDirtyCount++);

            var atlas = Track(new SpriteAtlas { name = "LateAtlas", hideFlags = HideFlags.HideAndDontSave });
            // Register a serialized render data entry matching boundSprite so SpriteAtlas.CanBindTo returns true.
            var rdMapField = typeof(SpriteAtlas).GetField("m_SerializedRenderDataMap", BindingFlags.Instance | BindingFlags.NonPublic);
            var rdNestedType = typeof(SpriteAtlas).GetNestedType("SerializedRenderData", BindingFlags.NonPublic);
            Assert.IsNotNull(rdMapField, "Expected Unbound SpriteAtlas.m_SerializedRenderDataMap");
            Assert.IsNotNull(rdNestedType, "Expected Unbound SpriteAtlas.SerializedRenderData");

            var key = ("0123456789abcdef0123456789abcdef", 21300000L);
            SetMember(boundSprite, "m_SerializedRenderDataKey", ((string, long)?)key);
            SetMember(disabledSprite, "m_SerializedRenderDataKey", ((string, long)?)key);
            var rdEntry = Activator.CreateInstance(rdNestedType);
            rdNestedType.GetField("Texture", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(rdEntry, boundTex);
            var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(ValueTuple<string, long>), rdNestedType);
            var dict = Activator.CreateInstance(dictType);
            dictType.GetMethod("Add")?.Invoke(dict, new object[] { key, rdEntry });
            rdMapField.SetValue(atlas, dict);

            BindSpriteTexture(boundSprite, boundTex, new Rect(0, 0, 16, 16));
            RaiseAtlasRegistered(atlas);

            Assert.Greater(targetDirtyCount, 0, "Enabled Image waiting on late-bound sprite must be marked dirty when its SpriteAtlas registers");
            Assert.AreSame(boundTex, targetImg.mainTexture, "Target Image mainTexture must now return the bound atlas page texture");
            Assert.AreEqual(0, controlDirtyCount, "Control Image whose sprite is not in the registered atlas must not be dirtied");
            Assert.AreEqual(0, disabledDirtyCount, "Disabled Image must not stay tracked while disabled");
        }
    }
}
