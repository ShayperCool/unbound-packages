namespace UnityEditor.VFX
{
    public static class VFXTemplateHelper
    {
        public static bool TryGetTemplate(string vfxPath, out VFXTemplateDescriptor template)
        {
            var importer = (VisualEffectImporter)AssetImporter.GetAtPath(vfxPath);
            var prop = importer.templateProperty;
            if (string.IsNullOrEmpty(prop.name))
            {
                template = default;
                return false;
            }
            template = new VFXTemplateDescriptor
            {
                assetGuid = AssetDatabase.AssetPathToGUID(vfxPath),
                name = prop.name,
                category = prop.category,
                description = prop.description,
                icon = prop.icon,
                thumbnail = prop.thumbnail,
            };
            return true;
        }

        public static bool TrySetTemplate(string vfxPath, VFXTemplateDescriptor template)
        {
            var importer = (VisualEffectImporter)AssetImporter.GetAtPath(vfxPath);
            importer.templateProperty = new VFXTemplate
            {
                name = template.name ?? string.Empty,
                category = template.category ?? string.Empty,
                description = template.description ?? string.Empty,
                icon = template.icon,
                thumbnail = template.thumbnail,
            };
            importer.SaveAndReimport();
            return true;
        }
    }
}
