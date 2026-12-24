#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor.ProjectWindowCallback;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D
{
    internal static class MenuItems
    {
        private const string k_V2TexturesRoot = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";
        private const string k_V1TexturesRoot = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/";

        internal class DoCreateSpriteAtlas : EndNameEditAction
        {
            public int sides;

            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                var atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, pathName);
                AssetDatabase.SaveAssets();
                ProjectWindowUtil.ShowCreatedAsset(atlas);
            }
        }

        private static Sprite LoadDefaultSprite(string fileName, bool v2 = true)
        {
            string primary = (v2 ? k_V2TexturesRoot : k_V1TexturesRoot) + fileName;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(primary);
            if (sprite != null)
                return sprite;

            string fallback = (v2
                ? "Packages/com.unbound.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/"
                : "Packages/com.unbound.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/") + fileName;
            return AssetDatabase.LoadAssetAtPath<Sprite>(fallback);
        }

        private static GameObject CreateSpriteObject(string name, string textureFile, MenuCommand menuCommand, bool v2 = true, params Type[] extraComponents)
        {
            var go = ItemCreationUtility.CreateGameObject(name, menuCommand, typeof(SpriteRenderer));
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.sprite = LoadDefaultSprite(textureFile, v2);
            if (extraComponents != null)
            {
                for (int i = 0; i < extraComponents.Length; i++)
                {
                    if (extraComponents[i] != null)
                        go.AddComponent(extraComponents[i]);
                }
            }
            return go;
        }

        [MenuItem("Assets/Create/2D/Sprites/Triangle", false, 1)]
        private static void CreateSpriteAssetTriangle() =>
            ItemCreationUtility.CreateAssetFromTemplate("Triangle.png", k_V2TexturesRoot + "Triangle.png");

        [MenuItem("Assets/Create/2D/Sprites/Square", false, 2)]
        private static void CreateSpriteAssetSquare() =>
            ItemCreationUtility.CreateAssetFromTemplate("Square.png", k_V2TexturesRoot + "Square.png");

        [MenuItem("Assets/Create/2D/Sprites/Circle", false, 3)]
        private static void CreateSpriteAssetCircle() =>
            ItemCreationUtility.CreateAssetFromTemplate("Circle.png", k_V2TexturesRoot + "Circle.png");

        [MenuItem("Assets/Create/2D/Sprites/Capsule", false, 4)]
        private static void CreateSpriteAssetCapsule() =>
            ItemCreationUtility.CreateAssetFromTemplate("Capsule.png", k_V2TexturesRoot + "Capsule.png");

        [MenuItem("Assets/Create/2D/Sprites/Isometric Diamond", false, 5)]
        private static void CreateSpriteAssetIsometricDiamond() =>
            ItemCreationUtility.CreateAssetFromTemplate("Isometric Diamond.png", k_V2TexturesRoot + "IsometricDiamond.png");

        [MenuItem("Assets/Create/2D/Sprites/Hexagon Flat-Top", false, 6)]
        private static void CreateSpriteAssetHexagonFlatTop() =>
            ItemCreationUtility.CreateAssetFromTemplate("Hexagon Flat-Top.png", k_V2TexturesRoot + "HexagonFlatTop.png");

        [MenuItem("Assets/Create/2D/Sprites/Hexagon Pointed-Top", false, 7)]
        private static void CreateSpriteAssetHexagonPointTop() =>
            ItemCreationUtility.CreateAssetFromTemplate("Hexagon Pointed-Top.png", k_V2TexturesRoot + "HexagonPointTop.png");

        [MenuItem("Assets/Create/2D/Sprites/9-Sliced", false, 8)]
        private static void CreateSpriteAsset9Sliced() =>
            ItemCreationUtility.CreateAssetFromTemplate("9-Sliced.png", k_V2TexturesRoot + "9Sliced.png");

        [MenuItem("Assets/Create/2D/Sprite Atlas", false, 20)]
        private static void CreateSpriteAtlasAsset()
        {
            var action = ScriptableObject.CreateInstance<DoCreateSpriteAtlas>();
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(0, action, "New Sprite Atlas.spriteatlasv2", null, null);
        }

        [MenuItem("GameObject/2D Object/Sprites/Triangle", false, 1)]
        private static void CreateGameObjectTriangle(MenuCommand menuCommand) =>
            CreateSpriteObject("Triangle", "Triangle.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Square", false, 2)]
        private static void CreateGameObjectSquare(MenuCommand menuCommand) =>
            CreateSpriteObject("Square", "Square.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Circle", false, 3)]
        private static void CreateGameObjectCircle(MenuCommand menuCommand) =>
            CreateSpriteObject("Circle", "Circle.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Capsule", false, 4)]
        private static void CreateGameObjectCapsule(MenuCommand menuCommand) =>
            CreateSpriteObject("Capsule", "Capsule.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Isometric Diamond", false, 5)]
        private static void CreateGameObjectIsometricDiamond(MenuCommand menuCommand) =>
            CreateSpriteObject("Isometric Diamond", "IsometricDiamond.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Hexagon Flat-Top", false, 6)]
        private static void CreateGameObjectHexagonFlatTop(MenuCommand menuCommand) =>
            CreateSpriteObject("Hexagon Flat-Top", "HexagonFlatTop.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/Hexagon Pointed-Top", false, 7)]
        private static void CreateGameObjectHexagonPointTop(MenuCommand menuCommand) =>
            CreateSpriteObject("Hexagon Pointed-Top", "HexagonPointTop.png", menuCommand);

        [MenuItem("GameObject/2D Object/Sprites/9-Sliced", false, 8)]
        private static void CreateGameObject9Sliced(MenuCommand menuCommand)
        {
            var go = CreateSpriteObject("9-Sliced", "9Sliced.png", menuCommand);
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.drawMode = SpriteDrawMode.Sliced;
        }

        [MenuItem("GameObject/2D Object/Physics/Static Sprite", false, 20)]
        private static void CreateGameObjectStaticSprite(MenuCommand menuCommand) =>
            CreateSpriteObject("Static Sprite", "Square.png", menuCommand, true, typeof(BoxCollider2D));

        [MenuItem("GameObject/2D Object/Physics/Dynamic Sprite", false, 21)]
        private static void CreateGameObjectDynamicSprite(MenuCommand menuCommand) =>
            CreateSpriteObject("Dynamic Sprite", "Circle.png", menuCommand, true, typeof(CircleCollider2D), typeof(Rigidbody2D));

        [MenuItem("GameObject/2D Object/Sprite Mask", false, 30)]
        private static void CreateGameObjectSpriteMask(MenuCommand menuCommand)
        {
            var go = ItemCreationUtility.CreateGameObject("Sprite Mask", menuCommand, typeof(SpriteMask));
            var mask = go.GetComponent<SpriteMask>();
            if (mask != null)
                mask.sprite = LoadDefaultSprite("CircleMask.png", false);
        }
    }
}
#endif
