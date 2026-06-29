# Export Manifest

Recommended export folder:

`Assets/QuillCursorEffect/`

Include `.meta` files with every exported asset. Unity prefab, material, shader, script, scene, and sprite references rely on those GUIDs.

Cursor alignment is controlled by `quillTipPixelFromTopLeft`, not by a large arbitrary offset. The package validates cursor geometry relative to the assigned sprite and treats the default additional offset as `(0, 0)`.

The runtime converts the pointer from package canvas-local space into each target RectTransform local space before moving `CursorImage` or emitting ink, so exported prefabs remain aligned when RectTransform pivots differ.

## Required runtime files

- `Assets/QuillCursorEffect/Runtime/Scripts/QuillCursorEffectDriver.cs`
- `Assets/QuillCursorEffect/Runtime/Scripts/QuillInkTrailGraphic.cs`
- `Assets/QuillCursorEffect/Runtime/Shaders/QuillInkTrail.shader`
- `Assets/QuillCursorEffect/Runtime/Materials/QuillInkTrail.mat`
- `Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png`
- `Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab`

## Recommended support files

- `Assets/QuillCursorEffect/Editor/QuillCursorEffectValidation.cs`
- `Assets/QuillCursorEffect/Documentation/README.md`
- `Assets/QuillCursorEffect/Documentation/IMPLEMENTATION_NOTES.md`
- `Assets/QuillCursorEffect/Documentation/VALIDATION_REPORT.md`
- `Assets/QuillCursorEffect/Documentation/EXPORT_MANIFEST.md`

## Sample files

- `Assets/QuillCursorEffect/Samples/Demo/QuillCursorEffect_Demo.unity`

## Optional files

None. The old quill-shaped afterimage behavior was removed from the active package instead of preserved as an optional legacy feature.

## Geometry export notes

- Preserve `Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png` and its `.meta` file with the prefab.
- Preserve `Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab` and its `.meta` file so `quillTipPixelFromTopLeft` and serialized references remain intact.
- The default 32 by 48 sprite uses `quillTipPixelFromTopLeft = (3, 46)`, giving a normalized pivot of approximately `(0.094, 0.042)`.
- If the sprite is replaced in another project, run the validator so geometry is checked against the assigned sprite.
- Do not add a large arbitrary offset to align the cursor; tune `quillTipPixelFromTopLeft` instead.

## Safe to exclude for runtime-only export

If you only need the runtime prefab in another project, you may exclude:

- `Assets/QuillCursorEffect/Samples/`
- `Assets/QuillCursorEffect/Documentation/`
- `Assets/QuillCursorEffect/Editor/`

Do not exclude any file under:

- `Assets/QuillCursorEffect/Runtime/`

Do not exclude `.meta` files for assets you keep.
