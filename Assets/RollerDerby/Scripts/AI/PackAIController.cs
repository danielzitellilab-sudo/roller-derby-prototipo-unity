using System.Collections.Generic;
using UnityEngine;

namespace RollerDerby
{
    /// <summary>
    /// Owns the shared pack anchor, blocker formations and pack recovery.
    /// When a full lap is completed off-screen, the existing rigidbodies are shifted
    /// by exactly one physical track-block length; their formation is not reconstructed.
    /// </summary>
    public class PackAIController : MonoBehaviour
    {
        [Header("Pack formation")]
        [SerializeField] private float packDriftSpeed = 1.45f;
        [SerializeField] private float laneLimit = 1.32f;
        [SerializeField] private float blockerSpacingX = 0.38f;
        [SerializeField] private float defenseRange = 10.5f;
        [SerializeField, Min(0.4f)] private float compactFormationDepthSpan = 1.36f;
        [SerializeField, Min(0.5f)] private float cohesionRadius = 1.24f;
        [SerializeField, Min(0.2f)] private float defensiveColumnStagger = 0.42f;
        [Tooltip("After this distance, the AI progressively favors returning to the scrum instead of chasing.")]
        [SerializeField, Min(1.2f)] private float blockerPackLeashRadius = 2.05f;
        [SerializeField, Range(1f, 1.8f)] private float blockerReturnSpeedScale = 1.48f;
        [Tooltip("Maximum radius for a blocker tactical target around the center of the pack.")]
        [SerializeField, Min(1f)] private float tacticalTargetRadius = 1.82f;
        [SerializeField, Range(0.1f, 0.8f)] private float rivalBlockerEngagementWeight = 0.50f;
        [SerializeField, Min(0.1f)] private float rivalBlockerEngagementRadius = 3.8f;

        [Header("Pack recovery / reassembly")]
        [Tooltip("If the blocker group spreads beyond this horizontal width, it enters reassembly.")]
        [SerializeField, Min(2.0f)] private float maxFormationHorizontalSpan = 4.6f;
        [Tooltip("If the blocker group spreads beyond this depth, it enters reassembly.")]
        [SerializeField, Min(1.0f)] private float maxFormationDepthSpan = 3.05f;
        [Tooltip("A blocker this far from her assigned formation slot is considered displaced.")]
        [SerializeField, Min(0.7f)] private float displacedBlockerDistance = 1.8f;
        [SerializeField, Range(1, 8)] private int displacedBlockersToTriggerReform = 4;
        [SerializeField, Range(1f, 1.6f)] private float reformSpeedScale = 1.48f;
        [SerializeField, Min(0.15f)] private float reformArrivalRadius = 0.34f;
        [SerializeField, Min(0f)] private float offscreenResetMargin = 0.35f;
        [SerializeField] private bool resetPackWhenItLeavesScreen = true;

        [Header("Continuous circular track / pack lap")]
        [Tooltip("Wait time that starts only after the complete blocker group has left the camera on the left.")]
        [SerializeField, Min(0.5f)] private float packLoopDelay = 3.4f;
        [SerializeField, Min(0.2f)] private float packExitClearance = 0.85f;

        private TeamManager teams;
        private TrackWorldLoop trackWorld;
        private float packCenterX;
        private readonly List<SkaterController> blueBlockers = new List<SkaterController>();
        private readonly List<SkaterController> redBlockers = new List<SkaterController>();
        private bool packLoopPending;
        private bool packLoopDelayStarted;
        private float packLoopTimer;
        private bool isReforming;
        private float reformStableTimer;
        private float reformCooldownTimer;

        public float PackCenterX => packCenterX;
        public float PackDriftSpeed => packDriftSpeed;
        public float LaneLimit => laneLimit;
        public bool IsReforming => isReforming;

        public void Configure(TeamManager manager, float depthLimit, TrackWorldLoop world)
        {
            teams = manager;
            laneLimit = depthLimit;
            trackWorld = world;
        }

        public void SetInitialCenter(float x)
        {
            packCenterX = x;
        }

