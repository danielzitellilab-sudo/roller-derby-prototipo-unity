using UnityEngine;

namespace RollerDerby
{
    /// <summary>
    /// Lightweight world-space stamina bar. It is attached to every skater but only
    /// shown while the character has the Blocker or Pivot role.
    /// </summary>
    [RequireComponent(typeof(SkaterController))]
    public class SkaterStaminaBar : MonoBehaviour
    {
        [SerializeField, Min(0.3f)] private float barWidth = 0.72f;
        [SerializeField, Min(0.03f)] private float barHeight = 0.075f;
        [SerializeField, Min(0.3f)] private float verticalOffset = 0.56f;

        private static Sprite sharedBarSprite;
        private SkaterController skater;
        private SpriteRenderer bodyRenderer;
        private Transform barRoot;
        private SpriteRenderer backgroundRenderer;
        private SpriteRenderer fillRenderer;
        private float innerWidth;

        private static readonly Color BlueColor = new Color(0.20f, 0.76f, 1f, 1f);
        private static readonly Color RedColor = new Color(1f, 0.34f, 0.30f, 1f);
        private static readonly Color EmptyColor = new Color(0.025f, 0.035f, 0.05f, 0.92f);

        private void Awake()
        {
            skater = GetComponent<SkaterController>();
            bodyRenderer = GetComponent<SpriteRenderer>();
            innerWidth = Mathf.Max(0.05f, barWidth - 0.045f);
            CreateBar();
        }

        private void LateUpdate()
        {
            if (skater == null || barRoot == null) return;

            bool shouldShow = skater.IsBlocker;
            if (barRoot.gameObject.activeSelf != shouldShow)
                barRoot.gameObject.SetActive(shouldShow);
            if (!shouldShow) return;

            float normalized = skater.StaminaNormalized;
            float fillWidth = innerWidth * normalized;
            fillRenderer.transform.localScale = new Vector3(Mathf.Max(0.001f, fillWidth), barHeight * 0.48f, 1f);
            fillRenderer.transform.localPosition = new Vector3(
                -innerWidth * 0.5f + fillWidth * 0.5f,
                0f,
                -0.01f);

            fillRenderer.color = skater.Team == DerbyTeam.Blue ? BlueColor : RedColor;
            if (bodyRenderer != null)
            {
                backgroundRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
                fillRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
                backgroundRenderer.sortingOrder = bodyRenderer.sortingOrder + 10;
                fillRenderer.sortingOrder = bodyRenderer.sortingOrder + 11;
            }
        }

        private void CreateBar()
        {
            if (sharedBarSprite == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                sharedBarSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    Mathf.Max(1, texture.width));
                sharedBarSprite.name = "SharedStaminaBarSprite";
            }

            GameObject root = new GameObject("StaminaBarRoot");
            barRoot = root.transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0f, verticalOffset, -0.08f);
            barRoot.localRotation = Quaternion.identity;
            barRoot.localScale = Vector3.one;

            GameObject background = new GameObject("StaminaBarBackground");
            background.transform.SetParent(barRoot, false);
            background.transform.localPosition = Vector3.zero;
            background.transform.localScale = new Vector3(barWidth, barHeight, 1f);
            backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = sharedBarSprite;
            backgroundRenderer.color = EmptyColor;
            backgroundRenderer.sortingOrder = 10;

            GameObject fill = new GameObject("StaminaBarFill");
            fill.transform.SetParent(barRoot, false);
            fill.transform.localPosition = new Vector3(-innerWidth * 0.5f, 0f, -0.01f);
            fill.transform.localScale = new Vector3(innerWidth, barHeight * 0.48f, 1f);
            fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = sharedBarSprite;
            fillRenderer.color = skater != null && skater.Team == DerbyTeam.Blue ? BlueColor : RedColor;
            fillRenderer.sortingOrder = 11;
        }
    }
}
