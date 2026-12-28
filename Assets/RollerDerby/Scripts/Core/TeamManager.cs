using System.Collections.Generic;
using UnityEngine;

namespace RollerDerby
{
    public class TeamManager : MonoBehaviour
    {
        public static TeamManager Instance { get; private set; }

        [SerializeField] private DerbyTeam playerTeam = DerbyTeam.Blue;
        [SerializeField] private float jammerTransferRange = 6.5f;
        private readonly List<SkaterController> skaters = new List<SkaterController>();
        private SkaterController activePlayerJammer;
        private PlayerInputRouter inputRouter;
        private bool pivotTransferUsed;

        public DerbyTeam PlayerTeam => playerTeam;
        public bool HasUsedPivotTransfer => pivotTransferUsed;
        public SkaterController ActivePlayerJammer => activePlayerJammer;
        public IReadOnlyList<SkaterController> AllSkaters => skaters;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(DerbyTeam team, PlayerInputRouter router)
        {
            playerTeam = team;
            inputRouter = router;
        }

        public void Register(SkaterController skater)
        {
            if (skater != null && !skaters.Contains(skater)) skaters.Add(skater);
        }

        public void SetInitialPlayerJammer(SkaterController jammer)
        {
            if (jammer == null) return;
            if (activePlayerJammer != null) activePlayerJammer.SetPlayerControlled(false);
            activePlayerJammer = jammer;
            activePlayerJammer.SetRole(SkaterRole.Jammer);
            activePlayerJammer.SetPlayerControlled(true);
            RefreshPlayerJammerCollisionRules();
            if (inputRouter != null) inputRouter.SetActiveSkater(activePlayerJammer);
        }


        public DerbyTeam OpponentTeam => playerTeam == DerbyTeam.Blue ? DerbyTeam.Red : DerbyTeam.Blue;

        public SkaterController GetJammer(DerbyTeam team)
        {
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController skater = skaters[i];
                if (skater != null && skater.Team == team && skater.Role == SkaterRole.Jammer)
                    return skater;
            }
            return null;
        }