        private void FixedUpdate()
        {
            if (teams == null) return;

            blueBlockers.Clear();
            blueBlockers.AddRange(teams.GetBlockers(DerbyTeam.Blue));
            redBlockers.Clear();
            redBlockers.AddRange(teams.GetBlockers(DerbyTeam.Red));

            float dt = Time.fixedDeltaTime;
            reformCooldownTimer = Mathf.Max(0f, reformCooldownTimer - dt);

            // Keep a stable world-space anchor. Do not recalculate it from scattered bodies:
            // doing so makes the formation's target move away as soon as a blocker is displaced.
            packCenterX += packDriftSpeed * dt;

            UpdateCircularPackLoop(teams.ActivePlayerJammer, dt);
            RefreshDefensiveCohesion(blueBlockers);
            RefreshDefensiveCohesion(redBlockers);

            if (isReforming)
            {
                UpdateReformation(dt);
                return;
            }

            if (!packLoopPending && reformCooldownTimer <= 0f && ShouldStartReformation(teams.ActivePlayerJammer))
                BeginReformation();

            if (isReforming)
            {
                UpdateReformation(dt);
                return;
            }

            UpdateTeamFormation(DerbyTeam.Blue, blueBlockers);
            UpdateTeamFormation(DerbyTeam.Red, redBlockers);
        }

        private Vector2 GetFormationSlot(DerbyTeam team, int index, int count)
        {
            float slot = index - (count - 1) * 0.5f;
            float baseY = GetLaneForSlot(index, count);
            float teamOffset = team == DerbyTeam.Blue ? -0.66f : 0.66f;
            float staggerX = (index % 2 == 0 ? -defensiveColumnStagger : defensiveColumnStagger);
            float baseX = packCenterX + teamOffset + staggerX + slot * blockerSpacingX * 0.10f;
            // Blue and red lanes are offset slightly in depth. Their rows interleave,
            // instead of lining up into one continuous vertical barrier.
            float teamDepthOffset = team == DerbyTeam.Blue ? -0.08f : 0.08f;
            float safeY = Mathf.Clamp(baseY + teamDepthOffset,
                -GetSafeBlockerLaneLimit(), GetSafeBlockerLaneLimit());
            return new Vector2(baseX, safeY);
        }

