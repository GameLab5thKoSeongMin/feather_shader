using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace QuillCursorEffect
{
    // Responsibility:
    // Drives an exportable quill software cursor by hiding the system cursor,
    // placing the quill sprite so its tip is the pointer hotspot, and feeding
    // that same hotspot coordinate into a procedural ink trail graphic.
    [DisallowMultipleComponent]
    public sealed class QuillCursorEffectDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] Canvas canvas;
        [SerializeField] QuillInkTrailGraphic inkTrailGraphic;
        [SerializeField] RectTransform cursorRoot;
        [SerializeField] Image cursorImage;
        [SerializeField] RectTransform cursorRect;
        [SerializeField] Sprite cursorSprite;

        [Header("Cursor")]
        [SerializeField] Vector2 quillTipPixelFromTopLeft = new Vector2(3f, 46f);
        [SerializeField] bool applyTipPivotOnEnable = true;
        [SerializeField] bool showHotspotDebugMarker;
        [SerializeField] bool hideSystemCursor = true;
        [SerializeField] bool hideSystemCursorOnlyWhenSoftwareCursorReady = true;
        [SerializeField] bool logVisibilityDebug;
        [SerializeField] bool logGeometryDebug;
        [SerializeField, Min(0.01f)] float cursorScale = 1f;
        [SerializeField, Min(0)] int sortingOrder = 10000;

        RectTransform canvasRect;
        RectTransform hotspotDebugMarker;
        bool cursorWasHiddenByThisComponent;
        bool warnedRenderNotReady;

        void Awake()
        {
            EnsureHierarchy();
        }

        void OnEnable()
        {
            EnsureHierarchy();
            ApplyCanvasSettings();
            EnsureCursorVisibilityDefaults();
            EnsureCursorGeometryDefaults();
            UpdateHotspotDebugMarkerVisibility();

            if (inkTrailGraphic != null)
                inkTrailGraphic.ClearTrail();

            TryHideSystemCursorIfReady();
        }

        void OnDestroy()
        {
            RestoreSystemCursorIfNeeded();
        }

        void OnDisable()
        {
            RestoreSystemCursorIfNeeded();
        }

        void Update()
        {
            Vector2 pointerScreenPosition = GetPointerPosition();
            if (!TryGetPointerCanvasLocal(pointerScreenPosition, out Vector2 pointerCanvasLocal))
                return;

            Vector2 pointerCursorRootLocal = ConvertCanvasLocalPoint(pointerCanvasLocal, cursorRoot);
            Vector2 pointerTrailLocal = ConvertCanvasLocalPoint(pointerCanvasLocal, inkTrailGraphic != null ? inkTrailGraphic.rectTransform : null);

            MoveCursor(pointerCursorRootLocal);
            EmitInk(pointerTrailLocal);
            MoveHotspotDebugMarker(pointerCursorRootLocal);

            if (hideSystemCursor && !cursorWasHiddenByThisComponent && Cursor.visible)
                TryHideSystemCursorIfReady();

            if (logVisibilityDebug)
                LogVisibilityDebug(pointerScreenPosition, pointerCanvasLocal, pointerCursorRootLocal, pointerTrailLocal);

            if (logGeometryDebug)
                LogGeometryDebug(pointerScreenPosition, pointerCanvasLocal, pointerCursorRootLocal, pointerTrailLocal);
        }

        Vector2 GetPointerPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return Touchscreen.current.primaryTouch.position.ReadValue();
