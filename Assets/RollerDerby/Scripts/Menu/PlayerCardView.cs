using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>Reusable, editable player-card prefab. Geometry and layout are authored in Prefab Mode; runtime only binds data and actions.</summary>
    public class PlayerCardView : MonoBehaviour
    {
        public Image cardBackground;
        public Image portrait;
        public Text jerseyText;
        public Text playerNameText;
        public Text roleText;
        public Text statsText;
        public Button actionButton;
        public Text actionButtonText;

        public void Bind(DerbyPlayerData player, DerbyTeamData team, RollerDerbyGameRuntime runtime,
            string actionLabel = null, UnityAction action = null, Color? backgroundColor = null)
        {
            if (cardBackground != null && backgroundColor.HasValue)
                cardBackground.color = backgroundColor.Value;

            bool hasPlayer = player != null;
            if (portrait != null)
            {
                portrait.gameObject.SetActive(hasPlayer);
                portrait.sprite = hasPlayer ? PlayerCardArtFactory.GetPortrait(player, team) : null;
                portrait.preserveAspect = true;
            }

            if (jerseyText != null) jerseyText.text = hasPlayer ? "#" + player.jerseyNumber.ToString("00") : "";
            if (playerNameText != null) playerNameText.text = hasPlayer ? player.displayName : "SIN JUGADORA";
            if (roleText != null)
                roleText.text = hasPlayer ? player.preferredRole.ToUpperInvariant() + " · " + player.archetype : "PUESTO DISPONIBLE";
            if (statsText != null)
                statsText.text = hasPlayer && runtime != null ? FormatStats(runtime.GetEffectiveStats(player)) : "";

            bool hasAction = hasPlayer && action != null;
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(hasAction);
                actionButton.onClick.RemoveAllListeners();
                if (hasAction) actionButton.onClick.AddListener(action);
            }
            if (actionButtonText != null) actionButtonText.text = actionLabel ?? "";
        }

        private static string FormatStats(SkaterStats stats)
        {
            return "VEL " + stats.maxForwardSpeed.ToString("0.0") + "   ACEL " + stats.acceleration.ToString("0.0") +
                   "\nFUE " + stats.strength.ToString("0.0") + "   EQ " + stats.balance.ToString("0.0") +
                   "\nAGI " + stats.depthSpeed.ToString("0.0") + "   RES " + stats.maxStamina.ToString("0");
        }
    }
}
