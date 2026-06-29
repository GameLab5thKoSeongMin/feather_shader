# Implementation Notes

## Software cursor

The package uses a UI software cursor so the quill sprite and ink trail can be drawn entirely inside Unity UI. `QuillCursorEffectDriver` owns pointer tracking, cursor visibility, pen-tip pivot placement, and trail emission.

The driver converts the pointer screen position once into canvas-local space. That `pointerCanvasLocal` value is the single source of truth:

```text
pointerCursorRootLocal = ConvertCanvasLocalPoint(pointerCanvasLocal, CursorRoot)
pointerTrailLocal = ConvertCanvasLocalPoint(pointerCanvasLocal, InkTrailGraphic)
CursorImage.anchoredPosition = pointerCursorRootLocal
InkTrailGraphic.AddTipPosition(pointerTrailLocal)
```

`CursorImage` has a RectTransform pivot derived from `Quill Tip Pixel From Top Left`, so its visible pen tip sits at the pointer after conversion into `CursorRoot` local space. This keeps the mouse pointer, click point, quill tip, and ink emission point aligned even when parent RectTransform pivots differ.

For the default 32 by 48 sprite, `Quill Tip Pixel From Top Left` is `(3, 46)`, which gives a normalized pivot of approximately `(0.094, 0.042)`.

## Geometry and offset safety

The cursor body is positioned by pivot, not by a large visual offset. There is no active legacy `hotspotOffset`, `cursorOffset`, `visualOffset`, or `tipOffset` field in the runtime driver. The final additional offset is treated as `(0, 0)` by default.

`EnsureCursorGeometryDefaults()` runs during setup. It repairs zero cursor size from the assigned sprite, forces `CursorImage` scale to `Vector3.one`, clamps `quillTipPixelFromTopLeft` inside the sprite rect, applies the normalized pivot, and clears an extreme initialized anchored position.

`logGeometryDebug` is disabled by default. When enabled, it logs pointer screen position, pointer canvas-local position, `CursorImage` anchored position, pivot, rect size, `quillTipPixelFromTopLeft`, calculated normalized pivot, the fixed `(0, 0)` additional offset, and render-readiness.

The editor validator checks the same model. It fails if canvas-local coordinates are applied directly to child RectTransforms, simulates center and edge pointer positions, requires the center-screen cursor rect to be fully visible, allows edge clipping, and verifies that the pivot point remains exactly on the pointer.

## Procedural ink trail

`QuillInkTrailGraphic` derives from `MaskableGraphic`. It stores recent tip positions in fixed arrays, ages them over time, and builds a strip mesh in `OnPopulateMesh`.

`InkTrailGraphic` is stretched to the package canvas with a bottom-left pivot, matching the canvas-local coordinate space used by the driver. It does not read the cursor image transform and does not depend on the sprite center.

The newest point is rendered with `Newest Ink Color`, and older points interpolate toward `Oldest Ink Color` while alpha fades. Width also tapers with age through `Old Width Multiplier`.

No runtime GameObjects are created for trail segments. `Update()` does not instantiate or destroy objects per frame.

## Shader and material

The active trail material is:

`Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`

It uses:

`Assets/QuillCursorEffect/Runtime/Shaders/QuillInkTrail.shader`

The shader is a transparent Unity UI shader that consumes vertex color from the procedural mesh and supports standard UI clipping and alpha clipping.

The quill sprite body uses Unity's default UI Image rendering. It does not require a custom cursor-direction shader.

## Visibility safety

`QuillCursorEffectDriver` applies cursor visibility defaults on `Awake` / `OnEnable`, not every frame. It forces the package canvas and cursor image scale to `Vector3.one`, keeps the cursor image enabled with alpha above zero, clears any accidental custom material on the cursor image, and raises the canvas sorting order to at least `10000`.

System cursor hiding is guarded by `IsSoftwareCursorRenderReady`. If the software cursor is not ready to render, the system cursor remains visible and the driver logs a warning with the failed readiness reason. This avoids a state where both cursors are invisible.

## Removed legacy behavior

The previous default used a directional quill shader and pooled quill-shaped sprite afterimages. That behavior is not active in the package anymore. The old runtime shader/material were removed from the active runtime folders because the active prefab no longer references them.

## Portability

The package is self-contained under `Assets/QuillCursorEffect/`. Copy that folder, including `.meta` files, into another Unity project. The active prefab does not reference project-specific scene objects or assets outside the package.