        private void UpdateTeamFormation(DerbyTeam team, List<SkaterController> own)
        {
            DerbyTeam enemyTeam = team == DerbyTeam.Blue ? DerbyTeam.Red : DerbyTeam.Blue;
            List<SkaterController> opponents = team == DerbyTeam.Blue ? redBlockers : blueBlockers;
            SkaterController ownJammer = teams.GetJammer(team);
            SkaterController enemyJammer = teams.GetJammer(enemyTeam);

            bool ownJammerThreat = IsJammerThreateningTeam(ownJammer, team);
            bool enemyJammerThreat = IsJammerThreateningTeam(enemyJammer, team);
            bool ownJammerImmediate = ownJammerThreat && ownJammer != null &&
                                      ownJammer.transform.position.x >= packCenterX - 4.2f &&
                                      ownJammer.transform.position.x <= packCenterX + 1.8f;

            float safeLane = GetSafeBlockerLaneLimit();
            float ownPredictedY = ownJammer != null && ownJammer.Body != null
                ? Mathf.Clamp(ownJammer.transform.position.y + ownJammer.Body.linearVelocity.y * 0.22f, -safeLane, safeLane)
                : 0f;
            float enemyPredictedY = enemyJammer != null && enemyJammer.Body != null
                ? Mathf.Clamp(enemyJammer.transform.position.y + enemyJammer.Body.linearVelocity.y * 0.30f, -safeLane, safeLane)
                : 0f;

            int ownLaneBlocker = ownJammerImmediate ? FindClosestLaneIndex(ownPredictedY, own.Count, -1) : -1;
            int enemyLaneBlocker = enemyJammerThreat
                ? FindClosestLaneIndex(enemyPredictedY, own.Count, ownJammerImmediate ? ownLaneBlocker : -1)
                : -1;
            if (enemyLaneBlocker < 0 && enemyJammerThreat)
                enemyLaneBlocker = FindClosestLaneIndex(enemyPredictedY, own.Count, -1);

            Vector2 packAnchor = new Vector2(packCenterX, 0f);

            for (int i = 0; i < own.Count; i++)
            {
                SkaterController skater = own[i];
                if (skater == null || skater.IsPlayerControlled) continue;
                SkaterAIController ai = skater.GetComponent<SkaterAIController>();
                if (ai == null) continue;

                Vector2 slot = GetFormationSlot(team, i, own.Count);
                Vector2 target = slot;
                float speedScale = 1.06f;

                // SCRUM: each blocker contests the space occupied by the opposing blocker
                // in her local lane. This gives every skater an active physical opponent instead
                // of leaving most of the team parked on a formation coordinate.
                SkaterController rivalBlocker = FindClosestOpposingBlocker(skater, opponents);
                if (rivalBlocker != null)
                {
                    float engageOffset = team == DerbyTeam.Blue ? -0.48f : 0.48f;
                    Vector2 engagementPoint = new Vector2(
                        rivalBlocker.transform.position.x + engageOffset,
                        Mathf.Lerp(rivalBlocker.transform.position.y, slot.y, 0.20f));
                    target = Vector2.Lerp(slot, engagementPoint, rivalBlockerEngagementWeight);
                    speedScale = 1.12f;
                }

                // OFFENSE: when the friendly jammer is about to reach the pack, the closest
                // blocker opens a lateral lane. This is a short movement around her home slot,
                // not a chase after the jammer. The remaining blockers keep fighting for space.
                if (ownJammerImmediate && ownJammer != null && ownJammer.Body != null && i == ownLaneBlocker)
                {
                    float relativeX = skater.transform.position.x - ownJammer.transform.position.x;
                    float relativeY = skater.transform.position.y - ownPredictedY;
                    bool jammerApproaching = relativeX >= -1.10f && relativeX <= 3.8f;
                    bool blockerInJammerLane = Mathf.Abs(relativeY) < 1.18f;
                    if (jammerApproaching && blockerInJammerLane)
                    {
                        float yieldSide = ChooseYieldSide(skater, ownJammer, own, i, ownPredictedY);
                        float clearDistance = 1.00f + Mathf.Clamp(ownJammer.ForwardSpeed * 0.025f, 0f, 0.18f);
                        float clearY = Mathf.Clamp(ownPredictedY + yieldSide * clearDistance, -safeLane, safeLane);
                        target = Vector2.Lerp(target, new Vector2(slot.x, clearY), 0.76f);
                        speedScale = 1.24f;
                    }
                }

                // DEFENSE: one nearby blocker shades toward the rival jammer's predicted lane.
                // Her X target stays inside the pack; she intercepts rather than pursuing down-track.
                if (enemyJammerThreat && enemyJammer != null && i == enemyLaneBlocker)
                {
                    float xSide = team == DerbyTeam.Blue ? -0.42f : 0.42f;
                    Vector2 intercept = new Vector2(
                        enemyJammer.transform.position.x + xSide,
                        Mathf.Clamp(enemyPredictedY, -safeLane, safeLane));
                    target = Vector2.Lerp(target, intercept, 0.58f);
                    speedScale = Mathf.Max(speedScale, 1.22f);
                }

                // ELASTIC LEASH: local movement is allowed inside the scrum. As the blocker
                // approaches the edge of the pack, her target blends progressively back to her
                // home slot and her return speed increases. Beyond the limit, returning wins.
                float distanceFromPack = Vector2.Distance(skater.transform.position, packAnchor);
                float leashStart = blockerPackLeashRadius * 0.62f;
                float leashWeight = Mathf.InverseLerp(leashStart, blockerPackLeashRadius, distanceFromPack);
                if (leashWeight > 0f)
                {
                    target = Vector2.Lerp(target, slot, leashWeight);
                    speedScale = Mathf.Lerp(speedScale, blockerReturnSpeedScale, leashWeight);
                }

                bool outsideSafeTrack = Mathf.Abs(skater.transform.position.y) > safeLane - 0.02f;
                if (distanceFromPack >= blockerPackLeashRadius || outsideSafeTrack)
                {
                    target = slot;
                    speedScale = blockerReturnSpeedScale;
                }

                target = ClampTargetToPack(target);
                ai.SetTarget(target, speedScale);
            }
        }

