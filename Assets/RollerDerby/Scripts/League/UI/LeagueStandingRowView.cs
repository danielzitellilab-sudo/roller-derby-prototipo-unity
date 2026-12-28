using RollerDerby.League;
using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>One line of the standings table. Layout is authored in the prefab.</summary>
    public class LeagueStandingRowView : MonoBehaviour
    {
        public Image background;
        public Image teamColor;
        public Text positionText;
        public Text teamNameText;
        public Text playedText;
        public Text wonText;
        public Text drawnText;
        public Text lostText;
        public Text passesForText;
        public Text passesAgainstText;
        public Text differenceText;
        public Text pointsText;

        public void Bind(LeagueStandingRow row, string teamName, Color color, Color backgroundColor)
        {
            background.color = backgroundColor;
            teamColor.color = color;
            positionText.text = row.position.ToString();
            teamNameText.text = teamName;
            playedText.text = row.played.ToString();
            wonText.text = row.won.ToString();
            drawnText.text = row.drawn.ToString();
            lostText.text = row.lost.ToString();
            passesForText.text = row.passesFor.ToString();
            passesAgainstText.text = row.passesAgainst.ToString();
            differenceText.text = row.Difference > 0 ? "+" + row.Difference : row.Difference.ToString();
            pointsText.text = row.points.ToString();
        }
    }
}
