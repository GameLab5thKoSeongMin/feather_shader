using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuillCursorEffect.Editor
{
    public static class QuillCursorEffectValidation
    {
        const string PackageRoot = "Assets/QuillCursorEffect";
        const string DriverScriptPath = PackageRoot + "/Runtime/Scripts/QuillCursorEffectDriver.cs";
        const string TrailScriptPath = PackageRoot + "/Runtime/Scripts/QuillInkTrailGraphic.cs";
        const string ShaderPath = PackageRoot + "/Runtime/Shaders/QuillInkTrail.shader";
        const string MaterialPath = PackageRoot + "/Runtime/Materials/QuillInkTrail.mat";
        const string TexturePath = PackageRoot + "/Runtime/Textures/feather_pen.png";
        const string PrefabPath = PackageRoot + "/Runtime/Prefabs/QuillCursorEffect.prefab";
        const string DemoScenePath = PackageRoot + "/Samples/Demo/QuillCursorEffect_Demo.unity";
        const string OldShaderPath = PackageRoot + "/Runtime/Shaders/QuillCursorDirectional.shader";
        const string OldMaterialPath = PackageRoot + "/Runtime/Materials/QuillCursorDirectional.mat";

        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh();

                ValidateAsset<MonoScript>(DriverScriptPath);
                ValidateAsset<MonoScript>(TrailScriptPath);
                Shader shader = ValidateAsset<Shader>(ShaderPath);
                Material material = ValidateAsset<Material>(MaterialPath);
                Sprite sprite = ValidateAsset<Sprite>(TexturePath);
                GameObject prefab = ValidateAsset<GameObject>(PrefabPath);
                ValidateAsset<SceneAsset>(DemoScenePath);

                ValidateRemovedLegacyAssets();
                ValidateSpriteImportSettings(TexturePath);
                ValidateShader(shader);
                ValidateMaterial(material, shader);
                ValidateScripts();
                ValidatePrefab(prefab, material, sprite);
                ValidateDemoScene();
                ValidateDocumentationAndExportManifest();

                Debug.Log("QuillCursorEffect validation passed.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("QuillCursorEffect validation failed: " + exception);
                EditorApplication.Exit(1);
            }
        }

        static T ValidateAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException("Missing asset at " + path);

            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("Missing GUID for " + path);

            return asset;
        }

        static void ValidateRemovedLegacyAssets()
        {
            if (AssetDatabase.LoadMainAssetAtPath(OldShaderPath) != null)
                throw new InvalidOperationException("Old directional shader still exists in active runtime shaders.");

            if (AssetDatabase.LoadMainAssetAtPath(OldMaterialPath) != null)
                throw new InvalidOperationException("Old directional material still exists in active runtime materials.");
        }

        static void ValidateSpriteImportSettings(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Texture importer not found for " + path);

            if (importer.textureType != TextureImporterType.Sprite)
                throw new InvalidOperationException("Texture Type is not Sprite.");

            if (importer.spriteImportMode != SpriteImportMode.Single)
                throw new InvalidOperationException("Sprite Mode is not Single.");

            if (importer.filterMode != FilterMode.Point)
                throw new InvalidOperationException("Filter Mode is not Point.");

            if (importer.mipmapEnabled)
                throw new InvalidOperationException("Mip Maps are enabled.");

            if (!importer.alphaIsTransparency)
                throw new InvalidOperationException("Alpha Is Transparency is disabled.");

            if (Mathf.Abs(importer.spritePixelsPerUnit - 32f) > 0.001f)
                throw new InvalidOperationException("Pixels Per Unit is not 32.");

            TextureImporterPlatformSettings settings = importer.GetDefaultPlatformTextureSettings();
            if (settings.textureCompression != TextureImporterCompression.Uncompressed)
                throw new InvalidOperationException("Texture Compression is not None.");

            ValidateTextureHasVisibleAlpha(path);
        }

        static void ValidateShader(Shader shader)
        {
            if (!shader.isSupported)
                throw new InvalidOperationException("Shader is not supported by this editor.");

            string source = File.ReadAllText(ShaderPath);
            string[] requiredSnippets =
            {
                "Shader \"QuillCursorEffect/UI/Quill Ink Trail\"",
                "_Tint",
                "\"Queue\" = \"Transparent\"",
                "Blend SrcAlpha OneMinusSrcAlpha",
                "UNITY_UI_CLIP_RECT",
                "UNITY_UI_ALPHACLIP"
            };

            foreach (string snippet in requiredSnippets)
            {
                if (!source.Contains(snippet, StringComparison.Ordinal))
                    throw new InvalidOperationException("Ink shader is missing: " + snippet);
            }
        }

        static void ValidateMaterial(Material material, Shader shader)
        {
            if (material.shader != shader)
                throw new InvalidOperationException("Ink material does not reference the package ink shader.");

            if (material.shader == null || material.shader.name == "Hidden/InternalErrorShader")
                throw new InvalidOperationException("Ink material shader is missing or invalid.");
        }

        static void ValidateScripts()
        {
            string driver = File.ReadAllText(DriverScriptPath);
            string trail = File.ReadAllText(TrailScriptPath);

            string[] driverSnippets =
            {
                "Responsibility:",
                "Cursor.visible = false",
                "Cursor.visible = true",
                "quillTipPixelFromTopLeft",
                "applyTipPivotOnEnable",
                "GetPointerPosition",
                "TryGetPointerCanvasLocal",
                "ConvertCanvasLocalPoint",
                "EmitInk",
                "IsSoftwareCursorRenderReady",
                "EnsureCursorVisibilityDefaults",
                "EnsureCursorGeometryDefaults",
                "hideSystemCursorOnlyWhenSoftwareCursorReady",
                "logGeometryDebug",
                "additionalOffset=(0.0, 0.0)",
                "pointerCursorRootLocal",
                "pointerTrailLocal",
                "cursorRect.anchoredPosition = pointerCursorRootLocal",
                "inkTrailGraphic?.AddTipPosition(pointerTrailLocal)"
            };

            foreach (string snippet in driverSnippets)
            {
                if (!driver.Contains(snippet, StringComparison.Ordinal))
                    throw new InvalidOperationException("Driver script sanity check failed, missing: " + snippet);
            }

            if (driver.Contains("Afterimage", StringComparison.Ordinal) || driver.Contains("afterimage", StringComparison.Ordinal))
                throw new InvalidOperationException("Driver still contains afterimage code.");

            string[] dangerousOffsetFields =
            {
                "hotspotOffset",
                "cursorOffset",
                "visualOffset",
                "tipOffset"
            };

            foreach (string fieldName in dangerousOffsetFields)
            {
                if (driver.Contains(fieldName, StringComparison.Ordinal))
                    throw new InvalidOperationException("Driver still contains old offset field: " + fieldName);
            }

            if (driver.Contains("cursorRoot.position", StringComparison.Ordinal) ||
                driver.Contains("cursorRoot.anchoredPosition", StringComparison.Ordinal))
                throw new InvalidOperationException("Driver still moves CursorRoot instead of CursorImage tip pivot.");

            if (driver.Contains("cursorRect.anchoredPosition = pointerCanvasLocal", StringComparison.Ordinal) ||
                driver.Contains("inkTrailGraphic?.AddTipPosition(pointerCanvasLocal)", StringComparison.Ordinal))
                throw new InvalidOperationException("Driver applies canvas-local coordinates directly to child RectTransforms.");

            ValidateUpdateBodyHasNoObjectLifetimeCalls(driver, "void Update()");

            string[] trailSnippets =
            {
                "MaskableGraphic",
                "AddTipPosition",
                "OnPopulateMesh",
                "maxPoints",
                "newestInkColor",
                "oldestInkColor",
                "RemoveExpiredPoints"
            };

            foreach (string snippet in trailSnippets)
            {
                if (!trail.Contains(snippet, StringComparison.Ordinal))
                    throw new InvalidOperationException("Trail graphic sanity check failed, missing: " + snippet);
            }

            ValidateUpdateBodyHasNoObjectLifetimeCalls(trail, "void Update()");

            if (driver.Contains("GameManager", StringComparison.Ordinal) ||
                driver.Contains("SceneManager.LoadScene", StringComparison.Ordinal) ||
                trail.Contains("GameManager", StringComparison.Ordinal) ||
                trail.Contains("SceneManager.LoadScene", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Runtime scripts appear to reference project-specific gameplay systems.");
            }
        }

        static void ValidatePrefab(GameObject prefab, Material material, Sprite sprite)
        {
            if (!prefab.activeSelf)
                throw new InvalidOperationException("Prefab root is inactive.");

            int missingScripts = CountMissingScripts(prefab);
            if (missingScripts > 0)
                throw new InvalidOperationException("Prefab has missing scripts: " + missingScripts);

            foreach (Component component in prefab.GetComponentsInChildren<Component>(true))
                ValidateSerializedReferences(component);

            QuillCursorEffectDriver driver = prefab.GetComponent<QuillCursorEffectDriver>();
            if (driver == null)
                throw new InvalidOperationException("Prefab root is missing QuillCursorEffectDriver.");

            if (prefab.GetComponentInChildren<Canvas>(true) == null)
                throw new InvalidOperationException("Prefab is missing a Canvas.");

            Canvas canvas = prefab.GetComponentInChildren<Canvas>(true);
            if (!canvas.gameObject.activeSelf)
                throw new InvalidOperationException("Canvas GameObject is inactive.");

            if (!canvas.enabled)
                throw new InvalidOperationException("Canvas component is disabled.");

            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                throw new InvalidOperationException("Canvas render mode must be Screen Space Overlay.");

            if (!canvas.overrideSorting)
                throw new InvalidOperationException("Canvas override sorting must be enabled.");

            if (canvas.sortingOrder < 10000)
                throw new InvalidOperationException("Canvas sorting order must be at least 10000.");

            if ((canvas.transform.localScale - Vector3.one).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException("Canvas local scale must be one so the cursor is visible.");

            ValidateCanvasGroupVisibility(canvas.transform);

            QuillInkTrailGraphic trailGraphic = prefab.GetComponentInChildren<QuillInkTrailGraphic>(true);
            if (trailGraphic == null)
                throw new InvalidOperationException("Prefab is missing InkTrailGraphic.");

            if (trailGraphic.material != material)
                throw new InvalidOperationException("InkTrailGraphic does not use the package ink material.");

            if (trailGraphic.raycastTarget)
                throw new InvalidOperationException("InkTrailGraphic has Raycast Target enabled.");

            if (FindChildRecursive(prefab.transform, "AfterimageRoot") != null)
                throw new InvalidOperationException("Prefab still contains AfterimageRoot.");

            Transform cursorImageTransform = FindChildRecursive(prefab.transform, "CursorImage");
            if (cursorImageTransform == null)
                throw new InvalidOperationException("Prefab is missing CursorImage.");

            if (!cursorImageTransform.gameObject.activeSelf)
                throw new InvalidOperationException("CursorImage GameObject is inactive.");

            Image cursorImage = cursorImageTransform.GetComponent<Image>();
            if (cursorImage == null)
                throw new InvalidOperationException("CursorImage is missing a Unity UI Image component.");

            if (cursorImage.raycastTarget)
                throw new InvalidOperationException("CursorImage has Raycast Target enabled.");

            if (!cursorImage.enabled || cursorImage.color.a <= 0f)
                throw new InvalidOperationException("CursorImage is disabled or fully transparent.");

            if (cursorImage.sprite != sprite)
                throw new InvalidOperationException("CursorImage sprite is not package-local.");

            RectTransform cursorRect = cursorImage.transform as RectTransform;
            if (cursorRect == null)
                throw new InvalidOperationException("CursorImage is missing RectTransform.");

            if (cursorRect.anchorMin != Vector2.zero || cursorRect.anchorMax != Vector2.zero)
                throw new InvalidOperationException("CursorImage anchors should use canvas-local bottom-left coordinates.");

            if ((cursorRect.localScale - Vector3.one).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException("CursorImage local scale must be one.");

            if (cursorRect.sizeDelta.x <= 0f || cursorRect.sizeDelta.y <= 0f)
                throw new InvalidOperationException("CursorImage RectTransform size is zero.");

            if (Mathf.Abs(cursorRect.sizeDelta.x - sprite.rect.width) > 0.001f ||
                Mathf.Abs(cursorRect.sizeDelta.y - sprite.rect.height) > 0.001f)
                throw new InvalidOperationException("CursorImage size does not match the sprite rect.");

            SerializedObject serializedCursorImage = new SerializedObject(cursorImage);
            UnityEngine.Object cursorMaterial = serializedCursorImage.FindProperty("m_Material").objectReferenceValue;
            if (cursorMaterial != null)
                throw new InvalidOperationException("CursorImage should use default Unity UI Image rendering, not a custom old material.");

            if (cursorMaterial == material)
                throw new InvalidOperationException("CursorImage must not use the ink trail material.");

            SerializedObject serializedDriver = new SerializedObject(driver);
            Vector2 tipPixel = serializedDriver.FindProperty("quillTipPixelFromTopLeft").vector2Value;
            if ((tipPixel - new Vector2(3f, 46f)).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException("Driver quillTipPixelFromTopLeft is not the default (3, 46).");

            ValidateNoDangerousOffsetProperties(serializedDriver, sprite);

            if (!serializedDriver.FindProperty("applyTipPivotOnEnable").boolValue)
                throw new InvalidOperationException("Driver does not apply the quill tip pivot on enable.");

            if (!serializedDriver.FindProperty("hideSystemCursorOnlyWhenSoftwareCursorReady").boolValue)
                throw new InvalidOperationException("System cursor hiding is not guarded by software cursor readiness.");

            if (serializedDriver.FindProperty("logGeometryDebug").boolValue)
                throw new InvalidOperationException("Geometry debug logging must be disabled by default.");

            if (serializedDriver.FindProperty("sortingOrder").intValue < 10000)
                throw new InvalidOperationException("Driver sorting order must be at least 10000.");

            ValidateObjectReference(serializedDriver, "cursorSprite", TexturePath);
            ValidateObjectReference(serializedDriver, "inkTrailGraphic", PrefabPath);
            ValidateCursorGeometry(cursorRect, sprite, tipPixel);
            ValidateSimulatedGeometry(cursorRect, sprite);
        }

        static void ValidateNoDangerousOffsetProperties(SerializedObject serializedDriver, Sprite sprite)
        {
            SerializedProperty iterator = serializedDriver.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (!iterator.propertyPath.Contains("offset", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (iterator.propertyType == SerializedPropertyType.Vector2)
                {
                    Vector2 offset = iterator.vector2Value;
                    if (Mathf.Abs(offset.x) > sprite.rect.width || Mathf.Abs(offset.y) > sprite.rect.height)
                        throw new InvalidOperationException(iterator.propertyPath + " is large enough to push the cursor off-screen.");

                    if (offset != Vector2.zero)
                        throw new InvalidOperationException(iterator.propertyPath + " must default to (0, 0) under the pen-tip pivot model.");

                    continue;
                }

                throw new InvalidOperationException("Unexpected serialized offset property remains on the driver: " + iterator.propertyPath);
            }
        }

        static void ValidateCursorGeometry(RectTransform cursorRect, Sprite sprite, Vector2 tipPixel)
        {
            if (cursorRect.sizeDelta.x <= 0f || cursorRect.sizeDelta.y <= 0f)
                throw new InvalidOperationException("CursorImage size is zero.");

            if ((cursorRect.localScale - Vector3.one).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException("CursorImage scale is not one.");

            if (!IsPivotValid(cursorRect.pivot))
                throw new InvalidOperationException("CursorImage pivot is outside the normalized 0..1 range.");

            if (!IsTipInsideSprite(tipPixel, sprite.rect.size))
                throw new InvalidOperationException("quillTipPixelFromTopLeft is outside the assigned sprite rect.");

            Vector2 expectedPivot = new Vector2(
                tipPixel.x / sprite.rect.width,
                1f - tipPixel.y / sprite.rect.height);

            if ((cursorRect.pivot - expectedPivot).sqrMagnitude > 0.000001f)
                throw new InvalidOperationException("CursorImage pivot is not derived from quillTipPixelFromTopLeft.");
        }

        static void ValidateSimulatedGeometry(RectTransform cursorRect, Sprite sprite)
        {
            Rect canvasRect = new Rect(0f, 0f, 1920f, 1080f);
            Vector2 spriteSize = sprite.rect.size;
            Vector2[] pointerPositions =
            {
                new Vector2(canvasRect.width * 0.5f, canvasRect.height * 0.5f),
                new Vector2(0f, canvasRect.height * 0.5f),
                new Vector2(canvasRect.width, canvasRect.height * 0.5f),
                new Vector2(canvasRect.width * 0.5f, canvasRect.height),
                new Vector2(canvasRect.width * 0.5f, 0f)
            };

            for (int i = 0; i < pointerPositions.Length; i++)
            {
                Vector2 pointer = pointerPositions[i];
                Rect cursorBounds = CalculateCursorBounds(pointer, spriteSize, cursorRect.pivot);
                Vector2 pivotPoint = new Vector2(
                    cursorBounds.xMin + spriteSize.x * cursorRect.pivot.x,
                    cursorBounds.yMin + spriteSize.y * cursorRect.pivot.y);

                if ((pivotPoint - pointer).sqrMagnitude > 0.000001f)
                    throw new InvalidOperationException("Simulated cursor pivot does not stay on the pointer.");

                if (!IsFinite(cursorBounds.min) || !IsFinite(cursorBounds.max))
                    throw new InvalidOperationException("Simulated cursor bounds are not finite.");

                if ((cursorBounds.center - pointer).magnitude > spriteSize.magnitude)
                    throw new InvalidOperationException("Simulated cursor is displaced by more than its sprite size.");

                if (i == 0 && !ContainsRect(canvasRect, cursorBounds))
                    throw new InvalidOperationException("Center-screen simulated cursor is not fully visible.");
            }
        }

        static void ValidateDemoScene()
        {
            Scene scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
            int activePrefabInstanceCount = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                    if (source != null &&
                        AssetDatabase.GetAssetPath(source) == PrefabPath &&
                        PrefabUtility.GetOutermostPrefabInstanceRoot(transform.gameObject) == transform.gameObject &&
                        transform.gameObject.activeInHierarchy)
                    {
                        activePrefabInstanceCount++;
                    }

                    foreach (Component component in transform.GetComponents<Component>())
                        ValidateSerializedReferences(component);
                }
            }

            if (activePrefabInstanceCount == 0)
                throw new InvalidOperationException("Demo scene does not contain an active package prefab instance.");

            if (activePrefabInstanceCount > 1)
                throw new InvalidOperationException("Demo scene contains duplicate active package prefab instances.");
        }

        static void ValidateTextureHasVisibleAlpha(string path)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path)))
                    throw new InvalidOperationException("Could not decode cursor texture.");

                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a > 0)
                        return;
                }

                throw new InvalidOperationException("Cursor texture alpha is entirely transparent.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        static void ValidateCanvasGroupVisibility(Transform target)
        {
            CanvasGroup[] canvasGroups = target.GetComponentsInParent<CanvasGroup>(true);
            for (int i = 0; i < canvasGroups.Length; i++)
            {
                if (canvasGroups[i].alpha <= 0f)
                    throw new InvalidOperationException(canvasGroups[i].name + " CanvasGroup alpha is zero.");
            }
        }

        static int CountMissingScripts(GameObject root)
        {
            int missingScripts = 0;
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);

            return missingScripts;
        }

        static void ValidateObjectReference(SerializedObject serializedObject, string propertyName, string expectedPath)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
                throw new InvalidOperationException("Missing serialized reference: " + propertyName);

            string actualPath = AssetDatabase.GetAssetPath(property.objectReferenceValue);
            if (actualPath != expectedPath)
                throw new InvalidOperationException(propertyName + " points to " + actualPath + " instead of " + expectedPath);
        }

        static void ValidateSerializedReferences(UnityEngine.Object target)
        {
            if (target == null)
                throw new InvalidOperationException("Missing component reference.");

            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                if (iterator.objectReferenceValue == null && iterator.objectReferenceInstanceIDValue != 0)
                    throw new InvalidOperationException(target.name + " has a missing reference at " + iterator.propertyPath);

                if (iterator.objectReferenceValue == null)
                    continue;

                string path = AssetDatabase.GetAssetPath(iterator.objectReferenceValue);
                if (path.StartsWith(PackageRoot + "/Optional/", StringComparison.Ordinal))
                    throw new InvalidOperationException(target.name + " references an Optional asset: " + path);

                if (path.StartsWith("Assets/", StringComparison.Ordinal) && !path.StartsWith(PackageRoot + "/", StringComparison.Ordinal))
                    throw new InvalidOperationException(target.name + " references a project asset outside the package: " + path);
            }
        }

        static void ValidateDocumentationAndExportManifest()
        {
            string readmePath = PackageRoot + "/Documentation/README.md";
            string notesPath = PackageRoot + "/Documentation/IMPLEMENTATION_NOTES.md";
            string reportPath = PackageRoot + "/Documentation/VALIDATION_REPORT.md";
            string manifestPath = PackageRoot + "/Documentation/EXPORT_MANIFEST.md";

            ValidateAsset<TextAsset>(readmePath);
            ValidateAsset<TextAsset>(notesPath);
            ValidateAsset<TextAsset>(reportPath);
            ValidateAsset<TextAsset>(manifestPath);

            string combinedDocs = File.ReadAllText(readmePath) +
                                  File.ReadAllText(notesPath) +
                                  File.ReadAllText(reportPath) +
                                  File.ReadAllText(manifestPath);

            string[] requiredDocSnippets =
            {
                "quillTipPixelFromTopLeft",
                "additional offset",
                "logGeometryDebug",
                "showHotspotDebugMarker",
                "Assets/QuillCursorEffect/Runtime/Textures/feather_pen.png",
                "Assets/QuillCursorEffect/Runtime/Prefabs/QuillCursorEffect.prefab",
                ".meta",
                "geometry"
            };

            foreach (string snippet in requiredDocSnippets)
            {
                if (!combinedDocs.Contains(snippet, StringComparison.Ordinal))
                    throw new InvalidOperationException("Documentation is missing required geometry/export note: " + snippet);
            }

            string manifest = File.ReadAllText(manifestPath);
            string[] requiredManifestSnippets =
            {
                DriverScriptPath,
                TrailScriptPath,
                ShaderPath,
                MaterialPath,
                TexturePath,
                PrefabPath,
                "quillTipPixelFromTopLeft",
                "large arbitrary offset",
                "assigned sprite",
                ".meta"
            };

            foreach (string snippet in requiredManifestSnippets)
            {
                if (!manifest.Contains(snippet, StringComparison.Ordinal))
                    throw new InvalidOperationException("Export manifest is missing: " + snippet);
            }
        }

        static Rect CalculateCursorBounds(Vector2 pointer, Vector2 spriteSize, Vector2 pivot)
        {
            Vector2 min = pointer - new Vector2(spriteSize.x * pivot.x, spriteSize.y * pivot.y);
            return new Rect(min, spriteSize);
        }

        static bool ContainsRect(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin &&
                   inner.yMin >= outer.yMin &&
                   inner.xMax <= outer.xMax &&
                   inner.yMax <= outer.yMax;
        }

        static bool IsTipInsideSprite(Vector2 tipPixel, Vector2 spriteSize)
        {
            return tipPixel.x >= 0f &&
                   tipPixel.y >= 0f &&
                   tipPixel.x <= spriteSize.x &&
                   tipPixel.y <= spriteSize.y;
        }

        static bool IsPivotValid(Vector2 pivot)
        {
            return pivot.x >= 0f &&
                   pivot.x <= 1f &&
                   pivot.y >= 0f &&
                   pivot.y <= 1f;
        }

        static bool IsFinite(Vector2 value)
        {
            return !float.IsNaN(value.x) &&
                   !float.IsNaN(value.y) &&
                   !float.IsInfinity(value.x) &&
                   !float.IsInfinity(value.y);
        }

        static Transform FindChildRecursive(Transform root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName)
                    return child;
            }

            return null;
        }

        static void ValidateUpdateBodyHasNoObjectLifetimeCalls(string source, string methodSignature)
        {
            string updateBody = ExtractMethodBody(source, methodSignature);
            if (updateBody.Contains("Instantiate(", StringComparison.Ordinal) ||
                updateBody.Contains("Destroy(", StringComparison.Ordinal) ||
                updateBody.Contains("new ", StringComparison.Ordinal))
                throw new InvalidOperationException(methodSignature + " contains allocation or object lifetime calls.");
        }

        static string ExtractMethodBody(string source, string methodSignature)
        {
            int signatureIndex = source.IndexOf(methodSignature, StringComparison.Ordinal);
            if (signatureIndex < 0)
                throw new InvalidOperationException("Could not find method " + methodSignature);

            int openBraceIndex = source.IndexOf('{', signatureIndex);
            if (openBraceIndex < 0)
                throw new InvalidOperationException("Could not find method body for " + methodSignature);

            int depth = 0;
            for (int i = openBraceIndex; i < source.Length; i++)
            {
                if (source[i] == '{')
                    depth++;
                else if (source[i] == '}')
                    depth--;

                if (depth == 0)
                    return source.Substring(openBraceIndex, i - openBraceIndex + 1);
            }

            throw new InvalidOperationException("Could not parse method body for " + methodSignature);
        }
    }
}