        /// <summary>
        /// During a successful gesture breakthrough, temporarily disable contact with opposing blockers
        /// so the automatic move cannot be stopped halfway through the pack. All collisions are restored
        /// as soon as the target edge is crossed.
        /// </summary>
        public void SetBreakthroughCollisionIgnore(SkaterController jammer, bool ignore)
        {
            if (jammer == null) return;
            Collider2D jammerCollider = jammer.GetComponent<Collider2D>();
            if (jammerCollider == null) return;

            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController other = skaters[i];
                if (other == null || other == jammer || other.Team == jammer.Team || !other.IsBlocker)
                    continue;

                Collider2D otherCollider = other.GetComponent<Collider2D>();
                if (otherCollider != null)
                    Physics2D.IgnoreCollision(jammerCollider, otherCollider, ignore);
            }
        }

        public List<SkaterController> GetBlockers(DerbyTeam team)
        {
            List<SkaterController> result = new List<SkaterController>();
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController skater = skaters[i];
                if (skater != null && skater.Team == team && skater.IsBlocker)
                    result.Add(skater);
            }
            return result;
        }

        public SkaterController GetNearestBlocker(DerbyTeam team, Vector2 position)
        {
            SkaterController nearest = null;
            float bestSqr = float.PositiveInfinity;
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController candidate = skaters[i];
                if (candidate == null || candidate.Team != team || !candidate.IsBlocker) continue;
                float sqr = ((Vector2)candidate.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    nearest = candidate;
                }
            }
            return nearest;
        }

        public List<SkaterController> GetSkaters(DerbyTeam team)
        {
            List<SkaterController> result = new List<SkaterController>();
            for (int i = 0; i < skaters.Count; i++)
            {
                if (skaters[i] != null && skaters[i].Team == team) result.Add(skaters[i]);
            }
            return result;
        }

        public int CountNearbyTeammates(SkaterController subject, float radius)
        {
            if (subject == null) return 0;
            int count = 0;
            float sqr = radius * radius;
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController candidate = skaters[i];
                if (candidate == null || candidate == subject || candidate.Team != subject.Team) continue;
                if ((candidate.transform.position - subject.transform.position).sqrMagnitude <= sqr)
                    count++;
            }
            return count;
        }


        /// <summary>
        /// Lets an AI jammer flow through her own team's blockers, while retaining full collisions
        /// against the opposing team's defensive wall.
        /// </summary>
        public void SetSameTeamJammerCollisionIgnore(SkaterController jammer, bool ignore)
        {
            if (jammer == null) return;
            Collider2D jammerCollider = jammer.GetComponent<Collider2D>();
            if (jammerCollider == null) return;

            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController teammate = skaters[i];
                if (teammate == null || teammate == jammer || teammate.Team != jammer.Team || !teammate.IsBlocker)
                    continue;
                Collider2D teammateCollider = teammate.GetComponent<Collider2D>();
                if (teammateCollider != null)
                    Physics2D.IgnoreCollision(jammerCollider, teammateCollider, ignore);
            }
        }

        private void RefreshPlayerJammerCollisionRules()
        {
            // Re-evaluate every same-team pair so the previous jammer regains normal blocker collisions
            // after a transfer, while the new jammer can flow through her own pack.
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController a = skaters[i];
                if (a == null) continue;
                Collider2D colliderA = a.GetComponent<Collider2D>();
                if (colliderA == null) continue;

                for (int j = i + 1; j < skaters.Count; j++)
                {
                    SkaterController b = skaters[j];
                    if (b == null || a.Team != b.Team) continue;
                    Collider2D colliderB = b.GetComponent<Collider2D>();
                    if (colliderB == null) continue;
                    bool activePlayerJammerPair = activePlayerJammer != null &&
                                                  (a == activePlayerJammer || b == activePlayerJammer);
                    bool aiJammerPair =
                        (a.GetComponent<OpponentJammerAI>() != null && b.IsBlocker) ||
                        (b.GetComponent<OpponentJammerAI>() != null && a.IsBlocker);
                    Physics2D.IgnoreCollision(colliderA, colliderB, activePlayerJammerPair || aiJammerPair);
                }
            }
        }

        public bool TransferJammerToNearestAlly()
        {
            // The jammer pass to the Pivot is a once-per-match tactical resource.
            if (pivotTransferUsed || activePlayerJammer == null || activePlayerJammer.IsBreakthroughActive)
                return false;

            SkaterController nearest = null;
            float bestSqr = jammerTransferRange * jammerTransferRange;
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController candidate = skaters[i];
                if (candidate == null || candidate == activePlayerJammer) continue;
                // Only the designated Pivot can receive the jammer role.
                if (candidate.Team != playerTeam || candidate.Role != SkaterRole.Pivot) continue;
                float sqr = (candidate.transform.position - activePlayerJammer.transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    nearest = candidate;
                }
            }

            if (nearest == null || nearest.IsExhausted) return false;

            SkaterController oldJammer = activePlayerJammer;
            oldJammer.SetPlayerControlled(false);
            // The old jammer becomes the Pivot, but the one-time transfer cannot be repeated.
            oldJammer.SetRole(SkaterRole.Pivot);

            nearest.SetRole(SkaterRole.Jammer);
            activePlayerJammer = nearest;
            activePlayerJammer.SetPlayerControlled(true);

            // Reset stamina for the handoff: the incoming jammer starts fresh and the outgoing
            // jammer returns to the pack as a healthy Pivot.
            oldJammer.ResetStaminaForPivotTransfer();
            activePlayerJammer.ResetStaminaForPivotTransfer();
            pivotTransferUsed = true;

            RefreshPlayerJammerCollisionRules();
            if (inputRouter != null) inputRouter.SetActiveSkater(activePlayerJammer);
            return true;
        }
    }
}
