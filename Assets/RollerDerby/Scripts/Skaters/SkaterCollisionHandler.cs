using System.Collections.Generic;
using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(SkaterController))]
    public class SkaterCollisionHandler : MonoBehaviour
    {
        private SkaterController skater;
        private readonly Dictionary<int, float> nextContactTime = new Dictionary<int, float>();
        private const float ContactRepeatDelay = 0.52f;

        private void Awake()
        {
            skater = GetComponent<SkaterController>();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            ResolveContact(collision, true);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            ResolveContact(collision, false);
        }

        private void ResolveContact(Collision2D collision, bool allowGestureEvent)
        {
            SkaterController other = collision.collider.GetComponentInParent<SkaterController>();
            if (other == null || other == skater) return;

            // Resolve each pair once. With a dynamic/kinematic contact, process from the dynamic
            // side so the callback is not accidentally discarded by instance-ID ordering.
            bool thisDynamic = skater.Body != null && skater.Body.bodyType == RigidbodyType2D.Dynamic;
            bool otherDynamic = other.Body != null && other.Body.bodyType == RigidbodyType2D.Dynamic;
            if (thisDynamic != otherDynamic)
            {
                if (!thisDynamic) return;
            }
            else if (skater.GetInstanceID() > other.GetInstanceID()) return;

            // If this pair includes the AI jammer, let her attempt the same kind of
            // collision-triggered special as the player. The result is automatic and hidden:
            // either a glowing breakthrough or a physical hit. It is never sent to the HUD.
            OpponentJammerAI opponentJammerAI = skater.GetComponent<OpponentJammerAI>();
            SkaterController contactedByRival = other;
            if (opponentJammerAI == null)
            {
                opponentJammerAI = other.GetComponent<OpponentJammerAI>();
                contactedByRival = skater;
            }
            if (opponentJammerAI != null && contactedByRival != null && contactedByRival.IsBlocker)
                opponentJammerAI.TryResolveHiddenGesture(contactedByRival);

            int id = other.GetInstanceID();
            float now = Time.time;
            if (nextContactTime.TryGetValue(id, out float next) && now < next) return;
            nextContactTime[id] = now + ContactRepeatDelay;

            Vector2 relativeVelocity = skater.Body.linearVelocity - other.Body.linearVelocity;
            float approachSpeed = relativeVelocity.magnitude;

            // Every meaningful contact costs stamina. Hard hits from a failed gesture are handled
            // separately and remove substantially more stamina.
            // Friendly blockers intentionally skate shoulder-to-shoulder. Their formation contact
            // must not silently drain stamina and leave the whole defensive wall exhausted after one lap.
            if (skater.Team != other.Team)
            {
                float contactBase = Mathf.Max(skater.Stats.commonCollisionStaminaCost, other.Stats.commonCollisionStaminaCost);
                float contactDamage = Mathf.Clamp(contactBase + approachSpeed * 0.48f,
                    contactBase * 0.55f, contactBase + 3.8f);
                skater.TakeContactStaminaDamage(contactDamage);
                other.TakeContactStaminaDamage(contactDamage);
            }

            if (allowGestureEvent)
            {
                if (skater.IsPlayerControlled && other.Team != skater.Team && other.IsBlocker)
                    PlayerInputRouter.Instance?.TryStartRandomGestureChallenge(skater);
                else if (other.IsPlayerControlled && skater.Team != other.Team && skater.IsBlocker)
                    PlayerInputRouter.Instance?.TryStartRandomGestureChallenge(other);
            }

            Vector2 separation = (Vector2)other.transform.position - (Vector2)skater.transform.position;
            Vector2 normalizedSeparation = separation.sqrMagnitude > 0.0001f ? separation.normalized : Vector2.right;
            float skaterClosingSpeed = Vector2.Dot(skater.Body.linearVelocity - other.Body.linearVelocity, normalizedSeparation);
            bool skaterIsAttacker = skaterClosingSpeed > 0.05f ||
                                    (Mathf.Abs(skaterClosingSpeed) <= 0.05f && skater.transform.position.x < other.transform.position.x);
            SkaterController attacker = skaterIsAttacker ? skater : other;
            SkaterController defender = attacker == skater ? other : skater;
            Vector2 travelDirection = attacker.Body.linearVelocity - defender.Body.linearVelocity;
            if (travelDirection.sqrMagnitude < 0.01f) travelDirection = Vector2.right;
            travelDirection.Normalize();

            if (attacker.Team == defender.Team)
            {
                // Blockers from the same team still collide physically. Their contact is softer
                // than a jammer hit, but strong enough to make the wall feel like a moving pack.
                // It does not drain stamina, so teammate bumps cannot exhaust the whole line.
                float softPush = Mathf.Clamp(approachSpeed * 0.065f, 0.06f, 0.34f);
                defender.ApplyFriendlyBump(travelDirection * softPush);
                attacker.ApplyFriendlyBump(-travelDirection * softPush * 0.28f);
                return;
            }

            int supportCount = Mathf.Clamp(defender.defensiveCohesionCount, 0, 3);

            // Nearby teammates help hold a line, but never turn it into an anchored wall.
            // Support improves the odds modestly; mass and resistance still allow displacement.
            float support = supportCount * 1.25f;
            if (supportCount > 1)
                support += (supportCount - 1) * (supportCount - 1) * 0.55f;

            bool jammerDrivingIntoBlocker = attacker.Role == SkaterRole.Jammer && defender.IsBlocker;
            if (jammerDrivingIntoBlocker)
                support = Mathf.Min(1.65f, support * 0.40f);

            float impactSpeed = Mathf.Max(approachSpeed, attacker.ForwardSpeed * 1.08f);
            float attackPower = attacker.CurrentStrength * 0.92f + impactSpeed * 0.68f;
            if (jammerDrivingIntoBlocker)
                attackPower += 1.60f;

            float defensePower = defender.Stats.balance * 1.02f + defender.Stats.strength * 0.40f + support;
            if (defender.IsDefensiveBraced)
                defensePower += jammerDrivingIntoBlocker ? 0.75f : 1.35f;
            float difference = attackPower - defensePower;

            // Every hostile contact changes both positions. Winning a collision moves the
            // defender; losing still yields a little ground instead of producing an invulnerable wall.
            if (difference >= 0f)
            {
                float displacement = Mathf.Clamp(0.12f + difference * 0.018f + approachSpeed * 0.014f, 0.08f, 0.38f);
                if (jammerDrivingIntoBlocker) displacement *= 1.22f;
                defender.ApplyImpulse(travelDirection * displacement);
                attacker.ApplyImpulse(-travelDirection * (jammerDrivingIntoBlocker ? 0.06f : 0.12f));
            }
            else
            {
                float recoil = Mathf.Clamp(0.28f + Mathf.Abs(difference) * 0.085f + approachSpeed * 0.035f, 0.20f, 1.25f);
                if (jammerDrivingIntoBlocker) recoil *= 0.45f;
                float defenderYield = Mathf.Clamp(0.055f + approachSpeed * 0.018f, 0.05f, 0.16f);
                attacker.ApplyImpulse(-travelDirection * recoil);
                defender.ApplyImpulse(travelDirection * defenderYield);
            }
        }
    }
}
