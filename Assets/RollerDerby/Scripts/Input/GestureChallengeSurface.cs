using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RollerDerby
{
    public class GesturePattern
    {
        public string displayName;
        public List<Vector2> points;

        public GesturePattern(string name, params Vector2[] path)
        {
            displayName = name;
            points = new List<Vector2>(path);
        }
    }

    public static class GesturePatternLibrary
    {
        private static readonly GesturePattern[] Patterns =
        {
            new GesturePattern("ZIGZAG", new Vector2(0.12f, 0.78f), new Vector2(0.30f, 0.22f), new Vector2(0.50f, 0.78f), new Vector2(0.70f, 0.22f), new Vector2(0.88f, 0.78f)),
            new GesturePattern("V", new Vector2(0.12f, 0.78f), new Vector2(0.50f, 0.20f), new Vector2(0.88f, 0.78f)),
            new GesturePattern("RAYO", new Vector2(0.14f, 0.22f), new Vector2(0.82f, 0.22f), new Vector2(0.28f, 0.78f), new Vector2(0.88f, 0.78f)),
            new GesturePattern("L", new Vector2(0.22f, 0.80f), new Vector2(0.22f, 0.24f), new Vector2(0.82f, 0.24f)),
            new GesturePattern("U", new Vector2(0.18f, 0.78f), new Vector2(0.18f, 0.38f), new Vector2(0.30f, 0.20f), new Vector2(0.70f, 0.20f), new Vector2(0.82f, 0.38f), new Vector2(0.82f, 0.78f)),
            new GesturePattern("M", new Vector2(0.12f, 0.22f), new Vector2(0.12f, 0.80f), new Vector2(0.50f, 0.43f), new Vector2(0.88f, 0.80f), new Vector2(0.88f, 0.22f))
        };

        public static GesturePattern CreateRandom()
        {
            GesturePattern source = Patterns[UnityEngine.Random.Range(0, Patterns.Length)];
            List<Vector2> points = new List<Vector2>(source.points.Count);
            bool mirror = UnityEngine.Random.value > 0.5f;
            for (int i = 0; i < source.points.Count; i++)
            {
                Vector2 p = source.points[i];
                if (mirror) p.x = 1f - p.x;
                points.Add(p);
            }
            GesturePattern result = new GesturePattern(source.displayName);
            result.points = points;
            return result;
        }

        public static bool Matches(IList<Vector2> drawn, IList<Vector2> expected, float tolerance = 0.235f)
        {
            if (drawn == null || expected == null || drawn.Count < 6 || expected.Count < 2)
                return false;

            List<Vector2> a = Resample(drawn, 24);
            List<Vector2> b = Resample(expected, 24);
            if (a.Count == 0 || b.Count == 0) return false;
            Normalize(a);
            Normalize(b);

            float forwardTotal = 0f;
            float reverseTotal = 0f;
            for (int i = 0; i < a.Count; i++)
            {
                forwardTotal += Vector2.Distance(a[i], b[i]);
                reverseTotal += Vector2.Distance(a[i], b[b.Count - 1 - i]);
            }
            // The displayed pattern has no directional arrow, so accept tracing it from either end.
            return Mathf.Min(forwardTotal, reverseTotal) / a.Count <= tolerance;
        }

        private static List<Vector2> Resample(IList<Vector2> source, int count)
        {
            List<Vector2> result = new List<Vector2>(count);
            float totalLength = 0f;
            for (int i = 1; i < source.Count; i++)
                totalLength += Vector2.Distance(source[i - 1], source[i]);
            if (totalLength < 0.025f) return result;

            int segment = 1;
            float segmentStartDistance = 0f;
            for (int sample = 0; sample < count; sample++)
            {
                float targetDistance = totalLength * sample / (count - 1f);
                while (segment < source.Count - 1)
                {
                    float segmentLength = Vector2.Distance(source[segment - 1], source[segment]);
                    if (segmentStartDistance + segmentLength >= targetDistance) break;
                    segmentStartDistance += segmentLength;
                    segment++;
                }

                float length = Vector2.Distance(source[segment - 1], source[segment]);
                float t = length < 0.0001f ? 0f : Mathf.Clamp01((targetDistance - segmentStartDistance) / length);
                result.Add(Vector2.Lerp(source[segment - 1], source[segment], t));
            }
            return result;
        }

        private static void Normalize(List<Vector2> points)
        {
            Vector2 min = points[0];
            Vector2 max = points[0];
            for (int i = 1; i < points.Count; i++)
            {
                min = Vector2.Min(min, points[i]);
                max = Vector2.Max(max, points[i]);
            }

            Vector2 center = (min + max) * 0.5f;
            float largestDimension = Mathf.Max(max.x - min.x, max.y - min.y, 0.0001f);
            float scale = 0.82f / largestDimension;
            for (int i = 0; i < points.Count; i++)
                points[i] = (points[i] - center) * scale + Vector2.one * 0.5f;
        }
    }

    [RequireComponent(typeof(Image))]
    public class GestureChallengeSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform rectTransform;
        private Sprite dotSprite;
        private Action<List<Vector2>> completed;
        private readonly List<Vector2> drawnPoints = new List<Vector2>();
        private readonly List<GameObject> targetVisuals = new List<GameObject>();
        private readonly List<GameObject> strokeVisuals = new List<GameObject>();
        private bool tracking;
        private float minPointDistance = 0.012f;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }

        public void Configure(GesturePattern pattern, Sprite circleSprite, Action<List<Vector2>> onCompleted)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            dotSprite = circleSprite;
            completed = onCompleted;
            ClearAllVisuals();
            DrawTarget(pattern != null ? pattern.points : null);
            drawnPoints.Clear();
            tracking = false;
        }

        public void ClearUserStroke()
        {
            drawnPoints.Clear();
            tracking = false;
            DestroyVisuals(strokeVisuals);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!ScreenToNormalized(eventData.position, eventData.pressEventCamera, out Vector2 point)) return;
            ClearUserStroke();
            tracking = true;
            AddDrawnPoint(point);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!tracking) return;
            if (ScreenToNormalized(eventData.position, eventData.pressEventCamera, out Vector2 point))
                AddDrawnPoint(point);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!tracking) return;
            tracking = false;
            if (ScreenToNormalized(eventData.position, eventData.pressEventCamera, out Vector2 point))
                AddDrawnPoint(point);
            completed?.Invoke(new List<Vector2>(drawnPoints));
        }

        private bool ScreenToNormalized(Vector2 screen, Camera eventCamera, out Vector2 normalized)
        {
            normalized = Vector2.zero;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, eventCamera, out Vector2 local))
                return false;
            Rect rect = rectTransform.rect;
            normalized = new Vector2(Mathf.Clamp01((local.x - rect.xMin) / rect.width), Mathf.Clamp01((local.y - rect.yMin) / rect.height));
            return true;
        }

        private void AddDrawnPoint(Vector2 point)
        {
            if (drawnPoints.Count > 0 && Vector2.Distance(drawnPoints[drawnPoints.Count - 1], point) < minPointDistance)
                return;
            drawnPoints.Add(point);
            if (drawnPoints.Count > 220) return;
            AddDot(strokeVisuals, point, 13f, new Color(0.22f, 0.95f, 0.77f, 0.96f));
        }

        private void DrawTarget(IList<Vector2> points)
        {
            if (points == null || points.Count < 2) return;
            Rect rect = rectTransform.rect;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = NormalizedToLocal(points[i - 1], rect);
                Vector2 b = NormalizedToLocal(points[i], rect);
                Vector2 delta = b - a;
                GameObject go = new GameObject("Target Stroke", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                Image image = go.GetComponent<Image>();
                image.sprite = dotSprite;
                image.color = new Color(1f, 0.78f, 0.25f, 0.88f);
                image.raycastTarget = false;
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(delta.magnitude, 7f);
                rt.anchoredPosition = (a + b) * 0.5f;
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                targetVisuals.Add(go);
            }

            for (int i = 0; i < points.Count; i++)
                AddDot(targetVisuals, points[i], 17f, new Color(1f, 0.9f, 0.58f, 1f));
        }

        private void AddDot(List<GameObject> collection, Vector2 normalized, float size, Color color)
        {
            Rect rect = rectTransform.rect;
            GameObject go = new GameObject("Gesture Dot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            Image image = go.GetComponent<Image>();
            image.sprite = dotSprite;
            image.color = color;
            image.raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = NormalizedToLocal(normalized, rect);
            collection.Add(go);
        }

        private Vector2 NormalizedToLocal(Vector2 normalized, Rect rect)
        {
            return new Vector2(rect.xMin + normalized.x * rect.width, rect.yMin + normalized.y * rect.height);
        }

        private void ClearAllVisuals()
        {
            DestroyVisuals(targetVisuals);
            DestroyVisuals(strokeVisuals);
        }

        private void DestroyVisuals(List<GameObject> objects)
        {
            for (int i = 0; i < objects.Count; i++)
                if (objects[i] != null) Destroy(objects[i]);
            objects.Clear();
        }
    }
}
