#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite.Common
{
    internal sealed class ImagePackNode
    {
        public RectInt rect;
        public int imageId = -1;
        public ImagePackNode left;
        public ImagePackNode right;

        public bool isLeaf => left == null && right == null;

        public ImagePackNode(RectInt rect)
        {
            this.rect = rect;
        }

        public bool TryInsert(int id, int width, int height, out RectInt placed)
        {
            if (!isLeaf)
            {
                if (left.TryInsert(id, width, height, out placed))
                    return true;
                return right.TryInsert(id, width, height, out placed);
            }

            if (imageId != -1)
            {
                placed = default;
                return false;
            }

            if (width > rect.width || height > rect.height)
            {
                placed = default;
                return false;
            }

            if (width == rect.width && height == rect.height)
            {
                imageId = id;
                placed = rect;
                return true;
            }

            int dw = rect.width - width;
            int dh = rect.height - height;

            // Split horizontally (left/right columns) first when dw >= dh so stacked items pack vertically in columns
            if (dw >= dh)
            {
                left = new ImagePackNode(new RectInt(rect.x, rect.y, width, rect.height));
                right = new ImagePackNode(new RectInt(rect.x + width, rect.y, dw, rect.height));
            }
            else
            {
                left = new ImagePackNode(new RectInt(rect.x, rect.y, rect.width, height));
                right = new ImagePackNode(new RectInt(rect.x, rect.y + height, rect.width, dh));
            }

            return left.TryInsert(id, width, height, out placed);
        }
    }
}
#endif
