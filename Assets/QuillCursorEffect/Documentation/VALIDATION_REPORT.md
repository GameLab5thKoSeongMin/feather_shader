# Validation Report

Validation date: 2026-06-29

Latest validation run: 2026-06-29

Unity version used: `6000.3.9f1`

Latest coordinate-space follow-up: 2026-06-29

Unity batchmode rerun after the coordinate-space follow-up was not executed in this pass because launching the Unity editor was blocked by the execution approval/usage limit. The previous Unity batchmode validation passed before this follow-up. Static checks confirmed the active driver no longer applies canvas-local coordinates directly to child RectTransforms.

Package path:

`Assets/QuillCursorEffect/`

## Manual issue reported

The quill cursor body was reported as not visible in Play Mode even though compile, prefab references, and demo scene loading passed.

Latest manual follow-up reported that the cursor image could be pushed off-screen by unsafe offset or hotspot geometry. The active runtime did not contain a large legacy offset field, but geometry safety was strengthened so future serialized offset or pivot regressions are caught.

A later manual follow-up reported that the mouse cursor position and the quill image position still did not match. Static inspection found a coordinate-space risk: the driver converted the pointer into `Canvas` local space, then used that same numeric value directly for `CursorImage` and `InkTrailGraphic`, even though those child RectTransforms can have different local coordinate origins when pivots or stretch settings differ.

## Diagnosis and fix

Static validation found the cursor sprite reference, image alpha, image size, image scale, and cursor material state were valid after the earlier Canvas-scale fix. The remaining package-level visibility risks were:

- Canvas sorting order was still `5000`, which can be hidden behind high-order project UI.
- The serialized Canvas did not force override sorting.
- The driver hid the system cursor before confirming that the software cursor was render-ready, allowing a failure mode where both cursors could be invisible.

Fixes applied:

- Raised default `sortingOrder` to `10000`.
- Set prefab Canvas `overrideSorting` to enabled and `sortingOrder` to `10000`.
- Added `hideSystemCursorOnlyWhenSoftwareCursorReady`, enabled by default.
- Added `IsSoftwareCursorRenderReady(out reason)` readiness validation in the driver.
- Added `EnsureCursorVisibilityDefaults()` for one-time setup on `Awake` / `OnEnable`.
- Added optional `logVisibilityDebug`, disabled by default.
- Extended the package validator to fail on likely cursor-body invisibility causes.

## Geometry / offset validation

Passed.

The active cursor coordinate model is:

- mouse pointer = click point = visible quill tip = ink emission point
- `pointerCanvasLocal` is converted into `CursorRoot` local space before setting `CursorImage.anchoredPosition`
- `pointerCanvasLocal` is converted into `InkTrailGraphic` local space before `AddTipPosition`
- `CursorImage.pivot` is derived from `quillTipPixelFromTopLeft`

Legacy offset found: no active `hotspotOffset`, `cursorOffset`, `visualOffset`, or `tipOffset` field exists in `QuillCursorEffectDriver.cs`.

Action taken:

- Added `EnsureCursorGeometryDefaults()` runtime repair.
- Added `logGeometryDebug`, disabled by default.
- Geometry readiness is now part of `IsSoftwareCursorRenderReady`.
- Validator fails on unexpected serialized offset properties.
- Validator treats the final additional offset default as `(0, 0)`.
- Validator fails if canvas-local coordinates are applied directly to child RectTransforms.
- Updated driver now converts `pointerCanvasLocal` through `canvasRect.TransformPoint(...)` and each target RectTransform's `InverseTransformPoint(...)` before moving the cursor image or emitting ink.

For the package sprite:

- sprite size: `32x48`
- `quillTipPixelFromTopLeft`: `(3, 46)`
- normalized pivot: approximately `(0.094, 0.042)`

Simulated position validation passed:

- center-screen cursor rect is fully visible
- left, right, top, and bottom edge pointer positions keep the pivot on the pointer
- edge clipping is allowed
- no simulated displacement exceeds the sprite size

Export manifest validation passed. The manifest documents required runtime files, `.meta` preservation, `quillTipPixelFromTopLeft`, large arbitrary offset avoidance, and validation relative to the assigned sprite.

## Package location

The active package exists at `Assets/QuillCursorEffect/`.

No additional `QuillCursorEffect` package folder was found under a nested `Assets/**/Assets/QuillCursorEffect/` path during the cleanup pass.

## Active runtime files

- `Assets/QuillCursorEffect/Runtime/Scripts/QuillCursorEffectDriver.cs`
- `Assets/QuillCursorEffect/Runtime/Scripts/QuillInkTrailGraphic.cs`
- `Assets/QuillCursorEffect/Runtime/Shaders/QuillInkTrail.shader`
- `Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`
- `Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png`
- `Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab`
- `Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity`

## Removed old assets

The old directional cursor assets were removed from active runtime folders after prefab migration:

