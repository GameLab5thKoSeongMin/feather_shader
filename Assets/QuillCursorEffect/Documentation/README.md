# Quill Cursor Effect

This package provides a reusable Unity UI software cursor that displays a quill sprite and emits a procedural ink trail from the quill tip. The newest ink is near-black; older ink shifts toward pale ink and fades out.

## Package contents

- Runtime driver: `Assets/QuillCursorEffect/Runtime/Scripts/QuillCursorEffectDriver.cs`
- Procedural trail graphic: `Assets/QuillCursorEffect/Runtime/Scripts/QuillInkTrailGraphic.cs`
- Ink trail shader: `Assets/QuillCursorEffect/Runtime/Shaders/QuillInkTrail.shader`
- Ink trail material: `Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`
- Quill sprite: `Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png`
- Prefab: `Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab`
- Demo scene: `Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity`

## Use

Drag `Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab` into a scene. The prefab creates a Screen Space Overlay canvas, hides the system cursor while enabled, moves the quill cursor to the current pointer position, and draws a stroke trail from the pointer/hotspot position.

The cursor uses a pen-tip pivot model: the mouse pointer, click point, visible quill tip, and ink emission point are the same canvas-local coordinate. The trail does not emit from the center of the sprite.

The package does not use a large default visual offset. Alignment is controlled by `quillTipPixelFromTopLeft`; the final additional offset default is `(0, 0)` under the pivot model so the quill body is not pushed off-screen.

Runtime placement first resolves the mouse into package canvas-local space, then converts that point into the local space of `CursorRoot` and `InkTrailGraphic`. This keeps the visible quill tip aligned with the mouse even if a parent RectTransform uses a different pivot or stretch setup.

The default hierarchy is:

```text
QuillCursorEffect
  Canvas
    InkTrailGraphic
    CursorRoot
      CursorImage
```

`CursorImage` uses the package quill sprite with Unity's default UI image rendering. `InkTrailGraphic` uses `QuillInkTrail.mat`, which uses `QuillInkTrail.shader`.

## Tune the cursor

On `QuillCursorEffectDriver`:

- `Quill Tip Pixel From Top Left`: the visible pen-tip pixel in the cursor sprite, measured from the sprite's top-left corner.
- `Apply Tip Pivot On Enable`: applies the calculated RectTransform pivot when the prefab is enabled.
- `showHotspotDebugMarker`: optional tiny marker at the pointer/tip/ink coordinate for alignment checks.
- `Hide System Cursor`: hides Unity's system cursor while the component is active.
- `Hide System Cursor Only When Software Cursor Ready`: keeps the system cursor visible if the software cursor is not render-ready.
- `Log Visibility Debug`: logs cursor readiness details when enabled.
- `logGeometryDebug`: optional geometry log for pointer position, cursor pivot, rect size, tip pixel, calculated pivot, and the fixed `(0, 0)` additional offset.
- `Cursor Scale`: scales the quill sprite.
- `Sorting Order`: keeps the software cursor above ordinary UI.

For the default 32 by 48 sprite, the default tip pixel is `(3, 46)`. That becomes a normalized `CursorImage` pivot of approximately `(0.094, 0.042)`:

```text
pivot.x = 3 / 32
pivot.y = 1 - 46 / 48
```

Adjust `Quill Tip Pixel From Top Left` in Play Mode if the visible tip is slightly off the mouse pointer. Keep the value inside the assigned sprite rect; the runtime clamps invalid values and the validator checks geometry relative to the assigned sprite.

## Tune the ink trail

On `QuillInkTrailGraphic`:

- `Max Points`: maximum retained tip positions.
- `Lifetime`: seconds before ink fully expires.
- `Min Point Distance`: screen/UI distance before another trail point is added.
- `Stroke Width`: newest stroke width.
- `Old Width Multiplier`: width scale for older ink.
- `Newest Ink Color`: near-black default ink color.
- `Oldest Ink Color`: pale/faded old ink color.
- `Use Unscaled Time`: matches cursor timing by default.

The trail is a procedural UI stroke mesh, not duplicated quill sprites.

## Export

Export or copy the full folder:

`Assets/QuillCursorEffect/`

Keep `.meta` files with the assets so prefab, material, shader, script, and sprite references remain intact. See `Assets/QuillCursorEffect/Documentation/EXPORT_MANIFEST.md` for required files and safe-to-exclude documentation/sample files.

## Demo test

Open `Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity`, enter Play Mode, and verify:

1. The quill follows the mouse.
2. The system cursor is hidden.
3. The visible quill tip is exactly at the mouse pointer.
4. The ink trail starts from the visible quill tip, not the sprite center.
5. Newest ink is black or near-black.
6. Older ink becomes pale and fades smoothly.
7. No quill-shaped sprite ghosts appear.
