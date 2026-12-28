using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RollerDerby.League;
using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>League menu behaviour. The visual hierarchy is authored in LeaguePanels.prefab.</summary>
    [RequireComponent(typeof(LeagueView))]
    public class LeagueController : MonoBehaviour
    {
        private const int HistoryLines = 10;

        private static readonly Color RowColor = new Color(0.105f, 0.15f, 0.21f, 1f);
        private static readonly Color PlayerRowColor = new Color(0.10f, 0.34f, 0.38f, 1f);

        private RollerDerbyGameRuntime runtime;
        private LeagueService league;
        private LeagueView view;
        private Action playRequested;
        private Action closeRequested;
        private int fixtureRound;

        /// <summary>Called by the main menu because this object starts inactive.</summary>
        public void Initialize(RollerDerbyGameRuntime gameRuntime, Action onPlayRequested, Action onCloseRequested)
        {
            runtime = gameRuntime;
            league = gameRuntime.League;
            view = GetComponent<LeagueView>();
            playRequested = onPlayRequested;
            closeRequested = onCloseRequested;

            Bind(view.startSeasonButton, StartSeason);
            Bind(view.startHistoryButton, ShowHistory);
            Bind(view.startCloseButton, () => closeRequested());
            Bind(view.playRoundButton, PlayRound);
            Bind(view.fixtureButton, OpenFixture);
            Bind(view.historyButton, ShowHistory);
            Bind(view.abandonButton, () => view.confirmPanel.SetActive(true));
            Bind(view.standingsCloseButton, () => closeRequested());
            Bind(view.previousRoundButton, () => ShowFixture(fixtureRound - 1));
            Bind(view.nextRoundButton, () => ShowFixture(fixtureRound + 1));
            Bind(view.fixtureBackButton, ShowHome);
            Bind(view.summaryContinueButton, CloseSummary);
            Bind(view.newSeasonButton, StartSeason);
            Bind(view.finalTableButton, ShowHome);
            Bind(view.historyBackButton, ShowHome);
            Bind(view.confirmAbandonButton, AbandonSeason);
            Bind(view.cancelAbandonButton, () => view.confirmPanel.SetActive(false));
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (league.SummaryPending) ShowSummary();
            else ShowHome();
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void Show(GameObject panel)
        {
            view.HideAllPanels();
            panel.SetActive(true);
        }

        private void ShowHome()
        {
            if (league.HasSeason) ShowStandings();
            else ShowStart("");
        }

        private void ShowStart(string message)
        {
            Show(view.startPanel);
            view.startSeasonText.text = "TEMPORADA " + league.NextSeasonNumber;
            view.startMessageText.text = message;
        }

        private void StartSeason()
        {
            if (league.TryStartSeason()) ShowStandings();
            else ShowStart("No hay suficientes equipos rivales con cinco jugadoras en el catálogo.");
        }

        private void PlayRound()
        {
            if (league.Season.finished) StartSeason();
            else playRequested();
        }

        private void AbandonSeason()
        {
            league.AbandonSeason();
            ShowHome();
        }

        private void ShowStandings()
        {
            Show(view.standingsPanel);
            LeagueSeason season = league.Season;
            view.standingsTitle.text = "LIGA  •  TEMPORADA " + season.number;
            view.abandonButton.gameObject.SetActive(!season.finished);

            LeagueMatch next = league.NextMatch;
            if (next != null)
            {
                string venue = next.homeTeamId == season.playerTeamId ? "LOCAL" : "VISITANTE";
                view.nextMatchText.text = "FECHA " + (season.currentRound + 1) + " DE " + season.RoundCount +
                    "  ·  PRÓXIMO RIVAL: " + TeamName(league.NextOpponentId) + "  (" + venue + ")";
                view.playRoundButtonText.text = "VER RIVAL Y JUGAR";
            }
            else
            {
                view.nextMatchText.text = "TEMPORADA FINALIZADA";
                view.playRoundButtonText.text = "NUEVA TEMPORADA";
            }

            ClearContainer(view.standingsRows);
            foreach (LeagueStandingRow row in league.GetStandings())
                Instantiate(view.standingRowPrefab, view.standingsRows, false)
                    .Bind(row, TeamName(row.teamId), TeamColor(row.teamId), BackgroundFor(row.teamId == season.playerTeamId));
        }

        private void OpenFixture() { ShowFixture(league.Season.currentRound); }

        private void ShowFixture(int round)
        {
            LeagueSeason season = league.Season;
            fixtureRound = Mathf.Clamp(round, 0, season.RoundCount - 1);
            Show(view.fixturePanel);
            string status = fixtureRound < season.currentRound ? "JUGADA"
                : fixtureRound == season.currentRound ? "PRÓXIMA" : "PENDIENTE";
            view.fixtureRoundText.text = "FECHA " + (fixtureRound + 1) + " DE " + season.RoundCount + "  ·  " + status;
            view.previousRoundButton.interactable = fixtureRound > 0;
            view.nextRoundButton.interactable = fixtureRound < season.RoundCount - 1;
            PopulateMatches(view.fixtureRows, fixtureRound);
        }

        private void ShowSummary()
        {
            Show(view.summaryPanel);
            LeagueSeason season = league.Season;
            int round = season.currentRound - 1;
            LeagueMatch match = season.GetPlayerMatch(round);
            bool isHome = match.homeTeamId == season.playerTeamId;
            int passesFor = isHome ? match.homePasses : match.awayPasses;
            int passesAgainst = isHome ? match.awayPasses : match.homePasses;

            view.summaryTitle.text = "RESUMEN  •  FECHA " + (round + 1) + " DE " + season.RoundCount;
            if (match.forfeit) view.summaryResultText.text = "DERROTA POR ABANDONO";
            else if (passesFor > passesAgainst) view.summaryResultText.text = "¡VICTORIA!";
            else view.summaryResultText.text = passesFor == passesAgainst ? "EMPATE" : "DERROTA";

            PopulateMatches(view.summaryRows, round);
            LeagueStandingRow row = league.GetStandings().Find(r => r.teamId == season.playerTeamId);
            view.summaryPositionText.text = "TU POSICIÓN: " + row.position + "°  ·  " + row.points + " PUNTOS";
        }

        private void CloseSummary()
        {
            league.AcknowledgeSummary();
            if (league.Season.finished) ShowSeasonEnd();
            else ShowHome();
        }

        private void ShowSeasonEnd()
        {
            Show(view.seasonEndPanel);
            LeagueSeasonRecord record = league.History[league.History.Count - 1];
            view.seasonEndTitle.text = "FIN DE LA TEMPORADA " + record.seasonNumber;
            view.championText.text = record.playerWasChampion
                ? "¡TU EQUIPO ES CAMPEÓN!" : "CAMPEÓN: " + TeamName(record.championTeamId);
            view.finalPositionText.text = "TERMINASTE " + record.playerPosition + "° CON " + record.playerPoints + " PUNTOS";
            view.prizeText.text = record.prize > 0 ? "PREMIO: +" + record.prize + " RUEDAS" : "SIN PREMIO DE TEMPORADA";
        }

        private void ShowHistory()
        {
            Show(view.historyPanel);
            view.historyTitlesText.text = "TÍTULOS: " + league.History.Count(r => r.playerWasChampion);
            StringBuilder lines = new StringBuilder();
            for (int i = league.History.Count - 1; i >= Mathf.Max(0, league.History.Count - HistoryLines); i--)
            {
                LeagueSeasonRecord record = league.History[i];
                lines.AppendLine("TEMPORADA " + record.seasonNumber + "  ·  " + record.playerPosition + "° CON " +
                    record.playerPoints + " PTS  ·  CAMPEÓN: " + TeamName(record.championTeamId));
            }
            view.historyListText.text = lines.Length > 0 ? lines.ToString() : "Todavía no terminaste ninguna temporada.";
        }

        private void PopulateMatches(Transform container, int round)
        {
            ClearContainer(container);
            LeagueSeason season = league.Season;
            foreach (LeagueMatch match in season.GetRound(round))
                Instantiate(view.matchRowPrefab, container, false).Bind(match, TeamName(match.homeTeamId), TeamName(match.awayTeamId),
                    TeamColor(match.homeTeamId), TeamColor(match.awayTeamId), BackgroundFor(match.Involves(season.playerTeamId)));
        }

        private string TeamName(string teamId)
        {
            DerbyTeamData team = runtime.FindTeam(teamId);
            return (team != null ? team.name : teamId).ToUpperInvariant();
        }

        private Color TeamColor(string teamId) { return runtime.GetTeamColor(teamId, Color.gray); }

        private static Color BackgroundFor(bool isPlayer) { return isPlayer ? PlayerRowColor : RowColor; }

        private static void ClearContainer(Transform container)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);
        }
    }
}
