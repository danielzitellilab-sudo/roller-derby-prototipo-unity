using UnityEngine;

namespace RollerDerby
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class SkaterController : MonoBehaviour
    {
        [SerializeField] private DerbyTeam team = DerbyTeam.Blue;
        [SerializeField] private SkaterRole role = SkaterRole.Blocker;
        [SerializeField] private SkaterStats stats = new SkaterStats();
        [SerializeField] private float depthLimit = 1.32f;
        [Header("Stamina tuning")]
        [SerializeField, Range(0.1f, 1f)] private float blockerStaminaDamageMultiplier = 0.40f;
        [SerializeField, Range(0.1f, 1f)] private float jammerContactStaminaDamageMultiplier = 0.35f;
        [SerializeField, Range(0.5f, 1f)] private float fatiguedBlockerMovementScale = 0.78f;
        [SerializeField, Min(0.05f)] private float blockerExhaustionStumble = 0.22f;

        [Header("Jammer momentum")]
        [Tooltip("A jammer keeps a small forward roll during ordinary body contact. Explicit braking and exhaustion still override it.")]
        [SerializeField, Min(0f)] private float playerJammerContactSpeedFloor = 1.35f;
        [Tooltip("Minimum knockback resistance while skating in the jammer role.")]
        [SerializeField, Range(0f, 0.9f)] private float jammerKnockbackResistanceFloor = 0.52f;

        [Header("Gesture breakthrough")]
        [SerializeField] private float breakthroughSpeedMultiplier = 1.55f;
        [SerializeField] private float breakthroughMaxDuration = 2.8f;
        [SerializeField] private float breakthroughCooldown = 3.5f;

        private Rigidbody2D body;
        private SpriteRenderer mainRenderer;
        private SpriteRenderer glowRenderer;
        private Transform glowTransform;
        private float playerDepthInput;
        private bool accelerateInput;
        private bool brakeInput;
        private Vector2 aiDesiredVelocity;
        private Vector2 externalVelocity;
        private float forwardSpeed;
        private float specialCooldownTimer;
        private float specialStrengthBonus;
        private bool playerControlled;
        private bool breakthroughActive;
        private float breakthroughTargetX;
        private float breakthroughElapsed;

        private float currentStamina;
        private float cleanMovementTimer;
        private float exhaustionTimer;
        private bool exhausted;
        public int defensiveCohesionCount;
        private bool defensiveBrace;
        public DerbyTeam Team => team;
        public SkaterRole Role => role;
        public bool IsBlocker => role == SkaterRole.Blocker || role == SkaterRole.Pivot;
        public SkaterStats Stats => stats;
        public Rigidbody2D Body => body;
        public bool IsPlayerControlled => playerControlled;
        public bool IsBreakthroughActive => breakthroughActive;
        public bool IsExhausted => exhausted;
        /// <summary>True while this blocker is braced as part of a compact defensive formation.</summary>
        public bool IsDefensiveBraced => defensiveBrace;
        public float Stamina => currentStamina;
        public float StaminaNormalized => stats.maxStamina <= 0f ? 0f : Mathf.Clamp01(currentStamina / stats.maxStamina);
        public float ForwardSpeed => forwardSpeed;
        public float CurrentStrength => stats.strength * (IsBlocker && exhausted ? 0.76f : 1f) + specialStrengthBonus;
        public float SpecialCooldownRemaining => specialCooldownTimer;
        public float GestureChallengeTime => Mathf.Clamp(1.5f + stats.gestureSkill * 0.16f + stats.balance * 0.05f, 1.5f, 3.6f);
        public float DepthLimit { get => depthLimit; set => depthLimit = Mathf.Max(0.5f, value); }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            mainRenderer = GetComponent<SpriteRenderer>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.mass = Mathf.Max(0.1f, stats.mass);
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            forwardSpeed = stats.cruiseForwardSpeed;
            currentStamina = stats.maxStamina;
            CreateBreakthroughGlow();
        }

        public void Configure(DerbyTeam newTeam, SkaterRole newRole, SkaterStats newStats, float laneLimit)
        {
            team = newTeam;
            role = newRole;
            stats = newStats != null ? newStats.Clone() : new SkaterStats();
            depthLimit = laneLimit;
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            defensiveBrace = false;
            defensiveCohesionCount = 0;
            body.mass = Mathf.Max(0.1f, stats.mass);
            currentStamina = stats.maxStamina;
            cleanMovementTimer = 1f;
            exhausted = false;
            exhaustionTimer = 0f;
        }

        public void SetRole(SkaterRole newRole)
        {
            role = newRole;
            if (mainRenderer == null) mainRenderer = GetComponent<SpriteRenderer>();
            bool isJammer = newRole == SkaterRole.Jammer;
            if (mainRenderer != null)
            {
                mainRenderer.sprite = SkaterVisualFactory.GetSprite(isJammer);
                if (glowRenderer != null) glowRenderer.sprite = mainRenderer.sprite;
            }
            transform.localScale = isJammer ? Vector3.one * 1.12f : Vector3.one;
            // Pivot deliberately uses blocker visuals and blocker-sized collision.
            // A skater who changes out of the blocker role no longer receives formation mass.
            if (body != null)
            {
                if (!IsBlocker && defensiveBrace)
                {
                    defensiveBrace = false;
                    body.bodyType = RigidbodyType2D.Dynamic;
                }
                body.mass = Mathf.Max(0.1f, stats.mass);
            }
            defensiveCohesionCount = 0;
        }

        /// <summary>
        /// Nearby blockers support one another. Cohesion adds a modest amount of mass and
        /// defensive stability, while still allowing meaningful movement from physical impacts.
        /// </summary>
        public void SetDefensiveCohesion(int nearbyBlockers, bool shouldBrace)
        {
            defensiveCohesionCount = IsBlocker ? Mathf.Clamp(nearbyBlockers, 0, 3) : 0;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (body == null) return;

            defensiveBrace = IsBlocker && shouldBrace && defensiveCohesionCount >= 2;
            if (body.bodyType != RigidbodyType2D.Dynamic)
                body.bodyType = RigidbodyType2D.Dynamic;

            // Cohesion gives a modest advantage, not an immovable wall. The group should
            // resist slightly better while still yielding space under sustained physical pressure.
            float massMultiplier = 1f + defensiveCohesionCount * 0.16f + (defensiveBrace ? 0.12f : 0f);
            body.mass = Mathf.Max(0.1f, stats.mass * massMultiplier);
        }

        public void SetPlayerControlled(bool value)
        {
            playerControlled = value;
            playerDepthInput = 0f;
            accelerateInput = false;
            brakeInput = false;
            aiDesiredVelocity = Vector2.zero;
        }

        public void SetPlayerInput(float depthAxis, bool accelerate, bool brake)
        {
            if (breakthroughActive || exhausted) return;
            playerDepthInput = Mathf.Clamp(depthAxis, -1f, 1f);
            accelerateInput = accelerate;
            brakeInput = brake;
        }

        public void SetAIDesiredVelocity(Vector2 velocity)
        {
            // AI blockers continue taking part in the scrum while fatigued. Their movement
            // is reduced in FixedUpdate, but their AI target must keep updating normally.
            if (breakthroughActive || (exhausted && (!IsBlocker || playerControlled))) return;
            aiDesiredVelocity = velocity;
        }

        public void ApplyImpulse(Vector2 velocityChange)
        {
            if (breakthroughActive || (exhausted && (!IsBlocker || playerControlled))) return;

            // A supported blocker is steadier, but should never become almost immune to pushes.
            float resistance = defensiveBrace
                ? Mathf.Clamp(stats.knockbackResistance, 0.42f, 0.74f)
                : stats.knockbackResistance;
            // Strength contributes to resisting displacement as well as winning contact
            // checks. It is intentionally a modest bonus because mass and balance already
            // contribute to physical stability through the Rigidbody and collision rules.
            float strengthStability = Mathf.InverseLerp(3.5f, 7.5f, stats.strength) * 0.10f;
            resistance += strengthStability;
            if (role == SkaterRole.Jammer)
                resistance = Mathf.Max(resistance, jammerKnockbackResistanceFloor);
            resistance = Mathf.Clamp(resistance, 0f, 0.92f);
            if (IsBlocker && exhausted)
                resistance *= 0.72f;

            externalVelocity += velocityChange * (1f - resistance);
        }

        /// <summary>
        /// Small teammate-to-teammate bumps remain noticeable even while blockers are braced.
        /// They are deliberately much softer than hostile hits and never cost stamina.
        /// </summary>
        public void ApplyFriendlyBump(Vector2 velocityChange)
        {
            if (breakthroughActive || (exhausted && (!IsBlocker || playerControlled))) return;
            float strengthStability = Mathf.InverseLerp(3.5f, 7.5f, stats.strength) * 0.08f;
            float resistance = Mathf.Clamp(stats.knockbackResistance + strengthStability, 0f, 0.58f);
            if (IsBlocker && exhausted)
                resistance *= 0.75f;
            externalVelocity += velocityChange * (1f - resistance);
        }

        /// <summary>Applies stamina loss from an ordinary body-to-body collision.</summary>
        public void TakeContactStaminaDamage(float amount)
        {
            // Routine pack contact must not exhaust a jammer simply because she remains
            // pressed against several blockers. Failed gesture hits still use ApplyHardHit
            // and retain their full, intentional stamina penalty.
            if (role == SkaterRole.Jammer)
                amount *= jammerContactStaminaDamageMultiplier;
            ApplyStaminaDamage(amount);
        }

        /// <summary>Applies a stronger blocker hit and its physical knockback.</summary>
        public void ApplyHardHit(Vector2 impulse, float staminaDamage = -1f)
        {
            ApplyStaminaDamage(staminaDamage >= 0f ? staminaDamage : stats.hardHitStaminaCost);
            if (!exhausted || (IsBlocker && !playerControlled))
                ApplyImpulse(impulse);
        }

        /// <summary>
        /// Refills a skater after the team's one permitted Pivot handoff. Both skaters involved
        /// are refreshed so the new jammer does not inherit exhaustion and the outgoing jammer
        /// returns to the pack ready to skate as Pivot.
        /// </summary>
        public void ResetStaminaForPivotTransfer()
        {
            currentStamina = stats.maxStamina;
            cleanMovementTimer = 1f;
            exhaustionTimer = 0f;
            exhausted = false;
            externalVelocity = Vector2.zero;
            playerDepthInput = 0f;
            accelerateInput = false;
            brakeInput = false;
            aiDesiredVelocity = Vector2.zero;
            forwardSpeed = stats.cruiseForwardSpeed;
            if (body != null)
                body.linearVelocity = Vector2.zero;
        }

        private void ApplyStaminaDamage(float amount)
        {
            if (amount <= 0f || exhausted) return;

            // Blockers spend less energy on the repeated contact work of the scrum.
            // Jammer stamina remains unchanged, so managing speed and impacts still matters.
            if (IsBlocker)
                amount *= blockerStaminaDamageMultiplier;

            currentStamina = Mathf.Max(0f, currentStamina - amount);
            cleanMovementTimer = 0f;
            if (currentStamina <= 0f)
                EnterExhaustion();
        }

        private void EnterExhaustion()
        {
            exhausted = true;
            bool AIBlocker = IsBlocker && !playerControlled;
            exhaustionTimer = AIBlocker
                ? blockerExhaustionStumble
                : Mathf.Max(0.25f, stats.exhaustionStunDuration);
            currentStamina = 0f;

            // A blocker suffers a short stumble, but keeps her AI intent and momentum.
            // She then skates at reduced effectiveness while stamina rebuilds. Jammer
            // exhaustion retains the stronger stop/restart gate from the original design.
            if (!AIBlocker)
            {
                playerDepthInput = 0f;
                accelerateInput = false;
                brakeInput = false;
                aiDesiredVelocity = Vector2.zero;
                externalVelocity = Vector2.zero;
                if (body != null) body.linearVelocity = Vector2.zero;
            }
        }

        private void UpdateStamina(float dt)
        {
            if (exhausted)
            {
                if (exhaustionTimer > 0f)
                {
                    exhaustionTimer = Mathf.Max(0f, exhaustionTimer - dt);
                    return;
                }

                // AI blockers recover while continuing to skate. They remain fatigued until
                // they rebuild a small reserve, but never wait motionless for that reserve.
                if (IsBlocker && !playerControlled)
                {
                    float recovery = stats.staminaRecoveryPerSecond * 1.35f;
                    currentStamina = Mathf.MoveTowards(currentStamina,
                        Mathf.Max(stats.exhaustionRestartThreshold, 1f), recovery * dt);
                    if (currentStamina >= stats.exhaustionRestartThreshold)
                    {
                        exhausted = false;
                        cleanMovementTimer = 0f;
                    }
                    return;
                }

                currentStamina = Mathf.MoveTowards(currentStamina,
                    Mathf.Max(stats.exhaustionRestartThreshold, 1f),
                    stats.staminaRecoveryPerSecond * dt);
                if (currentStamina >= stats.exhaustionRestartThreshold)
                {
                    exhausted = false;
                    cleanMovementTimer = 0f;
                    forwardSpeed = stats.minForwardSpeed;
                }
                return;
            }

            cleanMovementTimer += dt;
            if (currentStamina >= stats.maxStamina) return;

            float speedRatio = body != null
                ? Mathf.Clamp01(body.linearVelocity.magnitude / Mathf.Max(1f, stats.maxForwardSpeed))
                : 0f;
            float recoveryRate = stats.staminaRecoveryPerSecond * 0.35f;
            if (cleanMovementTimer >= 0.55f && speedRatio > 0.08f)
                recoveryRate = stats.staminaRecoveryPerSecond * (1f + speedRatio * stats.movingRecoveryBonus);

            currentStamina = Mathf.Min(stats.maxStamina, currentStamina + recoveryRate * dt);
        }

        /// <summary>
        /// Shifts this skater by an exact world-space offset without resetting momentum
        /// or gameplay state. Used only when an off-screen object is rebased by an exact
        /// whole lap on the unfolded track; its circular position is therefore unchanged.
        /// </summary>
        public void TranslateWorldPosition(Vector2 offset)
        {
            if (offset.sqrMagnitude <= 0.000001f) return;
            if (body == null) body = GetComponent<Rigidbody2D>();
            Vector2 shifted = body != null ? body.position + offset : (Vector2)transform.position + offset;
            if (body != null)
            {
                // Avoid interpolation drawing a streak across the full lap rebase.
                RigidbodyInterpolation2D interpolation = body.interpolation;
                body.interpolation = RigidbodyInterpolation2D.None;
                body.position = shifted;
                transform.position = new Vector3(shifted.x, shifted.y, transform.position.z);
                body.interpolation = interpolation;
            }
            else
            {
                transform.position = new Vector3(shifted.x, shifted.y, transform.position.z);
            }
            if (breakthroughActive) breakthroughTargetX += offset.x;
        }

        public void Teleport(Vector2 position)
        {
            if (breakthroughActive) FinishBreakthrough();
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            externalVelocity = Vector2.zero;
            forwardSpeed = stats.cruiseForwardSpeed;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        /// <summary>
        /// Starts an automatic, short breakthrough after a successful gesture.
        /// The caller supplies a target just beyond the pack's front edge.
        /// </summary>
        public bool ActivateBreakthrough(float targetX)
        {
            if (specialCooldownTimer > 0f || breakthroughActive || exhausted) return false;

            breakthroughActive = true;
            breakthroughElapsed = 0f;
            breakthroughTargetX = Mathf.Max(targetX, transform.position.x + 1.6f);
            specialCooldownTimer = breakthroughCooldown;
            specialStrengthBonus = 5f;
            playerDepthInput = 0f;
            accelerateInput = false;
            brakeInput = false;
            externalVelocity = Vector2.zero;

            if (glowRenderer != null) glowRenderer.enabled = true;
            if (TeamManager.Instance != null)
                TeamManager.Instance.SetBreakthroughCollisionIgnore(this, true);
            return true;
        }

        private void CreateBreakthroughGlow()
        {
            if (mainRenderer == null) return;
            GameObject glow = new GameObject("BreakthroughGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            glow.transform.localScale = Vector3.one * 1.72f;
            glowTransform = glow.transform;

            glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = mainRenderer.sprite;
            glowRenderer.color = new Color(0.18f, 1f, 0.92f, 0.38f);
            glowRenderer.sortingLayerID = mainRenderer.sortingLayerID;
            glowRenderer.sortingOrder = mainRenderer.sortingOrder - 1;
            glowRenderer.enabled = false;
        }

        private void Update()
        {
            if (!breakthroughActive || glowRenderer == null || glowTransform == null) return;
            float pulse = (Mathf.Sin(Time.unscaledTime * 17f) + 1f) * 0.5f;
            glowRenderer.color = new Color(0.18f, 1f, 0.92f, Mathf.Lerp(0.28f, 0.68f, pulse));
            float scale = Mathf.Lerp(1.58f, 1.92f, pulse);
            glowTransform.localScale = Vector3.one * scale;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            specialCooldownTimer = Mathf.Max(0f, specialCooldownTimer - dt);
            UpdateStamina(dt);

            if (exhausted)
            {
                if (IsBlocker && !playerControlled)
                {
                    // Fatigue weakens the blocker but does not remove her from the scrum:
                    // she keeps following her current tactical target and remains pushable.
                    Vector2 tiredTarget = aiDesiredVelocity;
                    tiredTarget.x = Mathf.Max(stats.minForwardSpeed, tiredTarget.x);
                    externalVelocity = Vector2.MoveTowards(externalVelocity, Vector2.zero, 3.8f * dt);
                    body.linearVelocity = Vector2.MoveTowards(body.linearVelocity,
                        tiredTarget * fatiguedBlockerMovementScale + externalVelocity,
                        stats.steeringAcceleration * 0.72f * dt);
                    ClampBlockerDepth();
                }
                else
                {
                    externalVelocity = Vector2.zero;
                    body.linearVelocity = Vector2.zero;
                }
                return;
            }

            Vector2 desiredVelocity;
            if (breakthroughActive)
            {
                breakthroughElapsed += dt;
                forwardSpeed = Mathf.Max(stats.maxForwardSpeed, stats.maxForwardSpeed * breakthroughSpeedMultiplier);
                desiredVelocity = new Vector2(forwardSpeed, 0f);
            }
            else if (playerControlled)
            {
                float targetSpeed = stats.cruiseForwardSpeed;
                float rate = stats.acceleration;
                if (brakeInput)
                {
                    targetSpeed = stats.minForwardSpeed;
                    rate = stats.braking;
                }
                else if (accelerateInput)
                {
                    targetSpeed = stats.maxForwardSpeed;
                    rate = stats.acceleration;
                }

                forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, rate * dt);
                desiredVelocity = new Vector2(forwardSpeed, playerDepthInput * stats.depthSpeed);
            }
            else
            {
                desiredVelocity = aiDesiredVelocity;
                forwardSpeed = Mathf.Max(0f, desiredVelocity.x);
            }

            externalVelocity = Vector2.MoveTowards(externalVelocity, Vector2.zero, 5.8f * dt);
            Vector2 target = desiredVelocity + externalVelocity;
            Vector2 current = body.linearVelocity;

            // Forward acceleration and lateral steering are separate attributes. AI skaters
            // use the same steering stat as the player, so high-agility blockers actually
            // reach defensive lanes faster while heavy/low-agility skaters turn more slowly.
            float forwardAcceleration = breakthroughActive
                ? stats.acceleration * 2.4f
                : (playerControlled ? stats.acceleration : stats.acceleration * 1.6f);
            float lateralAcceleration = breakthroughActive
                ? stats.steeringAcceleration * 2.4f
                : stats.steeringAcceleration * (playerControlled ? 1f : 1.1f);
            body.linearVelocity = new Vector2(
                Mathf.MoveTowards(current.x, target.x, forwardAcceleration * dt),
                Mathf.MoveTowards(current.y, target.y, lateralAcceleration * dt));

            // Ordinary rigidbody contacts can momentarily remove all horizontal momentum
            // when a light jammer meets several heavier blockers. Preserve a controlled
            // forward roll unless the player explicitly brakes. This does not override
            // the exhaustion gate or gesture pause above.
            if (playerControlled && role == SkaterRole.Jammer && !brakeInput && !breakthroughActive)
            {
                float forwardFloor = Mathf.Min(Mathf.Max(stats.minForwardSpeed, playerJammerContactSpeedFloor),
                    stats.cruiseForwardSpeed);
                if (body.linearVelocity.x < forwardFloor)
                    body.linearVelocity = new Vector2(forwardFloor, body.linearVelocity.y);
            }

            Vector2 pos = body.position;
            // Blocker colliders/sprites have a larger footprint than their center point.
            // Keep blockers inside a visual safety margin so they do not skate over the rail.
            float movementDepthLimit = IsBlocker
                ? Mathf.Max(0.25f, depthLimit - 0.20f)
                : depthLimit;
            if (pos.y > movementDepthLimit)
            {
                pos.y = movementDepthLimit;
                body.position = pos;
                if (body.linearVelocity.y > 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            }
            else if (pos.y < -movementDepthLimit)
            {
                pos.y = -movementDepthLimit;
                body.position = pos;
                if (body.linearVelocity.y < 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            }

            if (breakthroughActive && (body.position.x >= breakthroughTargetX || breakthroughElapsed >= breakthroughMaxDuration))
                FinishBreakthrough();
        }


        private void ClampBlockerDepth()
        {
            if (!IsBlocker || body == null) return;
            Vector2 pos = body.position;
            float limit = Mathf.Max(0.25f, depthLimit - 0.20f);
            if (pos.y > limit)
            {
                pos.y = limit;
                body.position = pos;
                if (body.linearVelocity.y > 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            }
            else if (pos.y < -limit)
            {
                pos.y = -limit;
                body.position = pos;
                if (body.linearVelocity.y < 0f) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            }
        }

        private void FinishBreakthrough()
        {
            if (!breakthroughActive) return;
            breakthroughActive = false;
            specialStrengthBonus = 0f;
            if (glowRenderer != null) glowRenderer.enabled = false;
            if (TeamManager.Instance != null)
                TeamManager.Instance.SetBreakthroughCollisionIgnore(this, false);
        }

        private void OnDisable()
        {
            if (breakthroughActive) FinishBreakthrough();
        }
    }
}
