using UnityEngine;

namespace RollerDerby
{
    [DisallowMultipleComponent]
    public class RollerDerbyBootstrap : MonoBehaviour
    {
        [Header("Prototype setup")]
        [SerializeField] private DerbyTeam playerTeam = DerbyTeam.Blue;
        [SerializeField] private int blockersPerTeam = 4;
        [SerializeField, Min(1.0f)] private float laneLimit = 2.05f;
        [Tooltip("World-space length of one complete lap. The same length is used by the repeated physical track block and the circular HUD.")]
        [SerializeField, Min(12f)] private float trackLapLength = 42f;
        [SerializeField] private bool createMobileHUD = true;
        [Header("Match Rules")]
        [SerializeField, Min(10f)] private float matchDurationSeconds = 60f;
        [Header("Random Gesture Event")]
        [SerializeField, Range(0f, 1f)] private float gestureEventChance = 0.28f;
        [SerializeField, Min(0.1f)] private float gestureAttemptCooldown = 1.65f;

        private PhysicsMaterial2D frictionlessMaterial;

        private void Start()
        {
            BuildPrototype();
        }

        private void BuildPrototype()
        {
            Application.targetFrameRate = 60;
            Physics2D.gravity = Vector2.zero;
            Physics2D.defaultContactOffset = 0.025f;

            CameraFollow2D cameraFollow = SetupCamera();

            GameObject systems = new GameObject("Game Systems");
            TeamManager teams = systems.AddComponent<TeamManager>();
            PlayerInputRouter input = systems.AddComponent<PlayerInputRouter>();
            PackAIController pack = systems.AddComponent<PackAIController>();
            TrackWorldLoop trackWorld = systems.AddComponent<TrackWorldLoop>();
            RollerDerbyHUD hud = null;
            if (createMobileHUD) hud = systems.AddComponent<RollerDerbyHUD>();
            JammerPassTracker passTracker = systems.AddComponent<JammerPassTracker>();

            teams.Configure(playerTeam, input);
            trackWorld.Configure(cameraFollow, teams, pack, laneLimit, trackLapLength);
            float playableDepth = Mathf.Max(0.5f, laneLimit - 0.38f);
            pack.Configure(teams, playableDepth, trackWorld);
            if (hud != null) hud.Configure(input, teams, trackWorld);
            input.Configure(teams, pack, cameraFollow, hud, gestureEventChance, gestureAttemptCooldown);

            SpawnPack(teams);
            SpawnJammers(teams, pack);
            pack.SetInitialCenter(0f);

            teams.SetInitialPlayerJammer(FindPlayerJammer(teams));
            passTracker.Configure(teams, pack, hud, input, matchDurationSeconds);

            if (hud != null)
            {
                // SpawnPack/SpawnJammers resolve the selected rival from the match setup.
                // Add both identities only now, so the HUD never displays a stale/random rival.
                hud.SetTeamIdentity();
            }
        }

        private CameraFollow2D SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                cam = cameraObject.GetComponent<Camera>();
            }
            cam.backgroundColor = new Color(0.075f, 0.095f, 0.13f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.orthographic = true;
            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow2D>();
            return follow;
        }

        private void SpawnPack(TeamManager teams)
        {
            // Give the scrum more playable depth. The two teams use a slight opposite
            // lane offset, so their blockers form a staggered contest rather than one
            // perfectly aligned wall that seals every route for the jammer.
            float laneEdge = Mathf.Min(1.35f, Mathf.Max(0.70f, laneLimit - 0.70f));
            float[] lanes = blockersPerTeam == 4
                ? new float[] { -laneEdge, -laneEdge / 3f, laneEdge / 3f, laneEdge }
                : BuildLanes(blockersPerTeam);

            for (int i = 0; i < blockersPerTeam; i++)
            {
                // Spawn in two staggered columns per team. This avoids same-team and opposing
                // colliders spawning overlapped before their first AI formation update.
                float columnOffset = (i % 2 == 0 ? -0.42f : 0.42f);
                Vector2 bluePos = new Vector2(-0.84f + columnOffset, lanes[i] - 0.08f);
                Vector2 redPos = new Vector2(0.84f + columnOffset, lanes[i] + 0.08f);
                SkaterRole assignedRole = i == blockersPerTeam - 1 ? SkaterRole.Pivot : SkaterRole.Blocker;
                string roleLabel = assignedRole == SkaterRole.Pivot ? " Pivot" : " Blocker";
                DerbyPlayerData bluePlayer = GetMatchPlayer(DerbyTeam.Blue == playerTeam, i + 1);
                DerbyPlayerData redPlayer = GetMatchPlayer(DerbyTeam.Red == playerTeam, i + 1);
                SkaterStats blueStats = bluePlayer != null ? BuildMatchStats(bluePlayer) : CreateBlockerStats(DerbyTeam.Blue, i);
                SkaterStats redStats = redPlayer != null ? BuildMatchStats(redPlayer) : CreateBlockerStats(DerbyTeam.Red, i);
                string blueName = bluePlayer != null ? bluePlayer.displayName : blueStats.profileName;
                string redName = redPlayer != null ? redPlayer.displayName : redStats.profileName;
                SpawnSkater("Blue " + blueName + roleLabel + " " + (i + 1),
                    DerbyTeam.Blue, assignedRole, bluePos,
                    new Color(0.12f, 0.72f, 0.9f, 1f), false, teams, blueStats);
                SpawnSkater("Red " + redName + roleLabel + " " + (i + 1),
                    DerbyTeam.Red, assignedRole, redPos,
                    new Color(0.94f, 0.31f, 0.29f, 1f), false, teams, redStats);
            }
        }

