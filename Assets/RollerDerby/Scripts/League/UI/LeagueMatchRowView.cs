using RollerDerby.League;
using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>One match of a round, played or pending. Layout is authored in the prefab.</summary>
    public class LeagueMatchRowView : MonoBehaviour
    {
        public Image background;
        public Image homeColor;
        public Image awayColor;
        public Text homeNameText;
        public Text awayNameText;
        public Text scoreText;

        public void Bind(LeagueMatch match, string homeName, string awayName, Color home, Color away, Color backgroundColor)
        {
            background.color = backgroundColor;
            homeColor.color = home;
            awayColor.color = away;
            homeNameText.text = homeName;
            awayNameText.text = awayName;
            scoreText.text = match.played ? match.homePasses + " - " + match.awayPasses : "VS";
        }
    }
}
