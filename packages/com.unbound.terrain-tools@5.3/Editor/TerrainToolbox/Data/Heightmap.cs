namespace UnityEngine.TerrainTools
{
    internal class Heightmap
    {
        public enum Mode
        {
            Global = 0,
            Batch = 1,
        }

        public enum Depth
        {
            Bit8 = 1,
            Bit16 = 2,
        }

        public enum Flip
        {
            None = 0,
            Horizontal = 1,
            Vertical = 2,
        }

        public enum Format
        {
            PNG = 0,
            TGA = 1,
            RAW = 2,
        }
    }
}
