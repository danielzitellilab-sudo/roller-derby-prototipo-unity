using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>
    /// Serialized references to the editable menu hierarchy. Visual layout belongs to scene objects and prefabs,
    /// not to MainMenuController.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [Header("Main page")]
        public Text homeTeamNameText;
        public Text walletText;
        public Text menuStatusText;
        public Button playButton;
        public Button teamButton;
        public Button storeButton;
        public Button optionsButton;

        [Header("League (optional, added by Tools > Roller Derby > Install League UI)")]
        public Button leagueButton;
        public LeagueController leagueController;

        [Header("Reusable player card prefabs (layout is authored in each prefab)")]
        public PlayerCardView matchPlayerCardPrefab;
        public PlayerCardView starterPlayerCardPrefab;
        public PlayerCardView reservePlayerCardPrefab;
        public PlayerCardView rewardPlayerCardPrefab;

        [Header("Options panel")]
        public GameObject optionsPanel;
        public Toggle soundToggle;
        public Toggle musicToggle;
        public Button optionsCloseButton;

        [Header("Pre-match panel")]
        public GameObject preMatchPanel;
        public Image homeTeamLogo;
        public Text homeTeamLogoText;
        public Text homeTeamName;
        public Text homeTeamAverage;
        public Image opponentTeamLogo;
        public Text opponentTeamLogoText;
        public Text opponentTeamName;
        public Text opponentTeamAverage;
        public Transform homePlayerCards;
        public Transform opponentPlayerCards;
        public Button preMatchBackButton;
        public Button startMatchButton;

        [Header("Team management panel")]
        public GameObject teamManagementPanel;
        public Text teamManagementTitle;
        public Text teamWalletText;
        public Transform starterCardsContainer;
        public Transform reserveCardsContainer;
        public Text selectedSlotText;
        public Button teamCloseButton;

        [Header("Player detail panel")]
        public GameObject playerDetailPanel;
        public Image detailPortrait;
        public Text detailPlayerName;
        public Text detailPlayerTeamRole;
        public Text detailPlayerStats;
        public Button upgradeStrengthButton;
        public Button upgradeSpeedButton;
        public Button upgradeAgilityButton;
        public Button upgradeStaminaButton;
        public Button promotePlayerButton;
        public Button detailCloseButton;

        [Header("Store panel")]
        public GameObject storePanel;
        public Text storeWalletText;
        public Button buyWheelsSmallButton;
        public Button buyWheelsMediumButton;
        public Button buyWheelsLargeButton;
        public Button buyPackButton;
        public Text storeStatusText;
        public Button storeCloseButton;

        [Header("Pack result panels")]
        public GameObject wheelPackResultPanel;
        public Text wheelPackRewardText;
        public Button wheelPackContinueButton;
        public GameObject playerPackResultPanel;
        public Transform playerPackCardContainer;
        public Button playerPackContinueButton;

        public void HideAllPanels()
        {
            SetActive(optionsPanel, false);
            SetActive(preMatchPanel, false);
            SetActive(teamManagementPanel, false);
            SetActive(playerDetailPanel, false);
            SetActive(storePanel, false);
            SetActive(wheelPackResultPanel, false);
            SetActive(playerPackResultPanel, false);
            if (leagueController != null) SetActive(leagueController.gameObject, false);
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null) target.SetActive(active);
        }
    }
}