        private SkaterController FindClosestOpposingBlocker(SkaterController skater, List<SkaterController> opponents)
        {
            if (skater == null || opponents == null) return null;
            SkaterController closest = null;
            float bestSqr = rivalBlockerEngagementRadius * rivalBlockerEngagementRadius;
            Vector2 position = skater.transform.position;
            for (int i = 0; i < opponents.Count; i++)
            {
                SkaterController candidate = opponents[i];
                if (candidate == null || candidate.IsPlayerControlled) continue;
                float sqr = ((Vector2)candidate.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    closest = candidate;
                }
            }
            return closest;
        }

        private int FindClosestLaneIndex(float targetY, int count, int excludedIndex)
        {
            if (count <= 0) return -1;
            int bestIndex = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (i == excludedIndex) continue;
                float distance = Mathf.Abs(GetLaneForSlot(i, count) - targetY);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        private Vector2 ClampTargetToPack(Vector2 target)
        {
            Vector2 anchor = new Vector2(packCenterX, 0f);
            Vector2 offset = target - anchor;
            float maxRadius = Mathf.Min(tacticalTargetRadius, blockerPackLeashRadius - 0.12f);
            if (offset.sqrMagnitude > maxRadius * maxRadius)
                target = anchor + offset.normalized * maxRadius;
            target.y = Mathf.Clamp(target.y, -GetSafeBlockerLaneLimit(), GetSafeBlockerLaneLimit());
            return target;
        }

        private bool ShouldStartReformation(SkaterController playerJammer)
        {
            // Never force a full reformation while either jammer is physically working
            // through the pack. That preserves the opening/blocking decisions mid-pass.
            SkaterController opponentJammer = teams.GetJammer(teams.OpponentTeam);
            if ((playerJammer != null && IsJammerInsidePack(playerJammer)) ||
                (opponentJammer != null && IsJammerInsidePack(opponentJammer)))
                return false;

            int total = 0;
            int displaced = 0;
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;

            CountFormationSpread(DerbyTeam.Blue, blueBlockers, ref total, ref displaced, ref minX, ref maxX);
            CountFormationSpread(DerbyTeam.Red, redBlockers, ref total, ref displaced, ref minX, ref maxX);

            if (total < 6) return false;
            bool horizontalBreak = maxX - minX > maxFormationHorizontalSpan;
            // Depth spread is checked per team so the two teams can defend opposite lanes
            // without accidentally triggering a reset of the whole pack.
            bool depthBreak = IsTeamDepthSpreadExcessive(blueBlockers) || IsTeamDepthSpreadExcessive(redBlockers);
            bool tooManyDisplaced = displaced >= displacedBlockersToTriggerReform;
            return horizontalBreak || depthBreak || tooManyDisplaced;
        }

        private void CountFormationSpread(DerbyTeam team, List<SkaterController> blockers,
            ref int total, ref int displaced, ref float minX, ref float maxX)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker == null) continue;
                total++;
                Vector2 position = blocker.transform.position;
                minX = Mathf.Min(minX, position.x);
                maxX = Mathf.Max(maxX, position.x);

