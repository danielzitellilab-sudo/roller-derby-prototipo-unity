using UnityEngine;

namespace RollerDerby
{
    public class PlayerInputRouter : MonoBehaviour
    {
        public static PlayerInputRouter Instance { get; private set; }

        [Header("Random Gesture Event")]
        [SerializeField, Range(0f, 1f)] private float gestureEventChance = 0.28f;
        [SerializeField] private float gestureAttemptCooldown = 1.65f;
        private SkaterController activeSkater;
        private TeamManager teams;
        private PackAIController pack;
        private CameraFollow2D cameraFollow;
        private RollerDerbyHUD hud;
        private float touchDepth;
        private bool touchAccelerate;
        private bool touchBrake;
        private float nextGestureAttemptTime;
        private bool gestureChallengePending;
        private bool matchFinished;
        private bool previousFrameExhausted;

        public SkaterController ActiveSkater => activeSkater;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(TeamManager manager, PackAIController packController, CameraFollow2D cameraController, RollerDerbyHUD hudController,
            float randomGestureChance = 0.28f, float randomGestureCooldown = 1.65f)
        {
            teams = manager;
            pack = packController;
            cameraFollow = cameraController;
            hud = hudController;
            gestureEventChance = Mathf.Clamp01(randomGestureChance);
            gestureAttemptCooldown = Mathf.Max(0.1f, randomGestureCooldown);
        }

        public void SetActiveSkater(SkaterController skater)
        {
            activeSkater = skater;
            previousFrameExhausted = false;
            if (cameraFollow != null) cameraFollow.SetTarget(skater != null ? skater.transform : null);
            if (hud != null) hud.ShowMessage("JAMMER: " + (skater != null ? skater.name : "-"));
        }

        public void SetMatchFinished(bool value)
        {
            matchFinished = value;
            if (matchFinished && activeSkater != null)
                activeSkater.SetPlayerInput(0f, false, false);
        }

        public void SetTouchDepth(float value) { touchDepth = Mathf.Clamp(value, -1f, 1f); }
        public void SetTouchAccelerate(bool value) { touchAccelerate = value; }
        public void SetTouchBrake(bool value) { touchBrake = value; }

        public bool TryStartRandomGestureChallenge(SkaterController impactedSkater)
        {
            if (matchFinished || impactedSkater == null || impactedSkater != activeSkater || impactedSkater.IsExhausted || hud == null || gestureChallengePending || impactedSkater.SpecialCooldownRemaining > 0.1f)
                return false;
            if (Time.unscaledTime < nextGestureAttemptTime || hud.IsGestureChallengeActive)
                return false;

            // A single roll is allowed per collision window, even though Unity reports contacts on both bodies.
            nextGestureAttemptTime = Time.unscaledTime + gestureAttemptCooldown;
            if (Random.value > gestureEventChance)
                return false;

            gestureChallengePending = true;
            touchDepth = 0f;
            touchAccelerate = false;
            touchBrake = false;
            GesturePattern pattern = GesturePatternLibrary.CreateRandom();
            float timeLimit = impactedSkater.GestureChallengeTime;
            hud.BeginGestureChallenge(pattern, timeLimit, success =>
            {
                gestureChallengePending = false;
                if (success && impactedSkater != null)
                {
                    float targetX = pack != null
                        ? pack.GetMaxBlockerX() + 1.45f
                        : impactedSkater.transform.position.x + 4f;
                    bool activated = impactedSkater.ActivateBreakthrough(targetX);
                    hud.ShowMessage(activated
                        ? "¡GESTO COMPLETADO! ¡ATRAVESÁ EL PACK!"
                        : "GESTO COMPLETADO, PERO EL IMPULSO NO ESTÁ DISPONIBLE");
                }
                else
                {
                    float appliedHardHitDamage = 0f;
                    if (impactedSkater != null)
                    {
                        SkaterController hitter = teams != null
                            ? teams.GetNearestBlocker(teams.OpponentTeam, impactedSkater.transform.position)
                            : null;
                        Vector2 hitDirection = hitter != null
                            ? ((Vector2)impactedSkater.transform.position - (Vector2)hitter.transform.position).normalized
                            : Vector2.left;
                        if (hitDirection.x > -0.25f) hitDirection.x = -0.85f;
                        hitDirection.Normalize();
                        appliedHardHitDamage = hitter != null
                            ? hitter.Stats.hardHitStaminaCost
                            : impactedSkater.Stats.hardHitStaminaCost;
                        impactedSkater.ApplyHardHit(hitDirection * 2.8f, appliedHardHitDamage);
                    }
                    hud.ShowMessage("¡GESTO FALLIDO! UNA BLOCKER TE GOLPEÓ: -" + appliedHardHitDamage.ToString("0") + " STAMINA");
                }
            });
            return true;
        }

        public bool TransferJammer()
        {
            if (teams == null || matchFinished || gestureChallengePending ||
                (hud != null && hud.IsGestureChallengeActive) ||
                (activeSkater != null && activeSkater.IsBreakthroughActive)) return false;
            if (teams.HasUsedPivotTransfer)
            {
                if (hud != null) hud.ShowMessage("EL CAMBIO A LA PIVOT YA FUE UTILIZADO EN ESTA CARRERA");
                return false;
            }

            bool transferred = teams.TransferJammerToNearestAlly();
            if (hud != null)
                hud.ShowMessage(transferred
                    ? "¡TRANSFERENCIA A LA PIVOT! STAMINA RESTAURADA"
                    : "ACERCATE A TU PIVOT PARA TRANSFERIR");
            return transferred;
        }

        private void Update()
        {
            if (activeSkater == null) return;

            if (hud != null)
                hud.SetStamina(activeSkater.StaminaNormalized, activeSkater.Stamina,
                    activeSkater.Stats.maxStamina, activeSkater.IsExhausted);

            if (activeSkater.IsExhausted && !previousFrameExhausted && hud != null)
                hud.ShowMessage("¡SIN STAMINA! QUEDÁS FUERA DE ACCIÓN HASTA RECUPERARTE");
            else if (!activeSkater.IsExhausted && previousFrameExhausted && hud != null)
                hud.ShowMessage("¡RECUPERASTE STAMINA! VOLVÉS A LA PISTA");
            previousFrameExhausted = activeSkater.IsExhausted;

            if (matchFinished) return;
            if (Input.GetKeyDown(KeyCode.Tab)) TransferJammer();
            if (activeSkater.IsExhausted)
            {
                activeSkater.SetPlayerInput(0f, false, false);
                return;
            }
            if (hud != null && hud.IsGestureChallengeActive)
            {
                activeSkater.SetPlayerInput(0f, false, false);
                return;
            }

            float keyboardDepth = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keyboardDepth += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keyboardDepth -= 1f;
            float depth = Mathf.Abs(touchDepth) > 0.01f ? touchDepth : keyboardDepth;

            bool accelerate = touchAccelerate || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.RightArrow);
            bool brake = touchBrake || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftArrow);
            activeSkater.SetPlayerInput(depth, accelerate, brake);

        }
    }
}