        private float[] BuildLanes(int count)
        {
            float[] result = new float[Mathf.Max(1, count)];
            float safeLaneEdge = Mathf.Min(1.35f, Mathf.Max(0.70f, laneLimit - 0.70f));
            for (int i = 0; i < result.Length; i++)
            {
                float t = result.Length == 1 ? 0.5f : i / (float)(result.Length - 1);
                result[i] = Mathf.Lerp(-safeLaneEdge, safeLaneEdge, t);
            }
            return result;
        }

        private void SpawnJammers(TeamManager teams, PackAIController pack)
        {
            DerbyTeam awayTeam = playerTeam == DerbyTeam.Blue ? DerbyTeam.Red : DerbyTeam.Blue;
            Color playerColor = playerTeam == DerbyTeam.Blue ? new Color(0.1f, 0.86f, 1f, 1f) : new Color(1f, 0.45f, 0.37f, 1f);
            Color opponentColor = awayTeam == DerbyTeam.Blue ? new Color(0.1f, 0.86f, 1f, 1f) : new Color(1f, 0.45f, 0.37f, 1f);

            DerbyPlayerData playerJammerData = GetMatchPlayer(true, 0);
            SkaterStats playerJammerStats = playerJammerData != null ? BuildMatchStats(playerJammerData) : CreateJammerStats(false);
            string playerJammerName = playerJammerData != null ? playerJammerData.displayName : playerJammerStats.profileName;
            SpawnSkater("Player Jammer - " + playerJammerName, playerTeam, SkaterRole.Jammer,
                new Vector2(-6.3f, -0.15f), playerColor, true, teams, playerJammerStats);

            // Start the rival jammer slightly ahead and on a separate depth lane so she is visible
            // from the opening seconds instead of falling behind the player camera.
            DerbyPlayerData opponentJammerData = GetMatchPlayer(false, 0);
            SkaterStats opponentJammerStats = opponentJammerData != null ? BuildMatchStats(opponentJammerData) : CreateJammerStats(true);
            string opponentJammerName = opponentJammerData != null ? opponentJammerData.displayName : opponentJammerStats.profileName;
            SkaterController opponent = SpawnSkater("Opponent Jammer - " + opponentJammerName,
                awayTeam, SkaterRole.Jammer, new Vector2(-4.75f, 0.58f),
                opponentColor, true, teams, opponentJammerStats);
            OpponentJammerAI opponentAI = opponent.gameObject.AddComponent<OpponentJammerAI>();
            opponentAI.Configure(pack, teams, gestureEventChance, gestureAttemptCooldown);
            teams.SetSameTeamJammerCollisionIgnore(opponent, true);
        }

