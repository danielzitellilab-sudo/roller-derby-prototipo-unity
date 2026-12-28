using UnityEngine;

namespace RollerDerby
{
    /// <summary>
    /// Arcade match controller: tracks a complete rear-to-front pass for each team's jammer
    /// and ends the match when the configured clock reaches zero.
    /// </summary>
    public class JammerPassTracker : MonoBehaviour
    {
        [Header("Pass detection")]
        [SerializeField] private float rearMargin = 0.85f;
        [SerializeField] private float frontMargin = 0.9f;
        [Header("Match")]
        [SerializeField, Min(10f)] private float matchDurationSeconds = 60f;

        private sealed class PassState
        {
            public SkaterController jammer;
            public bool armed;
        }

        private TeamManager teams;
        private PackAIController pack;
        private RollerDerbyHUD hud;
        private PlayerInputRouter input;
        private readonly PassState playerState = new PassState();
        private readonly PassState opponentState = new PassState();
        private int playerPasses;
        private int opponentPasses;
        private float matchRemaining;
        private int lastDisplayedSecond = -1;
        private bool configured;
        private bool matchFinished;
        private float previousTimeScale = 1f;

        public int PlayerPasses => playerPasses;
        public int OpponentPasses => opponentPasses;
        public float MatchRemaining => matchRemaining;
        public bool MatchFinished => matchFinished;

        public void Configure(TeamManager manager, PackAIController packController, RollerDerbyHUD hudController,
            PlayerInputRouter inputRouter, float durationSeconds = 60f)
        {
            teams = manager;
            pack = packController;
            hud = hudController;
            input = inputRouter;
            matchDurationSeconds = Mathf.Max(10f, durationSeconds);
            matchRemaining = matchDurationSeconds;
            configured = true;
            if (hud != null)
                hud.SetMatchScore(playerPasses, opponentPasses, matchRemaining, teams.PlayerTeam);
        }

        private void Update()
        {
            if (!configured || matchFinished || teams == null || pack == null) return;

            // Use scaled time so the match clock pauses during the gesture drawing challenge.
            if (Time.timeScale > 0f)
                matchRemaining = Mathf.Max(0f, matchRemaining - Time.deltaTime);

            int wholeSeconds = Mathf.CeilToInt(matchRemaining);
            if (wholeSeconds != lastDisplayedSecond)
            {
                lastDisplayedSecond = wholeSeconds;
                RefreshHud();
            }

            // Process crossings before ending the match so a pass completed on the final frame counts.
            TrackJammerPass(playerState, teams.ActivePlayerJammer, true);
            TrackJammerPass(opponentState, teams.GetJammer(teams.OpponentTeam), false);

            if (matchRemaining <= 0f)
            {
                FinishMatch();
                return;
            }
        }

        private void TrackJammerPass(PassState state, SkaterController jammer, bool isPlayerTeam)
        {
            if (state.jammer != jammer)
            {
                state.jammer = jammer;
                state.armed = false;
            }
            if (jammer == null) return;

            float x = jammer.transform.position.x;
            DerbyTeam opposingTeam = jammer.Team == DerbyTeam.Blue ? DerbyTeam.Red : DerbyTeam.Blue;
            float opposingRearEdge = pack.GetMinBlockerX(opposingTeam);
            float opposingFrontEdge = pack.GetMaxBlockerX(opposingTeam);

            // A point is awarded only after this jammer has crossed the opposing team's blockers,
            // not merely after clearing the full combined pack footprint.
            if (x < opposingRearEdge - rearMargin)
                state.armed = true;

            if (!state.armed || x <= opposingFrontEdge + frontMargin)
                return;

            state.armed = false;
            if (isPlayerTeam)
            {
                playerPasses++;
                // The jammer keeps skating forward. PackAIController loops the pack ahead after a short delay.
                if (hud != null) hud.ShowMessage("¡PASE DE TU EQUIPO!");
            }
            else
            {
                opponentPasses++;
                // OpponentJammerAI completes the track lap and re-enters from the left after crossing the front edge.
                if (hud != null) hud.ShowMessage("¡PASE DEL EQUIPO RIVAL!");
            }
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (hud != null)
                hud.SetMatchScore(playerPasses, opponentPasses, matchRemaining, teams != null ? teams.PlayerTeam : DerbyTeam.Blue);
        }

        private void FinishMatch()
        {
            if (matchFinished) return;
            matchFinished = true;
            previousTimeScale = Time.timeScale;
            if (input != null) input.SetMatchFinished(true);

            string title;
            if (playerPasses > opponentPasses) title = "¡GANÓ TU EQUIPO!";
            else if (playerPasses < opponentPasses) title = "¡GANÓ EL EQUIPO RIVAL!";
            else title = "¡EMPATE!";

            string detail = "TU EQUIPO " + playerPasses + "  -  RIVAL " + opponentPasses;
            RollerDerbyGameRuntime runtime = RollerDerbyGameRuntime.Instance;
            int wheelReward = runtime != null ? runtime.RegisterMatchResult(playerPasses, opponentPasses) : 0;
            if (hud != null)
            {
                hud.SetMatchScore(playerPasses, opponentPasses, 0f, teams.PlayerTeam);
                hud.ShowMatchResult(title, detail, wheelReward);
            }

            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            // Avoid leaving the editor or the next scene with a paused global time scale.
            if (matchFinished)
                Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        }
    }
}
