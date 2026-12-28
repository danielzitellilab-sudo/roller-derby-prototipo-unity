using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class DepthSorter : MonoBehaviour
    {
        [SerializeField] private int sortingBias;
        [SerializeField] private float sortingScale = 100f;
        private SpriteRenderer[] renderers;

        private void Awake()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void LateUpdate()
        {
            if (renderers == null) return;
            int order = sortingBias - Mathf.RoundToInt(transform.position.y * sortingScale);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                // The breakthrough aura stays behind the token; stamina bars stay visibly above it.
                string rendererName = renderers[i].gameObject.name;
                if (rendererName == "BreakthroughGlow")
                    renderers[i].sortingOrder = order - 1;
                else if (rendererName.StartsWith("StaminaBar"))
                    renderers[i].sortingOrder = order + 10 + i;
                else
                    renderers[i].sortingOrder = order + i;
            }
        }
    }
}