        private SkaterController SpawnSkater(string name, DerbyTeam team, SkaterRole role, Vector2 position,
            Color color, bool isJammer, TeamManager teams, SkaterStats stats)
        {
            GameObject go = new GameObject(name);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SkaterVisualFactory.GetSprite(isJammer);
            renderer.color = color;
            go.transform.localScale = isJammer ? Vector3.one * 1.12f : Vector3.one;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            // Keep the collider close to the visible token, but slightly more forgiving
            // for blockers so diagonal routes between staggered lanes remain playable.
            collider.radius = isJammer ? 0.38f : 0.37f;
            collider.sharedMaterial = CreateFrictionlessMaterial();

            SkaterController controller = go.AddComponent<SkaterController>();
            controller.Configure(team, role, stats, Mathf.Max(0.5f, laneLimit - 0.38f));
            go.AddComponent<SkaterCollisionHandler>();
            go.AddComponent<SkaterAIController>();
            // The component follows the role: visible for blockers/Pivot, hidden for jammers.
            go.AddComponent<SkaterStaminaBar>();
            go.AddComponent<DepthSorter>();
            teams.Register(controller);
            return controller;
        }

        private PhysicsMaterial2D CreateFrictionlessMaterial()
        {
            if (frictionlessMaterial == null)
            {
                frictionlessMaterial = new PhysicsMaterial2D("Skater - low friction");
                frictionlessMaterial.friction = 0.02f;
                frictionlessMaterial.bounciness = 0.02f;
            }
            return frictionlessMaterial;
        }

        private SkaterStats CreateBlockerStats(DerbyTeam team, int rosterIndex)
        {
            // Each team receives the same archetypes in a different order. Every blocker
            // therefore has a distinct job, while the overall team balance remains comparable.
            int profileCount = blockersPerTeam >= 5 ? 5 : Mathf.Max(1, blockersPerTeam);
            int teamOffset = team == DerbyTeam.Red ? profileCount / 2 : 0;
            int profileIndex = (rosterIndex + teamOffset) % profileCount;
            switch (profileIndex)
            {
                case 0: // Anchor: difficult to displace, but slower to change lanes.
                    return new SkaterStats
                    {
                        profileName = "Ancla",
                        maxForwardSpeed = 5.80f, cruiseForwardSpeed = 1.48f, minForwardSpeed = 0.32f,
                        depthSpeed = 3.05f, acceleration = 5.80f, braking = 8.60f, steeringAcceleration = 8.80f,
                        strength = 7.25f, balance = 7.10f, mass = 2.72f, knockbackResistance = 0.84f,
                        maxStamina = 124f, staminaRecoveryPerSecond = 3.25f, movingRecoveryBonus = 2.25f,
                        exhaustionStunDuration = 0.25f, exhaustionRestartThreshold = 10f,
                        commonCollisionStaminaCost = 3.3f, hardHitStaminaCost = 36f, gestureSkill = 3.3f
                    };

                case 1: // Speedster: reaches lanes quickly, but gives ground in heavy contact.
                    return new SkaterStats
                    {
                        profileName = "Velocista",
                        maxForwardSpeed = 6.95f, cruiseForwardSpeed = 1.72f, minForwardSpeed = 0.42f,
                        depthSpeed = 5.10f, acceleration = 8.55f, braking = 10.0f, steeringAcceleration = 16.2f,
                        strength = 4.05f, balance = 4.15f, mass = 1.72f, knockbackResistance = 0.46f,
                        maxStamina = 101f, staminaRecoveryPerSecond = 3.15f, movingRecoveryBonus = 2.95f,
                        exhaustionStunDuration = 0.25f, exhaustionRestartThreshold = 10f,
                        commonCollisionStaminaCost = 3.1f, hardHitStaminaCost = 35f, gestureSkill = 6.7f
                    };

                case 2: // Technical: best balance of steering, defense and gesture skill.
                    return new SkaterStats
                    {
                        profileName = "Tecnica",
                        maxForwardSpeed = 6.20f, cruiseForwardSpeed = 1.60f, minForwardSpeed = 0.38f,
                        depthSpeed = 4.55f, acceleration = 7.35f, braking = 9.85f, steeringAcceleration = 14.3f,
                        strength = 5.05f, balance = 6.55f, mass = 2.06f, knockbackResistance = 0.65f,
                        maxStamina = 110f, staminaRecoveryPerSecond = 3.85f, movingRecoveryBonus = 2.65f,
                        exhaustionStunDuration = 0.25f, exhaustionRestartThreshold = 10f,
                        commonCollisionStaminaCost = 3.0f, hardHitStaminaCost = 33f, gestureSkill = 8.6f
                    };

                case 3: // Endurance: stays effective longer, but is not exceptional in a sprint.
                    return new SkaterStats
                    {
                        profileName = "Resistente",
                        maxForwardSpeed = 6.02f, cruiseForwardSpeed = 1.58f, minForwardSpeed = 0.36f,
                        depthSpeed = 3.88f, acceleration = 6.75f, braking = 9.45f, steeringAcceleration = 11.6f,
                        strength = 5.35f, balance = 5.65f, mass = 2.22f, knockbackResistance = 0.64f,
                        maxStamina = 145f, staminaRecoveryPerSecond = 4.75f, movingRecoveryBonus = 3.10f,
                        exhaustionStunDuration = 0.25f, exhaustionRestartThreshold = 10f,
                        commonCollisionStaminaCost = 2.9f, hardHitStaminaCost = 34f, gestureSkill = 4.8f
                    };

                default: // Power: strong contact profile, but slower to recover and reposition.
                    return new SkaterStats
                    {
                        profileName = "Potente",
                        maxForwardSpeed = 6.32f, cruiseForwardSpeed = 1.62f, minForwardSpeed = 0.40f,
                        depthSpeed = 3.48f, acceleration = 6.95f, braking = 10.2f, steeringAcceleration = 12.0f,
                        strength = 6.75f, balance = 5.80f, mass = 2.50f, knockbackResistance = 0.77f,
                        maxStamina = 114f, staminaRecoveryPerSecond = 3.55f, movingRecoveryBonus = 2.35f,
                        exhaustionStunDuration = 0.25f, exhaustionRestartThreshold = 10f,
                        commonCollisionStaminaCost = 3.2f, hardHitStaminaCost = 35f, gestureSkill = 4.1f
                    };
            }
        }

