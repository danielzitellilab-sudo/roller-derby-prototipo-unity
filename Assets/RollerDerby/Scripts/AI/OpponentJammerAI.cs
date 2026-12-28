using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(SkaterController))]
    [RequireComponent(typeof(SkaterAIController))]
    public class OpponentJammerAI : MonoBehaviour
    {
        [Header("Opponent jammer behavior")]
        [SerializeField, Min(0.1f)] private float retargetInterval = 0.42f;
        [SerializeField, Min(0.9f)] private float exitMargin = 1.85f;
        [SerializeField, Range(0.5f, 1.0f)] private float pursuitSpeedScale = 1.0f;
        [SerializeField, Min(0.35f)] private float stuckLaneProbeInterval = 0.72f;
        [SerializeField, Range(0.5f, 1.0f)] private float laneProbeSpeedScale = 1.0f;

        [Header("Hidden rival gesture event")]
        [Tooltip("Chance to trigger the rival's invisible special event on a real blocker contact.")]
        [SerializeField, Range(0f, 1f)] private float hiddenGestureEventChance = 0.28f;
        [Tooltip("Base chance that the hidden event succeeds and produces a glowing breakthrough.")]
        [SerializeField, Range(0f, 1f)] private float hiddenGestureSuccessChance = 0.55f;
        [SerializeField, Min(0.1f)] private float hiddenGestureAttemptCooldown = 1.65f;
        [SerializeField, Min(0.5f)] private float hiddenFailureHitImpulse = 2.8f;

        [Header("Continuous circular-track lap")]
        [Tooltip("How close the pack must get ahead of the rival before she resumes normal pack pursuit.")]
        [SerializeField, Min(0.1f)] private float trackReengageDistance = 0.75f;

        private SkaterController skater;
        private SkaterAIController ai;
        private PackAIController pack;
        private TeamManager teams;
        private float timer;
        private float targetY;
        private float stuckTimer;
        private float laneProbeLockTimer;
        private float previousX;
        private float nextHiddenGestureAttemptTime;
        private bool hasEnteredPack;
        private bool circlingTrack;
        private float trackStartY;

        public bool IsCirclingTrack => circlingTrack;

        /// <summary>
        /// Resolves the rival jammer's hidden gesture event when she makes physical contact
        /// with a blocker on the player's team. No gesture UI is shown: success is a glowing
        /// breakthrough; failure is a physical hit and loss of momentum/stamina.
        /// </summary>
        public bool TryResolveHiddenGesture(SkaterController contactedBlocker)
        {
            if (skater == null || pack == null || teams == null || contactedBlocker == null ||
                !contactedBlocker.IsBlocker || contactedBlocker.Team != teams.PlayerTeam ||
                skater.IsBreakthroughActive || skater.IsExhausted ||
                skater.SpecialCooldownRemaining > 0.05f || circlingTrack)
                return false;

            if (Time.time < nextHiddenGestureAttemptTime)
                return false;

            // A failed random trigger still consumes the attempt window, just like the
            // player's collision-triggered gesture chance. This prevents rapid rerolls.
            nextHiddenGestureAttemptTime = Time.time + hiddenGestureAttemptCooldown;
            if (Random.value > hiddenGestureEventChance)
                return false;

            float skillAdjustment = (skater.Stats.gestureSkill - 5f) * 0.02f;
            float successChance = Mathf.Clamp(hiddenGestureSuccessChance + skillAdjustment, 0.35f, 0.70f);
            if (Random.value <= successChance)
            {
                // The target clears the complete defensive wall and the pass margin, so
                // JammerPassTracker can award the rival point during the automatic move.
                float breakthroughTarget = pack.GetMaxBlockerX(teams.PlayerTeam) + exitMargin + 0.45f;
                if (skater.ActivateBreakthrough(breakthroughTarget))
                {
                    hasEnteredPack = true;
                    stuckTimer = 0f;
                    laneProbeLockTimer = 0f;
                    previousX = transform.position.x;
                    return true;
                }
            }

            // Failure: the nearest defender lands a hit. The rival is pushed back and
            // loses stamina; there is no UI prompt, animation minigame, or hidden invulnerability.
            SkaterController hitter = contactedBlocker != null
                ? contactedBlocker
                : teams.GetNearestBlocker(teams.PlayerTeam, transform.position);
            Vector2 hitDirection = hitter != null
                ? ((Vector2)transform.position - (Vector2)hitter.transform.position).normalized
                : Vector2.left;
            if (hitDirection.x > -0.25f)
                hitDirection.x = -0.85f;
            hitDirection.Normalize();
            float staminaDamage = hitter != null
                ? hitter.Stats.hardHitStaminaCost
                : skater.Stats.hardHitStaminaCost;
            skater.ApplyHardHit(hitDirection * hiddenFailureHitImpulse, staminaDamage);
            stuckTimer = 0f;
            previousX = transform.position.x;
            return true;
        }

        public void Configure(PackAIController packController, TeamManager manager,
            float randomGestureChance = 0.28f, float randomGestureCooldown = 1.65f)
        {
            pack = packController;
            teams = manager;
            // Keep the rival's hidden event on the same trigger probability/cooldown
            // as the player's visible gesture event; only its input/result presentation differs.
            hiddenGestureEventChance = Mathf.Clamp01(randomGestureChance);
            hiddenGestureAttemptCooldown = Mathf.Max(0.1f, randomGestureCooldown);
        }

        private void Awake()
        {
            skater = GetComponent<SkaterController>();
            ai = GetComponent<SkaterAIController>();
        }

        private void Update()
        {
            if (pack == null || teams == null || skater == null || ai == null) return;

            if (circlingTrack)
            {
                UpdateTrackTurn(Time.deltaTime);
                return;
            }

            float minBlockerX = pack.GetMinBlockerX(teams.PlayerTeam);
            float maxBlockerX = pack.GetMaxBlockerX(teams.PlayerTeam);
            float currentX = transform.position.x;
            laneProbeLockTimer = Mathf.Max(0f, laneProbeLockTimer - Time.deltaTime);

            // Re-arm a pass only when the pack is actually in front of the rival. This keeps
            // her from trying to return to the pack by reversing after a completed pass.
            if (!hasEnteredPack && currentX >= minBlockerX - 0.95f &&
                currentX <= maxBlockerX + exitMargin)
            {
                hasEnteredPack = true;
            }

            if (skater.IsBreakthroughActive)
            {
                previousX = currentX;
                return;
            }

            if (hasEnteredPack && currentX > maxBlockerX + exitMargin)
            {
                BeginTrackTurn(currentX);
                return;
            }

            bool stillInsideDefense = hasEnteredPack && currentX <= maxBlockerX + 0.40f;
            bool littleProgress = Mathf.Abs(currentX - previousX) < 0.025f ||
                                 (skater.Body != null && skater.Body.linearVelocity.x < 0.8f);
            if (stillInsideDefense && littleProgress)
                stuckTimer += Time.deltaTime;
            else
                stuckTimer = Mathf.Max(0f, stuckTimer - Time.deltaTime * 1.5f);
            previousX = currentX;

            // Never grant the rival an automatic breakthrough: that would disable collisions
            // against the player's blockers and let her ghost through the defensive wall.
            // When the current lane is sealed, she probes a different physical route instead.
            if (stuckTimer >= stuckLaneProbeInterval)
            {
                targetY = FindAlternativeDefendedLane(targetY);
                stuckTimer = 0f;
                laneProbeLockTimer = 1.05f;
                timer = retargetInterval;
                ai.SetTarget(new Vector2(maxBlockerX + exitMargin + 0.12f, targetY),
                    Mathf.Min(1f, Mathf.Max(pursuitSpeedScale, laneProbeSpeedScale)),
                    GetIndependentPursuitSpeed());
                previousX = currentX;
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = retargetInterval;
                if (laneProbeLockTimer <= 0f)
                    targetY = pack.FindLeastDefendedLane(teams.PlayerTeam);
            }

            // The target is always ahead of the rival. If the pack is behind her, she keeps
            // skating forward until the shared pack loop brings the pack around ahead again.
            float targetX = Mathf.Max(maxBlockerX + exitMargin + 0.12f, currentX + 1.8f);
            float y = Mathf.MoveTowards(transform.position.y, targetY,
                skater.Stats.depthSpeed * 1.22f * Time.deltaTime);
            ai.SetTarget(new Vector2(targetX, y), Mathf.Min(1f, pursuitSpeedScale),
                GetIndependentPursuitSpeed());
        }

        private float FindAlternativeDefendedLane(float previousTargetY)
        {
            // Score five reachable lanes using blockers in the next few metres.
            // A low score means fewer defenders close to that route. Penalize staying
            // in the same lane so a sealed corridor produces a visible tactical change.
            var defenders = teams != null ? teams.GetBlockers(teams.PlayerTeam) : null;
            float laneLimit = Mathf.Max(0.25f, pack.LaneLimit * 0.84f);
            float currentY = transform.position.y;
            float bestY = Mathf.Clamp(previousTargetY, -laneLimit, laneLimit);
            float bestScore = float.PositiveInfinity;

            for (int lane = 0; lane < 5; lane++)
            {
                float candidateY = Mathf.Lerp(-laneLimit, laneLimit, lane / 4f);
                float score = Mathf.Abs(candidateY - currentY) * 0.20f;
                if (Mathf.Abs(candidateY - previousTargetY) < 0.28f)
                    score += 1.10f;

                if (defenders != null)
                {
                    for (int i = 0; i < defenders.Count; i++)
                    {
                        SkaterController defender = defenders[i];
                        if (defender == null) continue;

                        float dx = defender.transform.position.x - transform.position.x;
                        if (dx < -0.8f || dx > 4.4f) continue;

                        float laneDistance = Mathf.Abs(defender.transform.position.y - candidateY);
                        float forwardWeight = Mathf.Lerp(1.15f, 0.45f,
                            Mathf.Clamp01(Mathf.Max(0f, dx) / 4.4f));
                        score += forwardWeight / (0.28f + laneDistance);
                    }
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestY = candidateY;
                }
            }

            return bestY;
        }

        private void BeginTrackTurn(float currentX)
        {
            circlingTrack = true;
            stuckTimer = 0f;
            trackStartY = Mathf.Clamp(transform.position.y, -pack.LaneLimit, pack.LaneLimit);

            // A completed pass transitions into continuous forward track travel. This is
            // not a teleport or a wait state: the rival keeps a live physics body and keeps
            // advancing around the same virtual oval shown by the HUD.
            if (teams != null)
                teams.SetBreakthroughCollisionIgnore(skater, false);

            previousX = currentX;
            UpdateTrackTurn(Time.deltaTime);
        }

        private void UpdateTrackTurn(float dt)
        {
            if (dt <= 0f) return;
            if (pack == null || teams == null || ai == null) return;

            float currentX = transform.position.x;
            float packFront = pack.GetMaxBlockerX(teams.PlayerTeam);

            // The pack has completed its off-screen cycle and is now ahead again. Re-enter
            // ordinary AI pursuit; do not freeze at the right edge or teleport into the scrum.
            if (packFront >= currentX - trackReengageDistance)
            {
                circlingTrack = false;
                hasEnteredPack = false;
                stuckTimer = 0f;
                laneProbeLockTimer = 0f;
                previousX = currentX;
                timer = 0f;
                targetY = Mathf.Clamp(transform.position.y, -pack.LaneLimit, pack.LaneLimit);
                ai.SetTarget(new Vector2(Mathf.Max(packFront + exitMargin + 0.12f, currentX + 1.8f), targetY),
                    Mathf.Min(1f, pursuitSpeedScale), GetIndependentPursuitSpeed());
                return;
            }

            // The HUD and this movement share the same continuous progress coordinate:
            // forward velocity advances the marker around the oval. Hold a stable lane
            // during the return leg, but keep moving and keep ordinary collisions enabled.
            float forwardSpeed = GetIndependentCruiseSpeed();
            float depthError = trackStartY - transform.position.y;
            float depthVelocity = Mathf.Clamp(depthError * 2.2f,
                -skater.Stats.depthSpeed * 0.55f, skater.Stats.depthSpeed * 0.55f);
            if (Mathf.Abs(depthError) < 0.06f) depthVelocity = 0f;

            ai.SetDirectVelocity(new Vector2(Mathf.Max(skater.Stats.minForwardSpeed, forwardSpeed), depthVelocity));
            previousX = currentX;
        }








        private float GetIndependentPursuitSpeed()
        {
            if (skater == null) return 0f;
            SkaterStats stats = skater.Stats;
            float pursuitRatio = Mathf.Clamp01(stats.aiPursuitSpeedRatio);
            float target = Mathf.Lerp(stats.cruiseForwardSpeed, stats.maxForwardSpeed, pursuitRatio);
            return Mathf.Clamp(target, stats.minForwardSpeed, stats.maxForwardSpeed);
        }

        private float GetIndependentCruiseSpeed()
        {
            // The rival owns her own movement pace. Never read the player's Rigidbody
            // velocity here: the player's brake input must not propagate into rival AI.
            if (skater == null)
                return 0f;

            return Mathf.Clamp(skater.Stats.cruiseForwardSpeed,
                skater.Stats.minForwardSpeed, skater.Stats.maxForwardSpeed);
        }

        /// <summary>
        /// Used only if the rival was still physically trapped in the scrum when the
        /// whole pack left camera. A rival already circulating is never moved here.
        /// </summary>
        public void KeepAttachedToPack(Vector2 newPosition)
        {
            if (skater == null || circlingTrack) return;
            skater.Teleport(newPosition);
            hasEnteredPack = true;
            stuckTimer = 0f;
            laneProbeLockTimer = 0f;
            previousX = newPosition.x;
            timer = 0f;
        }

        /// <summary>
        /// Keeps the AI's movement-delta bookkeeping aligned when the jammer is shifted
        /// by an exact whole lap while fully off-screen. No velocity or target is inferred.
        /// </summary>
        public void NotifyWorldLapShift()
        {
            previousX = transform.position.x;
            if (circlingTrack) trackStartY = transform.position.y;
            stuckTimer = 0f;
            timer = 0f;
        }





    }
}
