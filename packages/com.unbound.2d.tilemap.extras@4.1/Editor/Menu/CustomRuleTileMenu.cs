// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

namespace UnityEditor
{
    internal static class CustomRuleTileMenu
    {
        [MenuItem("Assets/Create/2D/Tiles/Custom Rule Tile Script", false, 89)]
        private static void CreateCustomRuleTileScript()
        {
            string template =
                "using UnityEngine;\n" +
                "using UnityEngine.Tilemaps;\n\n" +
                "[CreateAssetMenu]\n" +
                "public class CustomRuleTile : RuleTile<CustomRuleTile.Neighbor>\n" +
                "{\n" +
                "    public class Neighbor : RuleTile.TilingRuleOutput.Neighbor\n" +
                "    {\n" +
                "        public const int Null = 3;\n" +
                "        public const int NotNull = 4;\n" +
                "    }\n\n" +
                "    public override bool RuleMatch(int neighbor, TileBase tile)\n" +
                "    {\n" +
                "        switch (neighbor)\n" +
                "        {\n" +
                "            case Neighbor.Null: return tile == null;\n" +
                "            case Neighbor.NotNull: return tile != null;\n" +
                "        }\n" +
                "        return base.RuleMatch(neighbor, tile);\n" +
                "    }\n" +
                "}\n";

            ProjectWindowUtil.CreateAssetWithContent("NewCustomRuleTile.cs", template);
        }
    }
}