        private SkaterStats CreateJammerStats(bool opponent)
        {
            if (opponent)
            {
                // The rival is a more balanced/tactical jammer. Her pace is computed from
                // these own stats by OpponentJammerAI, never from the player's Rigidbody.
                return new SkaterStats
                {
                    profileName = "Tactica",
                    maxForwardSpeed = 7.05f, cruiseForwardSpeed = 3.72f, aiPursuitSpeedRatio = 0.32f,
                    minForwardSpeed = 0.55f, depthSpeed = 4.65f, acceleration = 8.35f,
                    braking = 11.8f, steeringAcceleration = 13.8f,
                    strength = 5.05f, balance = 5.35f, mass = 1.42f, knockbackResistance = 0.58f,
                    maxStamina = 112f, staminaRecoveryPerSecond = 3.55f, movingRecoveryBonus = 2.75f,
                    exhaustionStunDuration = 2.0f, exhaustionRestartThreshold = 15f,
                    commonCollisionStaminaCost = 3.3f, hardHitStaminaCost = 38f, gestureSkill = 7.4f
                };
            }

            // Player jammer favors acceleration, top speed and lane changes over raw power.
            return new SkaterStats
            {
                profileName = "Explosiva",
                maxForwardSpeed = 7.45f, cruiseForwardSpeed = 3.92f, aiPursuitSpeedRatio = 0.52f,
                minForwardSpeed = 0.60f, depthSpeed = 5.25f, acceleration = 9.65f,
                braking = 12.8f, steeringAcceleration = 16.0f,
                strength = 4.50f, balance = 4.35f, mass = 1.24f, knockbackResistance = 0.50f,
                maxStamina = 104f, staminaRecoveryPerSecond = 3.30f, movingRecoveryBonus = 2.80f,
                exhaustionStunDuration = 2.0f, exhaustionRestartThreshold = 15f,
                commonCollisionStaminaCost = 3.4f, hardHitStaminaCost = 40f, gestureSkill = 6.5f
            };
        }


        private DerbyPlayerData GetMatchPlayer(bool isPlayerTeam, int rosterIndex)
        {
            RollerDerbyGameRuntime runtime = RollerDerbyGameRuntime.Instance;
            return runtime != null ? runtime.GetMatchPlayer(isPlayerTeam, rosterIndex) : null;
        }

        private SkaterStats BuildMatchStats(DerbyPlayerData player)
        {
            SkaterStats stats = RollerDerbyGameRuntime.Instance.GetEffectiveStats(player);
            stats.profileName = string.IsNullOrEmpty(player.archetype) ? player.displayName : player.archetype;
            return stats;
        }

        private SkaterController FindPlayerJammer(TeamManager teams)
        {
            for (int i = 0; i < teams.AllSkaters.Count; i++)
            {
                SkaterController skater = teams.AllSkaters[i];
                if (skater != null && skater.Team == playerTeam && skater.Role == SkaterRole.Jammer)
                    return skater;
            }
            return null;
        }
    }
}
