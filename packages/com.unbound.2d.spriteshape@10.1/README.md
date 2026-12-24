# Unbound 2D SpriteShape (`com.unbound.2d.spriteshape@10.1`)

Clean-room MIT-licensed replacement package for 2D SpriteShape (`>=10.0.0 <11.0.0`).

Provides:
- `SpriteShape` profile asset (`AngleRange`, `CornerSprite`, tiled fill texture, fill offset, 9-slice border control)
- `Spline`, `SplineControlPoint`, `BezierUtility`, `SplineUtility`
- `SpriteShapeController` with zero-allocation steady-state job scheduling, custom `SpriteShapeGeometryCreator` / `SpriteShapeGeometryModifier` extension hooks, `EdgeCollider2D` / `PolygonCollider2D` baking, URP 2D shadow contour hooks, and `SpriteShapeGeometryCache`
- `SpriteShapeObjectPlacement` (`Auto` and `Manual` placement along splines with normal alignment)
- Clean-room Editor inspectors, tools, default placeholder assets, and `Hidden/InternalSpritesInspector` shader
