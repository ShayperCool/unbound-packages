using System;
using UnityEngine;
using UnityEngine.ProBuilder.Shapes;

namespace UnityEngine.ProBuilder
{
    public static class ShapeFactory
    {
        public static ProBuilderMesh Instantiate<T>(PivotLocation pivotType = PivotLocation.Center) where T : Shape, new()
        {
            return Instantiate(typeof(T), pivotType);
        }

        public static ProBuilderMesh Instantiate(Type shapeType, PivotLocation pivotType = PivotLocation.Center)
        {
            if (shapeType == null)
                throw new ArgumentNullException(nameof(shapeType));
            if (!typeof(Shape).IsAssignableFrom(shapeType) || shapeType.IsAbstract)
                throw new ArgumentException($"Type '{shapeType.FullName}' does not derive from Shape.", nameof(shapeType));

            var shape = (Shape)Activator.CreateInstance(shapeType);
            return InstantiateInternal(shape, pivotType);
        }

        public static ProBuilderMesh Instantiate(Shape shape)
        {
            if (shape == null)
                throw new ArgumentNullException(nameof(shape));
            return InstantiateInternal(shape, PivotLocation.Center);
        }

        private static ProBuilderMesh InstantiateInternal(Shape shape, PivotLocation pivotType)
        {
            var pb = ProBuilderMesh.Create();
            string shapeName = shape.GetType().Name;
            var attr = (ShapeAttribute)Attribute.GetCustomAttribute(shape.GetType(), typeof(ShapeAttribute));
            if (attr != null && !string.IsNullOrEmpty(attr.name))
                shapeName = attr.name;
            pb.gameObject.name = shapeName;

            var pbShape = pb.gameObject.AddComponent<ProBuilderShape>();
            pbShape.shape = shape;
            pbShape.size = Vector3.one;
            pbShape.rotation = Quaternion.identity;
            pbShape.Rebuild();

            if (pivotType == PivotLocation.FirstVertex && pb.positionsInternal != null && pb.positionsInternal.Length > 0)
            {
                Vector3 shift = -pb.positionsInternal[0];
                var pos = pb.positionsInternal;
                for (int i = 0; i < pos.Length; i++) pos[i] += shift;
                pb.ToMesh();
                pb.Refresh();
            }

            return pb;
        }
    }
}
