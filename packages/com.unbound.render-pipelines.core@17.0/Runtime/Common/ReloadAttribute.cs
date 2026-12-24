// Clean-room ReloadAttribute storing asset reload paths and package scope.
using System;

namespace UnityEngine.Rendering
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed partial class ReloadAttribute : Attribute
    {
        public readonly Package package;
        public readonly string[] paths;

        public ReloadAttribute(string[] paths, Package package = Package.Root)
        {
            this.paths = paths ?? Array.Empty<string>();
            this.package = package;
        }

        public ReloadAttribute(string path, Package package = Package.Root)
            : this(new[] { path }, package)
        {
        }

        public ReloadAttribute(string pathFormat, int rangeMin, int rangeMax, Package package = Package.Root)
        {
            int count = Math.Max(0, rangeMax - rangeMin);
            this.paths = new string[count];
            for (int i = 0; i < count; i++)
                this.paths[i] = string.Format(pathFormat, rangeMin + i);
            this.package = package;
        }

        public enum Package
        {
            Builtin = 0,
            Root = 1,
            BuiltinExtra = 2,
        }
    }
}