                Vector2 slot = GetFormationSlot(team, i, blockers.Count);
                if (Vector2.Distance(position, slot) > displacedBlockerDistance)
                    displaced++;
            }
        }

        private bool IsTeamDepthSpreadExcessive(List<SkaterController> blockers)
        {
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < blockers.Count; i++)
            {
                if (blockers[i] == null) continue;
                float y = blockers[i].transform.position.y;
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
            return !float.IsInfinity(minY) && maxY - minY > maxFormationDepthSpan;
        }

        private bool IsJammerInsidePack(SkaterController jammer)
        {
            if (jammer == null) return false;
            return jammer.transform.position.x >= GetMinBlockerX() - 1.35f &&
                   jammer.transform.position.x <= GetMaxBlockerX() + 1.35f;
        }

        private void BeginReformation()
        {
            isReforming = true;
            reformStableTimer = 0f;
            SetAllBlockerFormationTargets();
        }

        private void UpdateReformation(float dt)
        {
            bool allArrived = true;
            SetFormationTargetAndCheck(DerbyTeam.Blue, blueBlockers, ref allArrived);
            SetFormationTargetAndCheck(DerbyTeam.Red, redBlockers, ref allArrived);

            if (allArrived)
                reformStableTimer += dt;
            else
                reformStableTimer = 0f;

            if (reformStableTimer >= 0.24f)
            {
                FinishReformation();
                return;
            }
        }

        private void SetAllBlockerFormationTargets()
        {
            SetFormationTargets(DerbyTeam.Blue, blueBlockers);
            SetFormationTargets(DerbyTeam.Red, redBlockers);
        }

        private void SetFormationTargets(DerbyTeam team, List<SkaterController> blockers)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker == null) continue;
                Vector2 slot = GetFormationSlot(team, i, blockers.Count);
                SkaterAIController ai = blocker.GetComponent<SkaterAIController>();
                if (ai != null) ai.SetTarget(slot, reformSpeedScale);
            }
        }

        private void SetFormationTargetAndCheck(DerbyTeam team, List<SkaterController> blockers, ref bool allArrived)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker == null) continue;
                Vector2 slot = GetFormationSlot(team, i, blockers.Count);
                SkaterAIController ai = blocker.GetComponent<SkaterAIController>();
                if (ai != null) ai.SetTarget(slot, reformSpeedScale);

                float distance = Vector2.Distance(blocker.transform.position, slot);
                Vector2 velocity = blocker.Body != null ? blocker.Body.linearVelocity : Vector2.zero;
                // Blockers now keep skating at pack pace when they reach a slot. Judge
                // reformation by depth/relative speed, not by total speed (which is ~1.45).
                bool stillSlidingOutOfLane = Mathf.Abs(velocity.y) > 0.55f;
                bool notMovingWithPack = Mathf.Abs(velocity.x - packDriftSpeed) > 0.65f;
                if (distance > reformArrivalRadius || stillSlidingOutOfLane || notMovingWithPack)
                    allArrived = false;
            }
        }

        private void FinishReformation()
        {
            // A displaced blocker always returns under her own movement. The only pack-wide
            // reposition is the lap loop, and that is allowed only after every blocker is off-camera.
            SetAllBlockerFormationTargets();
            isReforming = false;
            reformStableTimer = 0f;
            reformCooldownTimer = 1.35f;
            RefreshDefensiveCohesion(blueBlockers);
            RefreshDefensiveCohesion(redBlockers);
        }

        private bool AreAllBlockersBehindCamera()
        {
            if (!resetPackWhenItLeavesScreen) return false;
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic) return false;

            int total = 0;
            return AreBlockersBehindCamera(blueBlockers, cam, ref total) &&
                   AreBlockersBehindCamera(redBlockers, cam, ref total) && total >= 6;
        }

        private bool AreBlockersBehindCamera(List<SkaterController> blockers, Camera cam, ref int total)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker == null) continue;
                total++;

                SpriteRenderer renderer = blocker.GetComponent<SpriteRenderer>();
                Bounds bounds = renderer != null
                    ? renderer.bounds
                    : new Bounds(blocker.transform.position, Vector3.one * 0.8f);

                Vector3 rightmost = cam.WorldToViewportPoint(bounds.max);
                float marginX = offscreenResetMargin / Mathf.Max(0.01f, cam.orthographicSize * cam.aspect);

                // Only blockers fully behind the camera authorize a lap reset. A skater who
                // leaves the track vertically must skate back into the pack; she is never
                // mistaken for a completed pack lap and teleported ahead.
                bool fullyBehind = rightmost.x < -marginX;
                if (!fullyBehind) return false;
            }
            return true;
        }


        private bool IsJammerThreateningTeam(SkaterController jammer, DerbyTeam defendingTeam)
        {
            if (jammer == null) return false;
            float rear = GetMinBlockerX(defendingTeam);
            float front = GetMaxBlockerX(defendingTeam);
            float x = jammer.transform.position.x;
            return x >= rear - defenseRange && x <= front + 2.0f;
        }

        private bool IsJammerThreateningPack(SkaterController jammer)
        {
            if (jammer == null) return false;
            float x = jammer.transform.position.x;
            return x >= GetMinBlockerX() - 5.5f && x <= GetMaxBlockerX() + 4.5f;
        }

        private float ChooseYieldSide(SkaterController skater, SkaterController jammer,
            List<SkaterController> own, int index, float jammerY)
        {
            float safeLaneLimit = GetSafeBlockerLaneLimit();
            float yieldOffset = Mathf.Min(0.82f, safeLaneLimit * 0.78f);
            float upY = Mathf.Clamp(jammerY + yieldOffset, -safeLaneLimit, safeLaneLimit);
            float downY = Mathf.Clamp(jammerY - yieldOffset, -safeLaneLimit, safeLaneLimit);
            float currentSide = skater.transform.position.y - jammerY;
            if (Mathf.Abs(currentSide) > 0.22f)
            {
                float preferred = Mathf.Sign(currentSide);
                float preferredY = preferred > 0f ? upY : downY;
                float alternateY = preferred > 0f ? downY : upY;
                if (Mathf.Abs(preferredY - jammerY) >= Mathf.Abs(alternateY - jammerY) - 0.18f)
                    return preferred;
                return -preferred;
            }

            float upScore = Mathf.Abs(upY - (jammerY + yieldOffset)) * 2.5f;
            float downScore = Mathf.Abs(downY - (jammerY - yieldOffset)) * 2.5f;
            for (int i = 0; i < own.Count; i++)
            {
                SkaterController other = own[i];
                if (other == null || other == skater) continue;
                if (Mathf.Abs(other.transform.position.x - skater.transform.position.x) > 1.35f) continue;
                if (Mathf.Abs(other.transform.position.y - upY) < 0.85f) upScore += 1f;
                if (Mathf.Abs(other.transform.position.y - downY) < 0.85f) downScore += 1f;
            }

            if (Mathf.Abs(upScore - downScore) < 0.05f)
                return index % 2 == 0 ? 1f : -1f;
            return upScore < downScore ? 1f : -1f;
        }

        private float GetSafeBlockerLaneLimit()
        {
            // Keep the entire blocker token inside the rails, not just its center point.
            return Mathf.Max(0.25f, laneLimit - 0.20f);
        }

        private float GetLaneForSlot(int index, int count)
        {
            if (count <= 1) return 0f;
            float normalized = (index / (float)(count - 1)) * 2f - 1f;
            float span = Mathf.Min(compactFormationDepthSpan, GetSafeBlockerLaneLimit());
            return normalized * span;
        }

        private void RefreshDefensiveCohesion(List<SkaterController> blockers)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker == null) continue;
                if (blocker.IsExhausted)
                {
                    blocker.SetDefensiveCohesion(0, false);
                    continue;
                }

                int nearby = 0;
                float radiusSqr = cohesionRadius * cohesionRadius;
                for (int j = 0; j < blockers.Count; j++)
                {
                    if (i == j || blockers[j] == null || blockers[j].IsExhausted) continue;
                    if (((Vector2)blockers[j].transform.position - (Vector2)blocker.transform.position).sqrMagnitude <= radiusSqr)
                        nearby++;
                }
                blocker.SetDefensiveCohesion(nearby, nearby >= 2);
            }
        }

        private void UpdateCircularPackLoop(SkaterController playerJammer, float dt)
        {
            if (playerJammer == null) return;

            if (!packLoopPending)
            {
                bool jammerClearedPack = playerJammer.transform.position.x > GetMaxBlockerX() + packExitClearance;
                bool blockerGroupOffscreen = AreAllBlockersBehindCamera() &&
                                             playerJammer.transform.position.x > packCenterX + 1.8f;
                if (jammerClearedPack || blockerGroupOffscreen)
                {
                    packLoopPending = true;
                    packLoopDelayStarted = false;
                    packLoopTimer = packLoopDelay;
                    isReforming = false;
                    return;
                }
            }
            else
            {
                // Do not spend the loop delay while the pack is still visible. The old
                // timer started as soon as the player jammer cleared the scrum, so it
                // was often already at zero when the last blocker left the left edge.
                if (!AreAllBlockersBehindCamera() || IsRivalStillInsideVisiblePack())
                {
                    packLoopDelayStarted = false;
                    packLoopTimer = packLoopDelay;
                    return;
                }

                if (!packLoopDelayStarted)
                {
                    packLoopDelayStarted = true;
                    packLoopTimer = packLoopDelay;
                    return;
                }

                packLoopTimer -= dt;
                if (packLoopTimer <= 0f)
                {
                    AdvancePackByOneLap();
                    packLoopPending = false;
                    packLoopDelayStarted = false;
                    packLoopTimer = 0f;
                    isReforming = false;
                    reformStableTimer = 0f;
                    reformCooldownTimer = 1.6f;
                }
            }
        }

        private bool IsRivalStillInsideVisiblePack()
        {
            if (teams == null) return false;

            SkaterController rivalJammer = teams.GetJammer(teams.OpponentTeam);
            if (rivalJammer == null || rivalJammer.IsBreakthroughActive) return false;

            OpponentJammerAI rivalAI = rivalJammer.GetComponent<OpponentJammerAI>();
            if (rivalAI != null && rivalAI.IsCirclingTrack) return false;

            float rivalX = rivalJammer.transform.position.x;
            bool insidePack = rivalX >= GetMinBlockerX() - 1.45f &&
                              rivalX <= GetMaxBlockerX() + 1.45f;
            // If she is still part of the scrum, wait for her to leave the left edge too.
            // That lets us carry her with the blockers without a visible teleport.
            return insidePack && !IsFullyBehindCameraLeft(rivalJammer);
        }




        private void AdvancePackByOneLap()
        {
            if (!AreAllBlockersBehindCamera() || trackWorld == null) return;

            float oneLap = trackWorld.LapLength;
            SkaterController rivalJammer = teams != null ? teams.GetJammer(teams.OpponentTeam) : null;
            OpponentJammerAI rivalAI = rivalJammer != null
                ? rivalJammer.GetComponent<OpponentJammerAI>()
                : null;

            bool carryRivalWithPack = false;
            if (rivalJammer != null && !rivalJammer.IsBreakthroughActive &&
                (rivalAI == null || !rivalAI.IsCirclingTrack))
            {
                float rivalX = rivalJammer.transform.position.x;
                bool physicallyInsidePack = rivalX >= GetMinBlockerX() - 1.45f &&
                                            rivalX <= GetMaxBlockerX() + 1.45f;
                carryRivalWithPack = physicallyInsidePack && IsFullyBehindCameraLeft(rivalJammer);
            }

            // One entire physical block is exactly one lap. Translate every blocker by
            // precisely that length, preserving each Rigidbody2D velocity, stamina,
            // collision state and every intra-pack distance. Modulo LapLength, every
            // skater remains at the exact same point on the circular track.
            TranslateTeamByOneLap(DerbyTeam.Blue, oneLap);
            TranslateTeamByOneLap(DerbyTeam.Red, oneLap);
            packCenterX += oneLap;

            if (carryRivalWithPack && rivalJammer != null)
            {
                rivalJammer.TranslateWorldPosition(new Vector2(oneLap, 0f));
                if (rivalAI != null) rivalAI.NotifyWorldLapShift();
            }

            Physics2D.SyncTransforms();
        }

        private void TranslateTeamByOneLap(DerbyTeam team, float distance)
        {
            List<SkaterController> blockers = team == DerbyTeam.Blue ? blueBlockers : redBlockers;
            for (int i = 0; i < blockers.Count; i++)
            {
                SkaterController blocker = blockers[i];
                if (blocker != null)
                    blocker.TranslateWorldPosition(new Vector2(distance, 0f));
            }
        }

        private bool IsFullyBehindCameraLeft(SkaterController skater)
        {
            Camera cam = Camera.main;
            if (skater == null || cam == null || !cam.orthographic) return false;

            SpriteRenderer renderer = skater.GetComponent<SpriteRenderer>();
            Bounds bounds = renderer != null
                ? renderer.bounds
                : new Bounds(skater.transform.position, Vector3.one * 0.8f);
            Vector3 rightmost = cam.WorldToViewportPoint(bounds.max);
            float marginX = offscreenResetMargin / Mathf.Max(0.01f, cam.orthographicSize * cam.aspect);
            return rightmost.x < -marginX;
        }

        public float GetMinBlockerX()
        {
            float value = float.PositiveInfinity;
            for (int i = 0; i < blueBlockers.Count; i++)
                if (blueBlockers[i] != null) value = Mathf.Min(value, blueBlockers[i].transform.position.x);
            for (int i = 0; i < redBlockers.Count; i++)
                if (redBlockers[i] != null) value = Mathf.Min(value, redBlockers[i].transform.position.x);
            return float.IsInfinity(value) ? packCenterX - 2f : value;
        }

        public float GetMaxBlockerX()
        {
            float value = float.NegativeInfinity;
            for (int i = 0; i < blueBlockers.Count; i++)
                if (blueBlockers[i] != null) value = Mathf.Max(value, blueBlockers[i].transform.position.x);
            for (int i = 0; i < redBlockers.Count; i++)
                if (redBlockers[i] != null) value = Mathf.Max(value, redBlockers[i].transform.position.x);
            return float.IsNegativeInfinity(value) ? packCenterX + 2f : value;
        }

        public float GetMinBlockerX(DerbyTeam team)
        {
            List<SkaterController> blockers = teams != null ? teams.GetBlockers(team) : new List<SkaterController>();
            float value = float.PositiveInfinity;
            for (int i = 0; i < blockers.Count; i++)
                if (blockers[i] != null) value = Mathf.Min(value, blockers[i].transform.position.x);
            return float.IsInfinity(value) ? packCenterX - 2f : value;
        }

        public float GetMaxBlockerX(DerbyTeam team)
        {
            List<SkaterController> blockers = teams != null ? teams.GetBlockers(team) : new List<SkaterController>();
            float value = float.NegativeInfinity;
            for (int i = 0; i < blockers.Count; i++)
                if (blockers[i] != null) value = Mathf.Max(value, blockers[i].transform.position.x);
            return float.IsNegativeInfinity(value) ? packCenterX + 2f : value;
        }

        public float FindLeastDefendedLane(DerbyTeam defendingTeam)
        {
            List<SkaterController> defenders = teams != null ? teams.GetBlockers(defendingTeam) : new List<SkaterController>();
            float bestY = 0f;
            float bestScore = float.PositiveInfinity;
            for (int lane = 0; lane < 5; lane++)
            {
                float y = Mathf.Lerp(-laneLimit * 0.82f, laneLimit * 0.82f, lane / 4f);
                float score = 0f;
                for (int i = 0; i < defenders.Count; i++)
                {
                    if (defenders[i] == null) continue;
                    float dy = Mathf.Abs(defenders[i].transform.position.y - y);
                    float dx = Mathf.Abs(defenders[i].transform.position.x - packCenterX);
                    score += 1f / (0.35f + dy) + 0.25f / (0.5f + dx);
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    bestY = y;
                }
            }
            return bestY;
        }
    }
}
