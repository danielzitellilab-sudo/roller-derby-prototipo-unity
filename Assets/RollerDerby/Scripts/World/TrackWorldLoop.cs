using System.Collections.Generic;
using UnityEngine;

namespace RollerDerby
{
    /// <summary>
    /// Represents one complete lap as a straight, repeatable world-space block.
    /// The playable world is an unwrapped track: X is the exact distance along the
    /// track, while the HUD projects X modulo LapLength onto a closed oval.
    /// Track geometry is recycled; skaters are never moved by the geometry recycler.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TrackWorldLoop : MonoBehaviour
    {
        [Header("One physical block = one complete lap")]
        [SerializeField, Min(12f)] private float lapLength = 42f;
        [SerializeField, Min(1)] private int blockCount = 3;
        [SerializeField, Min(0f)] private float recycleMargin = 4f;
        [SerializeField, Min(0.04f)] private float railThickness = 0.10f;
        [SerializeField, Min(0.01f)] private float railVisualWidth = 0.055f;
        [Header("Track appearance (visual only)")]
        [SerializeField, Range(0.1f, 1f)] private float surfaceOpacity = 0.62f;
        [SerializeField, Min(0f)] private float visualShoulderWidth = 0.18f;

        // Keep all track artwork below the full depth-sorting range used by skaters.
        // DepthSorter can legitimately assign negative orders to skaters on the far lane;
        // the previous -30 surface order could therefore paint over and hide them.
        private const int TrackSurfaceSortingOrder = -5000;
        private const int TrackDetailSortingOrder = -4900;

        private CameraFollow2D cameraFollow;
        private TeamManager teams;
        private PackAIController pack;
        private float laneLimit;
        private Material lineMaterial;
        private Texture2D surfaceTexture;
        private Sprite surfaceSprite;
        private readonly List<TrackBlock> blocks = new List<TrackBlock>();

        private sealed class TrackBlock
        {
            public Transform Root;
            public float StartX => Root != null ? Root.position.x : 0f;
        }

        public float LapLength => Mathf.Max(12f, lapLength);
        public float LaneHalfWidth => Mathf.Max(0.5f, laneLimit);

        public void Configure(CameraFollow2D follow, TeamManager manager, PackAIController packController,
            float trackHalfWidth, float configuredLapLength)
        {
            cameraFollow = follow;
            teams = manager;
            pack = packController;
            laneLimit = Mathf.Max(0.5f, trackHalfWidth);
            lapLength = Mathf.Max(12f, configuredLapLength);
            blockCount = Mathf.Max(3, blockCount);
            BuildInitialBlocks();
        }

        /// <summary>
        /// Direct geometric projection from the skater's actual world Transform.
        /// X is arc length on the unfolded track; modulo LapLength is its exact
        /// corresponding angle on the closed track. Y selects the radial lane.
        /// </summary>
        public Vector2 ProjectWorldPositionToMap(Vector3 worldPosition, float mapCenterlineRadius)
        {
            float phase = Mathf.Repeat(worldPosition.x, LapLength) / LapLength;
            float angle = phase * Mathf.PI * 2f - Mathf.PI * 0.5f;

            // Preserve the same world-space scale in both directions. Since one lap
            // has circumference LapLength, its centerline radius is LapLength / 2π.
            // The same pixels-per-world-unit converts lane depth into radial thickness.
            float pixelsPerWorldUnit = mapCenterlineRadius * (Mathf.PI * 2f) / LapLength;
            float radius = mapCenterlineRadius - worldPosition.y * pixelsPerWorldUnit;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private void BuildInitialBlocks()
        {
            for (int i = blocks.Count - 1; i >= 0; i--)
                if (blocks[i].Root != null) Destroy(blocks[i].Root.gameObject);
            blocks.Clear();

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                lineMaterial = new Material(shader);

            surfaceTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            surfaceTexture.SetPixel(0, 0, Color.white);
            surfaceTexture.Apply();
            surfaceSprite = Sprite.Create(surfaceTexture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            int count = Mathf.Max(3, blockCount);
            int firstIndex = -(count / 2);
            for (int i = 0; i < count; i++)
                blocks.Add(CreateBlock((firstIndex + i) * LapLength, firstIndex + i));
        }

        private TrackBlock CreateBlock(float startX, int lapIndex)
        {
            GameObject root = new GameObject("Track Block " + lapIndex);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(startX, 0f, 0f);

            Color railColor = new Color(0.31f, 0.75f, 0.78f, 0.92f);
            Color guideColor = new Color(0.55f, 0.62f, 0.70f, 0.24f);
            Color laneColor = new Color(1f, 1f, 1f, 0.12f);

            GameObject surface = new GameObject("Track Surface");
            surface.transform.SetParent(root.transform, false);
            surface.transform.localPosition = new Vector3(LapLength * 0.5f, 0f, 0.05f);
            // Leave a narrow visible shoulder between the road surface and the rails.
            // This softens the apparent width without changing the actual lane limits,
            // collider positions, blocker depth, or HUD/world coordinate relationship.
            float visualHalfWidth = Mathf.Max(0.5f, laneLimit - visualShoulderWidth);
            surface.transform.localScale = new Vector3(LapLength, visualHalfWidth * 2f, 1f);
            SpriteRenderer surfaceRenderer = surface.AddComponent<SpriteRenderer>();
            surfaceRenderer.sprite = surfaceSprite;
            surfaceRenderer.color = new Color(0.12f, 0.15f, 0.19f, surfaceOpacity);
            surfaceRenderer.sortingOrder = TrackSurfaceSortingOrder;

            AddLine(root.transform, "Outer Rail", new Vector3(0f, laneLimit, 0f),
                new Vector3(LapLength, laneLimit, 0f), railVisualWidth, railColor, TrackDetailSortingOrder);
            AddLine(root.transform, "Inner Rail", new Vector3(0f, -laneLimit, 0f),
                new Vector3(LapLength, -laneLimit, 0f), railVisualWidth, railColor, TrackDetailSortingOrder);
            AddLine(root.transform, "Center Guide", new Vector3(0f, 0f, 0f),
                new Vector3(LapLength, 0f, 0f), 0.018f, guideColor, TrackDetailSortingOrder - 1);
            AddLine(root.transform, "Near Guide", new Vector3(0f, laneLimit * 0.5f, 0f),
                new Vector3(LapLength, laneLimit * 0.5f, 0f), 0.012f, laneColor, TrackDetailSortingOrder - 1);
            AddLine(root.transform, "Far Guide", new Vector3(0f, -laneLimit * 0.5f, 0f),
                new Vector3(LapLength, -laneLimit * 0.5f, 0f), 0.012f, laneColor, TrackDetailSortingOrder - 1);

            // A start/finish stripe at the exact seam between two lap blocks.
            AddLine(root.transform, "Start Finish", new Vector3(0f, -laneLimit, -0.01f),
                new Vector3(0f, laneLimit, -0.01f), 0.075f,
                new Color(0.96f, 0.88f, 0.55f, 0.90f), TrackDetailSortingOrder + 1);

            // Repeated short lane ticks make the physical block readable while scrolling.
            for (float x = 2f; x < LapLength; x += 4f)
            {
                AddLine(root.transform, "Track Tick", new Vector3(x, -0.10f, 0f),
                    new Vector3(x, 0.10f, 0f), 0.018f, laneColor, TrackDetailSortingOrder - 1);
            }

            AddRailCollider(root.transform, "Outer Rail Collider", laneLimit + railThickness);
            AddRailCollider(root.transform, "Inner Rail Collider", -laneLimit - railThickness);

            return new TrackBlock { Root = root.transform };
        }

        private void AddLine(Transform parent, string objectName, Vector3 start, Vector3 end,
            float width, Color color, int sortingOrder)
        {
            GameObject lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = false;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = width;
            line.endWidth = width;
            line.numCapVertices = 2;
            line.sortingOrder = sortingOrder;
            if (lineMaterial != null) line.sharedMaterial = lineMaterial;
            line.startColor = color;
            line.endColor = color;
        }

        private void AddRailCollider(Transform parent, string objectName, float y)
        {
            GameObject rail = new GameObject(objectName);
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = new Vector3(LapLength * 0.5f, y, 0f);
            BoxCollider2D collider = rail.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(LapLength, railThickness);
        }

        private void LateUpdate()
        {
            Camera cam = GetCamera();
            if (cam == null || !cam.orthographic || blocks.Count == 0) return;

            float halfWidth = cam.orthographicSize * cam.aspect;
            float cameraLeft = cam.transform.position.x - halfWidth - recycleMargin;

            // Move only geometry blocks that are fully behind the camera. Skater
            // Transforms and Rigidbody2D positions are deliberately untouched here.
            bool movedAnyBlock = false;
            int guard = 0;
            while (guard++ < 64)
            {
                TrackBlock leftmost = GetLeftmostBlock();
                if (leftmost == null || leftmost.StartX + LapLength >= cameraLeft) break;

                TrackBlock rightmost = GetRightmostBlock();
                if (rightmost == null) break;
                Vector3 p = leftmost.Root.position;
                p.x = rightmost.StartX + LapLength;
                leftmost.Root.position = p;
                movedAnyBlock = true;
            }
            if (movedAnyBlock) Physics2D.SyncTransforms();
        }

        private void FixedUpdate()
        {
            RebaseStandaloneRivalOnlyWhenOffscreen();
        }

        private void RebaseStandaloneRivalOnlyWhenOffscreen()
        {
            if (teams == null || pack == null) return;
            SkaterController player = teams.ActivePlayerJammer;
            SkaterController rival = teams.GetJammer(teams.OpponentTeam);
            Camera cam = GetCamera();
            if (player == null || rival == null || cam == null || !cam.orthographic) return;

            float rivalX = rival.transform.position.x;
            bool physicallyInPack = rivalX >= pack.GetMinBlockerX() - 1.45f &&
                                    rivalX <= pack.GetMaxBlockerX() + 1.45f;
            if (physicallyInPack) return; // PackAI moves the whole scrum, including an attached rival.

            Bounds bounds = GetSkaterBounds(rival);
            float leftEdge = cam.transform.position.x - cam.orthographicSize * cam.aspect;
            float rightEdge = cam.transform.position.x + cam.orthographicSize * cam.aspect;
            bool fullyLeft = bounds.max.x < leftEdge;
            bool fullyRight = bounds.min.x > rightEdge;
            if (!fullyLeft && !fullyRight) return;

            float delta = rivalX - player.transform.position.x;
            float halfLap = LapLength * 0.5f;
            int lapShift = 0;
            if (fullyLeft && delta < -halfLap)
                lapShift = Mathf.CeilToInt((-delta - halfLap) / LapLength);
            else if (fullyRight && delta > halfLap)
                lapShift = -Mathf.CeilToInt((delta - halfLap) / LapLength);

            if (lapShift == 0) return;
            float worldShift = lapShift * LapLength;
            rival.TranslateWorldPosition(new Vector2(worldShift, 0f));
            OpponentJammerAI rivalAI = rival.GetComponent<OpponentJammerAI>();
            if (rivalAI != null) rivalAI.NotifyWorldLapShift();
            Physics2D.SyncTransforms();
        }

        private Camera GetCamera()
        {
            Camera cam = Camera.main;
            if (cam == null && cameraFollow != null)
                cam = cameraFollow.GetComponent<Camera>();
            return cam;
        }

        private static Bounds GetSkaterBounds(SkaterController skater)
        {
            SpriteRenderer sprite = skater != null ? skater.GetComponent<SpriteRenderer>() : null;
            if (sprite != null) return sprite.bounds;
            Collider2D collider = skater != null ? skater.GetComponent<Collider2D>() : null;
            if (collider != null) return collider.bounds;
            return new Bounds(skater != null ? skater.transform.position : Vector3.zero, Vector3.one * 0.8f);
        }

        private TrackBlock GetLeftmostBlock()
        {
            TrackBlock result = null;
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i].Root != null && (result == null || blocks[i].StartX < result.StartX)) result = blocks[i];
            return result;
        }

        private TrackBlock GetRightmostBlock()
        {
            TrackBlock result = null;
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i].Root != null && (result == null || blocks[i].StartX > result.StartX)) result = blocks[i];
            return result;
        }

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
            if (surfaceSprite != null) Destroy(surfaceSprite);
            if (surfaceTexture != null) Destroy(surfaceTexture);
        }
    }
}
