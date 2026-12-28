using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>Serialized references to the league panels. Visual layout belongs to LeaguePanels.prefab.</summary>
    public class LeagueView : MonoBehaviour
    {
        [Header("Row prefabs")]
        public LeagueStandingRowView standingRowPrefab;
        public LeagueMatchRowView matchRowPrefab;

        [Header("Start panel (no season)")]
        public GameObject startPanel;
        public Text startSeasonText;
        public Text startMessageText;
        public Button startSeasonButton;
        public Button startHistoryButton;
        public Button startCloseButton;

        [Header("Standings panel")]
        public GameObject standingsPanel;
        public Text standingsTitle;
        public Text nextMatchText;
        public Transform standingsRows;
        public Button playRoundButton;
        public Text playRoundButtonText;
        public Button fixtureButton;
        public Button historyButton;
        public Button abandonButton;
        public Button standingsCloseButton;

        [Header("Fixture panel")]
        public GameObject fixturePanel;
        public Text fixtureRoundText;
        public Transform fixtureRows;
        public Button previousRoundButton;
        public Button nextRoundButton;
        public Button fixtureBackButton;

        [Header("Round summary panel")]
        public GameObject summaryPanel;
        public Text summaryTitle;
        public Text summaryResultText;
        public Transform summaryRows;
        public Text summaryPositionText;
        public Button summaryContinueButton;

        [Header("Season end panel")]
        public GameObject seasonEndPanel;
        public Text seasonEndTitle;
        public Text championText;
        public Text finalPositionText;
        public Text prizeText;
        public Button newSeasonButton;
        public Button finalTableButton;

        [Header("History panel")]
        public GameObject historyPanel;
        public Text historyTitlesText;
        public Text historyListText;
        public Button historyBackButton;

        [Header("Abandon confirmation")]
        public GameObject confirmPanel;
        public Button confirmAbandonButton;
        public Button cancelAbandonButton;

        public void HideAllPanels()
        {
            startPanel.SetActive(false);
            standingsPanel.SetActive(false);
            fixturePanel.SetActive(false);
            summaryPanel.SetActive(false);
            seasonEndPanel.SetActive(false);
            historyPanel.SetActive(false);
            confirmPanel.SetActive(false);
        }
    }
}
