using UnityEngine;
using UnityEngine.UI;

namespace QuillCursorEffect
{
    [DisallowMultipleComponent]
    public sealed class QuillInkTrailGraphic : MaskableGraphic
    {
        [Header("Ink Trail")]
        [SerializeField, Min(2)] int maxPoints = 96;
        [SerializeField, Min(0.01f)] float lifetime = 0.65f;
        [SerializeField, Min(0.1f)] float minPointDistance = 4f;
        [SerializeField, Min(0.1f)] float strokeWidth = 5f;
        [SerializeField, Range(0f, 1f)] float oldWidthMultiplier = 0.35f;
        [SerializeField] Color newestInkColor = new Color(0.015f, 0.012f, 0.01f, 0.95f);
        [SerializeField] Color oldestInkColor = new Color(1f, 0.96f, 0.84f, 0f);
        [SerializeField] bool useUnscaledTime = true;

        Vector2[] points;
        float[] ages;
        int pointCount;
        bool buffersReady;

        public override Texture mainTexture => s_WhiteTexture;

        protected override void Awake()
        {
            base.Awake();
            EnsureBuffers();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureBuffers();
            SetVerticesDirty();
        }

        void Update()
        {
            if (pointCount == 0)
                return;

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f)
                return;

            for (int i = 0; i < pointCount; i++)
                ages[i] += dt;

            RemoveExpiredPoints();
            SetVerticesDirty();
        }

        public void AddTipPosition(Vector2 localTipPosition)
        {
            EnsureBuffers();

            if (pointCount > 0 && (localTipPosition - points[pointCount - 1]).sqrMagnitude < minPointDistance * minPointDistance)
                return;

            if (pointCount == maxPoints)
            {
                for (int i = 1; i < pointCount; i++)
                {
                    points[i - 1] = points[i];
                    ages[i - 1] = ages[i];
                }

                pointCount--;
            }

            points[pointCount] = localTipPosition;
            ages[pointCount] = 0f;
            pointCount++;
            SetVerticesDirty();
        }

        public void ClearTrail()
        {
            pointCount = 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            if (pointCount < 2)
                return;

            for (int i = 1; i < pointCount; i++)
            {
                Vector2 previous = points[i - 1];
                Vector2 current = points[i];
                Vector2 delta = current - previous;
                float length = delta.magnitude;

                if (length <= 0.001f)
                    continue;

                Vector2 normal = new Vector2(-delta.y, delta.x) / length;
                Color32 previousColor = EvaluateColor(ages[i - 1]);
                Color32 currentColor = EvaluateColor(ages[i]);
                float previousWidth = EvaluateWidth(ages[i - 1]);
                float currentWidth = EvaluateWidth(ages[i]);
                int vertexIndex = vh.currentVertCount;

                vh.AddVert(previous + normal * previousWidth, previousColor, Vector2.zero);
                vh.AddVert(previous - normal * previousWidth, previousColor, Vector2.zero);
                vh.AddVert(current - normal * currentWidth, currentColor, Vector2.zero);
                vh.AddVert(current + normal * currentWidth, currentColor, Vector2.zero);
                vh.AddTriangle(vertexIndex, vertexIndex + 1, vertexIndex + 2);
                vh.AddTriangle(vertexIndex + 2, vertexIndex + 3, vertexIndex);
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            maxPoints = Mathf.Max(2, maxPoints);
            lifetime = Mathf.Max(0.01f, lifetime);
            minPointDistance = Mathf.Max(0.1f, minPointDistance);
            strokeWidth = Mathf.Max(0.1f, strokeWidth);
            buffersReady = false;
            EnsureBuffers();
            SetVerticesDirty();
        }

        void EnsureBuffers()
        {
            if (buffersReady && points != null && points.Length == maxPoints)
                return;

            points = new Vector2[maxPoints];
            ages = new float[maxPoints];
            pointCount = 0;
            buffersReady = true;
        }

        void RemoveExpiredPoints()
        {
            int firstAlive = 0;
            while (firstAlive < pointCount && ages[firstAlive] >= lifetime)
                firstAlive++;

            if (firstAlive == 0)
                return;

            int remaining = pointCount - firstAlive;
            for (int i = 0; i < remaining; i++)
            {
                points[i] = points[i + firstAlive];
                ages[i] = ages[i + firstAlive];
            }

            pointCount = remaining;
        }

        Color EvaluateColor(float age)
        {
            float t = Mathf.Clamp01(age / lifetime);
            Color result = Color.Lerp(newestInkColor, oldestInkColor, t);
            result.a *= 1f - t;
            return result;
        }

        float EvaluateWidth(float age)
        {
            float t = Mathf.Clamp01(age / lifetime);
            return strokeWidth * 0.5f * Mathf.Lerp(1f, oldWidthMultiplier, t);
        }
    }
}