#endif
            return Input.mousePosition;
        }

        bool TryGetPointerCanvasLocal(Vector2 pointerScreenPosition, out Vector2 pointerCanvasLocal)
        {
            pointerCanvasLocal = default;

            if (canvasRect == null)
                return false;

            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                pointerScreenPosition,
                uiCamera,
                out pointerCanvasLocal);
        }

        Vector2 ConvertCanvasLocalPoint(Vector2 pointerCanvasLocal, RectTransform targetRect)
        {
            if (canvasRect == null || targetRect == null)
                return pointerCanvasLocal;

            Vector3 pointerWorldPosition = canvasRect.TransformPoint(pointerCanvasLocal);
            return targetRect.InverseTransformPoint(pointerWorldPosition);
        }

        void MoveCursor(Vector2 pointerCursorRootLocal)
        {
            // The cursor image pivot is the quill tip, so the pointer position,
            // click point, and ink emission point resolve to the same screen point.
            cursorRect.anchoredPosition = pointerCursorRootLocal;
            cursorRect.localScale = Vector3.one * cursorScale;
        }

        void EmitInk(Vector2 pointerTrailLocal)
        {
            inkTrailGraphic?.AddTipPosition(pointerTrailLocal);
        }

        void MoveHotspotDebugMarker(Vector2 pointerCursorRootLocal)
        {
            if (hotspotDebugMarker == null)
                return;

            hotspotDebugMarker.anchoredPosition = pointerCursorRootLocal;
        }

        void RestoreSystemCursorIfNeeded()
        {
            if (!cursorWasHiddenByThisComponent)
                return;

            Cursor.visible = true;
            cursorWasHiddenByThisComponent = false;
        }

        void TryHideSystemCursorIfReady()
        {
            if (!hideSystemCursor || !Cursor.visible)
                return;

            if (!hideSystemCursorOnlyWhenSoftwareCursorReady || IsSoftwareCursorRenderReady(out string reason))
            {
                Cursor.visible = false;
                cursorWasHiddenByThisComponent = true;
                return;
            }

            Cursor.visible = true;
            if (!warnedRenderNotReady)
            {
                Debug.LogWarning("QuillCursorEffect kept the system cursor visible because the software cursor is not render-ready: " + reason, this);
                warnedRenderNotReady = true;
            }
        }

        void EnsureHierarchy()
        {
            if (canvas == null)
                canvas = GetComponentInChildren<Canvas>(true);

            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                canvasObject.transform.SetParent(transform, false);
                canvas = canvasObject.GetComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasRect = canvas.transform as RectTransform;
            if (canvasRect != null)
                canvasRect.localScale = Vector3.one;

            if (inkTrailGraphic == null)
                inkTrailGraphic = GetComponentInChildren<QuillInkTrailGraphic>(true);

            if (inkTrailGraphic == null)
            {
                RectTransform trailRect = CreateRectTransform("InkTrailGraphic", canvas.transform);
                StretchToCanvasSpace(trailRect);
                inkTrailGraphic = trailRect.gameObject.AddComponent<QuillInkTrailGraphic>();
            }

            inkTrailGraphic.raycastTarget = false;
            StretchToCanvasSpace(inkTrailGraphic.rectTransform);
            inkTrailGraphic.transform.SetAsFirstSibling();

            if (cursorRoot == null)
            {
                Transform found = canvas.transform.Find("CursorRoot");
                if (found != null)
                    cursorRoot = found as RectTransform;
            }

            if (cursorRoot == null)
                cursorRoot = CreateRectTransform("CursorRoot", canvas.transform);

            StretchToCanvasSpace(cursorRoot);

            if (cursorImage == null)
            {
                Transform found = cursorRoot.Find("CursorImage");
                if (found != null)
                    cursorImage = found.GetComponent<Image>();
            }

            if (cursorImage == null)
            {
                RectTransform imageRect = CreateRectTransform("CursorImage", cursorRoot);
                cursorImage = imageRect.gameObject.AddComponent<Image>();
            }

            cursorRect = cursorImage.transform as RectTransform;
            cursorImage.raycastTarget = false;
            cursorImage.preserveAspect = true;
            cursorImage.material = null;

            if (cursorSprite != null)
                cursorImage.sprite = cursorSprite;

            if (cursorRect != null)
            {
                cursorRect.anchorMin = Vector2.zero;
                cursorRect.anchorMax = Vector2.zero;
                cursorRect.localScale = Vector3.one;
                cursorRect.sizeDelta = cursorSprite != null ? cursorSprite.rect.size : new Vector2(32f, 48f);
            }

            EnsureHotspotDebugMarker();
            EnsureCursorGeometryDefaults();
        }

        void EnsureCursorVisibilityDefaults()
        {
            if (canvas != null)
            {
                canvas.enabled = true;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.overrideSorting = true;
                canvas.sortingOrder = Mathf.Max(sortingOrder, 10000);
            }

            if (canvasRect != null)
                canvasRect.localScale = Vector3.one;

            if (cursorImage != null)
            {
                cursorImage.gameObject.SetActive(true);
                cursorImage.enabled = true;
                cursorImage.raycastTarget = false;
                cursorImage.material = null;

                Color color = cursorImage.color;
                if (color.a <= 0f)
                    color.a = 1f;
                cursorImage.color = color;

                if (cursorSprite != null)
                    cursorImage.sprite = cursorSprite;
            }

            if (cursorRect != null)
            {
                cursorRect.localScale = Vector3.one;
                if (cursorRect.sizeDelta.x <= 0f || cursorRect.sizeDelta.y <= 0f)
                    cursorRect.sizeDelta = GetCursorSpriteSize();
            }
        }

        void EnsureCursorGeometryDefaults()
        {
            if (cursorRect == null)
                return;

            Vector2 spriteSize = GetCursorSpriteSize();
            if (cursorRect.sizeDelta.x <= 0f || cursorRect.sizeDelta.y <= 0f)
                cursorRect.sizeDelta = spriteSize;

            cursorRect.localScale = Vector3.one;
            cursorRect.anchorMin = Vector2.zero;
            cursorRect.anchorMax = Vector2.zero;

            quillTipPixelFromTopLeft = ClampTipPixelToSprite(quillTipPixelFromTopLeft, spriteSize);
            ApplyTipPivot();

            if (!IsFinite(cursorRect.anchoredPosition) ||
                Mathf.Abs(cursorRect.anchoredPosition.x) > 100000f ||
                Mathf.Abs(cursorRect.anchoredPosition.y) > 100000f)
            {
                cursorRect.anchoredPosition = Vector2.zero;
            }
        }

        void ApplyCanvasSettings()
        {
            if (canvas == null)
                return;

            canvas.overrideSorting = true;
            canvas.sortingOrder = Mathf.Max(sortingOrder, 10000);
        }

        void ApplyTipPivot()
        {
            if (!applyTipPivotOnEnable || cursorRect == null)
                return;

            Vector2 spriteSize = GetCursorSpriteSize();
            Vector2 clampedTip = ClampTipPixelToSprite(quillTipPixelFromTopLeft, spriteSize);
            cursorRect.pivot = GetNormalizedTipPivot(clampedTip, spriteSize);
        }

        Vector2 GetNormalizedTipPivot()
        {
            Vector2 spriteSize = GetCursorSpriteSize();
            return GetNormalizedTipPivot(ClampTipPixelToSprite(quillTipPixelFromTopLeft, spriteSize), spriteSize);
        }

        static Vector2 GetNormalizedTipPivot(Vector2 tipPixelFromTopLeft, Vector2 spriteSize)
        {
            return new Vector2(
                tipPixelFromTopLeft.x / spriteSize.x,
                1f - tipPixelFromTopLeft.y / spriteSize.y);
        }

        Vector2 GetCursorSpriteSize()
        {
            if (cursorSprite != null)
                return cursorSprite.rect.size;

            if (cursorRect != null && cursorRect.sizeDelta.x > 0f && cursorRect.sizeDelta.y > 0f)
                return cursorRect.sizeDelta;

            return new Vector2(32f, 48f);
        }

        void EnsureHotspotDebugMarker()
        {
            if (hotspotDebugMarker == null)
            {
                Transform found = cursorRoot != null ? cursorRoot.Find("HotspotDebugMarker") : null;
                if (found != null)
                    hotspotDebugMarker = found as RectTransform;
            }

            if (hotspotDebugMarker == null && showHotspotDebugMarker && cursorRoot != null)
            {
                hotspotDebugMarker = CreateRectTransform("HotspotDebugMarker", cursorRoot);
                hotspotDebugMarker.sizeDelta = new Vector2(5f, 5f);
                Image markerImage = hotspotDebugMarker.gameObject.AddComponent<Image>();
                markerImage.color = new Color(1f, 0f, 0f, 0.85f);
                markerImage.raycastTarget = false;
            }

            UpdateHotspotDebugMarkerVisibility();
        }

        void UpdateHotspotDebugMarkerVisibility()
        {
            if (hotspotDebugMarker != null)
                hotspotDebugMarker.gameObject.SetActive(showHotspotDebugMarker);
        }

        bool IsSoftwareCursorRenderReady(out string reason)
        {
            if (canvas == null)
                return Fail("Canvas reference is missing.", out reason);

            if (!canvas.gameObject.activeInHierarchy)
                return Fail("Canvas GameObject is inactive.", out reason);

            if (!canvas.enabled)
                return Fail("Canvas component is disabled.", out reason);

            if (canvasRect == null)
                return Fail("Canvas RectTransform is missing.", out reason);

            if (IsZeroScale(canvasRect))
                return Fail("Canvas local scale is zero.", out reason);

            if (cursorImage == null)
                return Fail("CursorImage reference is missing.", out reason);

            if (!cursorImage.gameObject.activeInHierarchy)
                return Fail("CursorImage GameObject is inactive.", out reason);

            if (!cursorImage.enabled)
                return Fail("CursorImage component is disabled.", out reason);

            if (cursorImage.sprite == null)
                return Fail("CursorImage sprite is missing.", out reason);

            if (cursorImage.color.a <= 0f)
                return Fail("CursorImage alpha is zero.", out reason);

            if (cursorRect == null)
                return Fail("CursorImage RectTransform is missing.", out reason);

            if (cursorRect.sizeDelta.x <= 0f || cursorRect.sizeDelta.y <= 0f)
                return Fail("CursorImage RectTransform size is zero.", out reason);

            if (IsZeroScale(cursorRect))
                return Fail("CursorImage local scale is zero.", out reason);

            Vector2 spriteSize = GetCursorSpriteSize();
            if (!IsTipPixelInsideSprite(quillTipPixelFromTopLeft, spriteSize))
                return Fail("Quill tip pixel is outside the sprite rect.", out reason);

            if (!IsPivotValid(cursorRect.pivot))
                return Fail("CursorImage pivot is outside the normalized 0..1 range.", out reason);

            Vector2 expectedPivot = GetNormalizedTipPivot();
            if ((cursorRect.pivot - expectedPivot).sqrMagnitude > 0.0001f)
                return Fail("CursorImage pivot does not match the configured quill tip pixel.", out reason);

            Transform current = cursorRect.parent;
            while (current != null && current != transform.parent)
            {
                if (IsZeroScale(current))
                    return Fail(current.name + " parent scale is zero.", out reason);

                current = current.parent;
            }

            CanvasGroup[] canvasGroups = cursorImage.GetComponentsInParent<CanvasGroup>(true);
            for (int i = 0; i < canvasGroups.Length; i++)
            {
                if (canvasGroups[i].alpha <= 0f)
                    return Fail(canvasGroups[i].name + " CanvasGroup alpha is zero.", out reason);
            }

            reason = "Ready";
            return true;
        }

        void LogVisibilityDebug(Vector2 pointerScreenPosition, Vector2 pointerCanvasLocal, Vector2 pointerCursorRootLocal, Vector2 pointerTrailLocal)
        {
            string spriteName = cursorImage != null && cursorImage.sprite != null ? cursorImage.sprite.name : "(none)";
            string ready = IsSoftwareCursorRenderReady(out string reason) ? "ready" : "not ready";
            Debug.Log(
                "QuillCursorEffect visibility debug: " + ready +
                ", reason=" + reason +
                ", renderMode=" + (canvas != null ? canvas.renderMode.ToString() : "(missing)") +
                ", sortingOrder=" + (canvas != null ? canvas.sortingOrder.ToString() : "(missing)") +
                ", canvasScale=" + (canvasRect != null ? canvasRect.localScale.ToString() : "(missing)") +
                ", cursorActive=" + (cursorImage != null && cursorImage.gameObject.activeInHierarchy) +
                ", cursorEnabled=" + (cursorImage != null && cursorImage.enabled) +
                ", cursorSize=" + (cursorRect != null ? cursorRect.sizeDelta.ToString() : "(missing)") +
                ", cursorAlpha=" + (cursorImage != null ? cursorImage.color.a.ToString("0.###") : "(missing)") +
                ", sprite=" + spriteName +
                ", pointerScreen=" + pointerScreenPosition +
                ", pointerCanvasLocal=" + pointerCanvasLocal +
                ", pointerCursorRootLocal=" + pointerCursorRootLocal +
                ", pointerTrailLocal=" + pointerTrailLocal,
                this);
        }

        void LogGeometryDebug(Vector2 pointerScreenPosition, Vector2 pointerCanvasLocal, Vector2 pointerCursorRootLocal, Vector2 pointerTrailLocal)
        {
            bool ready = IsSoftwareCursorRenderReady(out string reason);
            Debug.Log(
                "QuillCursorEffect geometry debug: ready=" + ready +
                ", reason=" + reason +
                ", pointerScreen=" + pointerScreenPosition +
                ", pointerCanvasLocal=" + pointerCanvasLocal +
                ", pointerCursorRootLocal=" + pointerCursorRootLocal +
                ", pointerTrailLocal=" + pointerTrailLocal +
                ", cursorAnchoredPosition=" + (cursorRect != null ? cursorRect.anchoredPosition.ToString() : "(missing)") +
                ", cursorPivot=" + (cursorRect != null ? cursorRect.pivot.ToString() : "(missing)") +
                ", cursorSize=" + (cursorRect != null ? cursorRect.sizeDelta.ToString() : "(missing)") +
                ", quillTipPixelFromTopLeft=" + quillTipPixelFromTopLeft +
                ", calculatedPivot=" + GetNormalizedTipPivot() +
                ", additionalOffset=(0.0, 0.0)",
                this);
        }

        static bool Fail(string failureReason, out string reason)
        {
            reason = failureReason;
            return false;
        }

        static bool IsZeroScale(Transform target)
        {
            Vector3 scale = target.localScale;
            return Mathf.Approximately(scale.x, 0f) ||
                   Mathf.Approximately(scale.y, 0f) ||
                   Mathf.Approximately(scale.z, 0f);
        }

        static Vector2 ClampTipPixelToSprite(Vector2 tipPixelFromTopLeft, Vector2 spriteSize)
        {
            return new Vector2(
                Mathf.Clamp(tipPixelFromTopLeft.x, 0f, Mathf.Max(spriteSize.x, 0.001f)),
                Mathf.Clamp(tipPixelFromTopLeft.y, 0f, Mathf.Max(spriteSize.y, 0.001f)));
        }

        static bool IsTipPixelInsideSprite(Vector2 tipPixelFromTopLeft, Vector2 spriteSize)
        {
            return spriteSize.x > 0f &&
                   spriteSize.y > 0f &&
                   tipPixelFromTopLeft.x >= 0f &&
                   tipPixelFromTopLeft.y >= 0f &&
                   tipPixelFromTopLeft.x <= spriteSize.x &&
                   tipPixelFromTopLeft.y <= spriteSize.y;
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

        static RectTransform CreateRectTransform(string objectName, Transform parent)
        {
            GameObject gameObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
            RectTransform rectTransform = gameObject.transform as RectTransform;
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = Vector2.zero;
            return rectTransform;
        }

        static void StretchToCanvasSpace(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.pivot = Vector2.zero;
        }
    }
}