- `Assets/QuillCursorEffect/Runtime/Shaders/QuillCursorDirectional.shader`
- `Assets/QuillCursorEffect/Runtime/Materials/QuillCursorDirectional.mat`

No `Optional/` legacy folder is required because the active package does not preserve the old afterimage behavior.

## Texture import validation

Passed.

`Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png` is imported as:

- Texture Type: Sprite
- Sprite Mode: Single
- Filter Mode: Point
- Compression: None
- Mip Maps: Off
- Alpha Is Transparency: enabled
- Pixels Per Unit: 32

## Prefab validation

Passed.

`Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab` contains:

- `QuillCursorEffect`
- `Canvas`
- `InkTrailGraphic`
- `CursorRoot`
- `CursorImage`

Validation confirmed:

- no missing scripts
- no missing serialized references
- root object has `QuillCursorEffectDriver`
- `InkTrailGraphic` has `QuillInkTrailGraphic`
- `InkTrailGraphic` uses `Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`
- `CursorImage` uses `Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png`
- `CursorImage` has no custom old material assigned
- `CursorImage` pivot is set from the default quill tip pixel `(3, 46)`
- `CursorImage` normalized pivot is approximately `(0.094, 0.042)`
- `CursorImage` anchors are set for canvas-local bottom-left coordinates
- `Canvas` local scale is `Vector3.one`
- `Canvas` render mode is Screen Space Overlay
- `Canvas` override sorting is enabled
- `Canvas` sorting order is at least `10000`
- `CursorImage` local scale is `Vector3.one`
- `CursorImage` is enabled and alpha is greater than zero
- `CursorImage` size is `32x48`
- `CursorImage` material is null / default UI material
- `CursorImage` does not use `QuillInkTrail.mat`
- `CursorImage` pivot is inside `[0,1]`
- `quillTipPixelFromTopLeft` is inside the sprite rect
- old `AfterimageRoot` is not present
- active prefab does not reference `Optional/` assets
- active prefab does not reference unrelated project assets under `Assets/`

## Shader/material validation

Passed.

Active material:

`Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`

Active shader:

`Assets/QuillCursorEffect/Runtime/Shaders/QuillInkTrail.shader`

Validation confirmed the material uses the package-local shader, the shader is supported by Unity, and the shader uses transparent UI rendering with UI clip support.

## Script validation

Passed.

`QuillCursorEffectDriver.cs`:

- hides/restores the system cursor
- hides the system cursor only after software cursor readiness is confirmed
- keeps the system cursor visible and logs a warning if readiness fails
- forces the package canvas RectTransform local scale back to `Vector3.one`
- keeps Canvas sorting order at least `10000`
- converts pointer screen position to canvas-local `pointerCanvasLocal`
- converts `pointerCanvasLocal` into `CursorRoot` local space before moving `CursorImage`
- applies a quill-tip RectTransform pivot derived from `quillTipPixelFromTopLeft`
- repairs unsafe startup geometry in `EnsureCursorGeometryDefaults()`
- logs optional `logGeometryDebug` details only when enabled
- converts `pointerCanvasLocal` into `InkTrailGraphic` local space before trail emission
- no longer uses cursor center or `CursorRoot` as the ink source
- contains no active afterimage code
- does not instantiate or destroy objects in `Update()`
- does not reference project-specific gameplay managers

`QuillInkTrailGraphic.cs`:

- stores recent tip positions
- builds a procedural UI stroke mesh
- expects points in its own stretched canvas-local coordinate space
- fades newest black ink toward pale old ink
- uses internal fixed buffers
- does not instantiate or destroy objects in `Update()`

## Demo scene validation

Passed.

Unity batchmode opened:

`Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity`

The scene contains an instance of:

`Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab`

## Compile result

Passed.

Unity batchmode validation was run with:

`C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe`

The log includes:

- `Tundra build success`
- `Loaded scene 'Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity'`
- `QuillCursorEffect validation passed.`

Validation log:

`Logs/QuillCursorEffectValidation.log`

A non-blocking Unity licensing message appeared in the log: `Access token is unavailable; failed to update`. It did not prevent compilation or validation.

## Play Mode automation

Not automated.

Batchmode validation confirms compile, references, shader/material assignment, and demo-scene loadability. It does not verify interactive visual feel.

## Manual Play Mode checks

1. Confirm the quill follows the mouse.
2. Confirm the quill cursor body is visible.
3. Confirm the system cursor hides only after the quill cursor is render-ready.
4. Confirm the visible quill tip is exactly at the mouse pointer.
5. Confirm the ink trail starts from the visible quill tip, not the sprite center.
6. Confirm newest ink is black or near-black.
7. Confirm older ink becomes white/pale.
8. Confirm trail fades smoothly.
9. Confirm no quill-shaped sprite ghosts remain.
10. Adjust `quillTipPixelFromTopLeft` if the visible tip is slightly off.
