using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(SkaterController))]
    public class SkaterAIController : MonoBehaviour
    {
        [SerializeField] private float arrivalRadius = 0.18f;
        private SkaterController skater;
        private Vector2 targetPosition;
        private float speedScale = 1f;
        private float maxForwardSpeedOverride = -1f;
        private bool useDirectVelocity;
        private Vector2 directVelocity;

        private void Awake()
        {
            skater = GetComponent<SkaterController>();
            targetPosition = transform.position;
        }

        public void SetTarget(Vector2 target, float newSpeedScale = 1f)
        {
            SetTarget(target, newSpeedScale, -1f);
        }

        /// <summary>
        /// Sets an AI target while optionally capping only forward speed. The optional cap
        /// is supplied by that skater's own movement profile, never by another skater's input.
        /// </summary>
        public void SetTarget(Vector2 target, float newSpeedScale, float forwardSpeedLimit)
        {
            useDirectVelocity = false;
            targetPosition = target;
            speedScale = Mathf.Clamp(newSpeedScale, 0.1f, 1.4f);
            maxForwardSpeedOverride = forwardSpeedLimit >= 0f
                ? Mathf.Max(0f, forwardSpeedLimit)
                : -1f;
        }

        public void SetDirectVelocity(Vector2 velocity)
        {
            useDirectVelocity = true;
            directVelocity = velocity;
            maxForwardSpeedOverride = -1f;
        }

        private void FixedUpdate()
        {
            if (skater == null || skater.IsPlayerControlled) return;

            if (useDirectVelocity)
            {
                skater.SetAIDesiredVelocity(directVelocity);
                return;
            }

            float maxSpeed = skater.Stats.maxForwardSpeed * speedScale;
            if (maxForwardSpeedOverride >= 0f)
                maxSpeed = Mathf.Min(maxSpeed, Mathf.Max(skater.Stats.minForwardSpeed, maxForwardSpeedOverride));
            Vector2 delta = targetPosition - (Vector2)transform.position;

            // Blockers never coast to a complete stop inside the pack. Their minimum
            // forward speed matches the pack's drift so they stay attached to its anchor.
            if (delta.magnitude <= arrivalRadius)
            {
                float cruise = skater.IsBlocker
                    ? skater.Stats.cruiseForwardSpeed
                    : skater.Stats.minForwardSpeed;
                skater.SetAIDesiredVelocity(new Vector2(Mathf.Min(cruise, maxSpeed), 0f));
                return;
            }

            Vector2 direction = delta.normalized;
            float x;
            if (skater.Role == SkaterRole.Jammer)
            {
                // An AI jammer is always skating forward around the track. A target that
                // happens to be behind only changes her depth lane; it never reverses X.
                x = Mathf.Max(Mathf.Min(skater.Stats.minForwardSpeed, maxSpeed), direction.x * maxSpeed);
            }
            else
            {
                // Blockers may skate backwards briefly when rejoining the pack, but cannot
                // receive an unrestricted full-speed reverse command.
                float reverseLimit = maxSpeed * 0.58f;
                x = Mathf.Clamp(direction.x * maxSpeed, -reverseLimit, maxSpeed);
            }

            float y = direction.y * skater.Stats.depthSpeed * speedScale;
            skater.SetAIDesiredVelocity(new Vector2(x, y));
        }
    }
}
