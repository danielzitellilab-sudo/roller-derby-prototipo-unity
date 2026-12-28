using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>
    /// Menu behaviour only. The visual hierarchy is authored in MainMenu.unity and reusable UI prefabs.
    /// This component never creates UI GameObjects or visual components at runtime.
    /// </summary>
    [RequireComponent(typeof(MainMenuView))]
    public class MainMenuController : MonoBehaviour
    {
        private RollerDerbyGameRuntime runtime;
        private MainMenuView view;
        private int selectedLineupSlot;
        private string selectedPlayerId;
        private string selectedOpponentTeamId;
        private bool preMatchIsLeague;

        private static readonly Color HomeFallback = new Color(0.14f, 0.72f, 0.87f, 1f);
        private static readonly Color RivalFallback = new Color(0.93f, 0.35f, 0.30f, 1f);
        private static readonly Color CardDefault = new Color(0.105f, 0.15f, 0.21f, 1f);

        private void Start()
        {
            runtime = RollerDerbyGameRuntime.Ensure();
            view = GetComponent<MainMenuView>();
            if (!ValidateView()) return;

            BindStaticButtons();
            runtime.DataChanged += RefreshHeader;
            if (runtime.Iap != null) runtime.Iap.StoreStateChanged += RefreshStoreStatus;

            view.HideAllPanels();
            if (view.playerDetailPanel != null) view.playerDetailPanel.SetActive(false);
            if (view.soundToggle != null) view.soundToggle.SetIsOnWithoutNotify(runtime.Save.soundEnabled);
            if (view.musicToggle != null) view.musicToggle.SetIsOnWithoutNotify(runtime.Save.musicEnabled);
            RefreshHeader();
            RefreshStoreStatus();

            if (view.leagueController != null)
            {
                view.leagueController.Initialize(runtime, ShowLeaguePreMatch, CloseOverlay);
                if (runtime.League.SummaryPending) ShowLeague();
            }
        }

        private void OnDestroy()
        {
            if (runtime != null) runtime.DataChanged -= RefreshHeader;
            if (runtime != null && runtime.Iap != null) runtime.Iap.StoreStateChanged -= RefreshStoreStatus;
        }

        private bool ValidateView()
        {
            if (view == null || view.matchPlayerCardPrefab == null || view.starterPlayerCardPrefab == null ||
                view.reservePlayerCardPrefab == null || view.rewardPlayerCardPrefab == null || view.playButton == null ||
                view.teamManagementPanel == null || view.preMatchPanel == null || view.storePanel == null)
            {
                Debug.LogError("MainMenuView tiene referencias sin asignar en MainMenu.unity. Revisá MainMenuUIRoot en la Jerarquía y las referencias de MainMenuView en el Inspector.", this);
                enabled = false;
                return false;
            }
            return true;
        }

        private void BindStaticButtons()
        {
            Bind(view.playButton, ShowPreMatch);
            Bind(view.teamButton, ShowTeamManagement);
            Bind(view.storeButton, ShowStore);
            Bind(view.optionsButton, ShowOptions);
            Bind(view.leagueButton, ShowLeague);
            Bind(view.optionsCloseButton, CloseOverlay);
            Bind(view.preMatchBackButton, ClosePreMatch);
            Bind(view.startMatchButton, StartMatch);
            Bind(view.teamCloseButton, CloseOverlay);
            Bind(view.detailCloseButton, ClosePlayerDetail);
            Bind(view.buyWheelsSmallButton, () => BuyRealMoneyWheels(GooglePlayIapService.WheelsSmallProductId));
            Bind(view.buyWheelsMediumButton, () => BuyRealMoneyWheels(GooglePlayIapService.WheelsMediumProductId));
            Bind(view.buyWheelsLargeButton, () => BuyRealMoneyWheels(GooglePlayIapService.WheelsLargeProductId));
            Bind(view.buyPackButton, OpenPlayerPack);
            Bind(view.storeCloseButton, CloseOverlay);
            Bind(view.wheelPackContinueButton, ShowStore);
            Bind(view.playerPackContinueButton, ShowStore);

            if (view.soundToggle != null)
            {
                view.soundToggle.onValueChanged.RemoveAllListeners();
                view.soundToggle.onValueChanged.AddListener(value =>
                    runtime.SetAudioSettings(value, runtime.Save.musicEnabled));
            }
            if (view.musicToggle != null)
            {
                view.musicToggle.onValueChanged.RemoveAllListeners();
                view.musicToggle.onValueChanged.AddListener(value =>
                    runtime.SetAudioSettings(runtime.Save.soundEnabled, value));
            }
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            if (action != null) button.onClick.AddListener(action);
        }

        private void RefreshHeader()
        {
            if (view == null || runtime == null) return;
            DerbyTeamData home = runtime.FindTeam(runtime.Save.homeTeamId);
            if (view.homeTeamNameText != null) view.homeTeamNameText.text = home != null ? home.name.ToUpperInvariant() : "TU EQUIPO";
            if (view.walletText != null) view.walletText.text = "RUEDAS: " + runtime.Save.wheels;
            if (view.teamWalletText != null) view.teamWalletText.text = "RUEDAS: " + runtime.Save.wheels;
            if (view.storeWalletText != null) view.storeWalletText.text = "SALDO: " + runtime.Save.wheels + " RUEDAS";
        }

        private void CloseOverlay()
        {
            if (view == null) return;
            view.HideAllPanels();
        }

        private void ShowOptions()
        {
            view.HideAllPanels();
            view.optionsPanel.SetActive(true);
            view.soundToggle.SetIsOnWithoutNotify(runtime.Save.soundEnabled);
            view.musicToggle.SetIsOnWithoutNotify(runtime.Save.musicEnabled);
        }

        private void ShowPreMatch()
        {
            selectedOpponentTeamId = runtime.SelectRandomOpponentTeam();
            if (string.IsNullOrEmpty(selectedOpponentTeamId))
            {
                SetMessage("No hay equipos rivales con cinco jugadoras en el catálogo.");
                return;
            }

            preMatchIsLeague = false;
            ShowPreMatchPanel();
        }

        private void ShowLeague()
        {
            if (view.leagueController == null) return;
            view.HideAllPanels();
            view.leagueController.Open();
        }

        private void ShowLeaguePreMatch()
        {
            selectedOpponentTeamId = runtime.League.NextOpponentId;
            if (string.IsNullOrEmpty(selectedOpponentTeamId)) return;
            preMatchIsLeague = true;
            ShowPreMatchPanel();
        }

        private void ClosePreMatch()
        {
            if (preMatchIsLeague) ShowLeague();
            else CloseOverlay();
        }

        private void ShowPreMatchPanel()
        {
            view.HideAllPanels();
            view.preMatchPanel.SetActive(true);

            DerbyTeamData homeTeam = runtime.FindTeam(runtime.Save.homeTeamId);
            DerbyTeamData opponentTeam = runtime.FindTeam(selectedOpponentTeamId);
            List<DerbyPlayerData> homePlayers = runtime.GetLineupPlayers();
            List<DerbyPlayerData> rivalPlayers = runtime.GetPlayersForTeam(selectedOpponentTeamId).Take(5).ToList();

            SetTeamHeader(homeTeam, HomeFallback, view.homeTeamLogo, view.homeTeamLogoText,
                view.homeTeamName, view.homeTeamAverage, homePlayers);
            SetTeamHeader(opponentTeam, RivalFallback, view.opponentTeamLogo, view.opponentTeamLogoText,
                view.opponentTeamName, view.opponentTeamAverage, rivalPlayers);

            PopulateCards(view.homePlayerCards, homePlayers, homeTeam, view.matchPlayerCardPrefab);
            PopulateCards(view.opponentPlayerCards, rivalPlayers, opponentTeam, view.matchPlayerCardPrefab);
        }

        private void SetTeamHeader(DerbyTeamData team, Color fallback, Image logo, Text logoText,
            Text nameText, Text averageText, List<DerbyPlayerData> players)
        {
            Color teamColor = team != null ? runtime.GetTeamColor(team.id, fallback) : fallback;
            if (logo != null) logo.color = teamColor;
            if (logoText != null) logoText.text = team != null && !string.IsNullOrEmpty(team.logoText)
                ? team.logoText.ToUpperInvariant() : (team != null ? team.name.Substring(0, Mathf.Min(3, team.name.Length)).ToUpperInvariant() : "RD");
            if (nameText != null) nameText.text = team != null ? team.name.ToUpperInvariant() : "EQUIPO";
            if (averageText != null) averageText.text = "PROMEDIO: " + runtime.GetTeamAverage(players);
        }

        private void StartMatch()
        {
            if (string.IsNullOrEmpty(selectedOpponentTeamId)) return;
            if (preMatchIsLeague)
            {
                if (!runtime.TryBeginLeagueMatch()) return;
            }
            else runtime.SetOpponentTeam(selectedOpponentTeamId);
            Time.timeScale = 1f;
            SceneManager.LoadScene(RollerDerbyGameRuntime.RaceSceneName);
        }

        private void ShowTeamManagement()
        {
            selectedLineupSlot = Mathf.Clamp(selectedLineupSlot, 0, 4);
            view.HideAllPanels();
            view.teamManagementPanel.SetActive(true);
            if (view.playerDetailPanel != null) view.playerDetailPanel.SetActive(false);

            DerbyTeamData home = runtime.FindTeam(runtime.Save.homeTeamId);
            if (view.teamManagementTitle != null)
                view.teamManagementTitle.text = "MI EQUIPO  •  " + (home != null ? home.name.ToUpperInvariant() : "CLUB");
            if (view.selectedSlotText != null)
                view.selectedSlotText.text = "PUESTO DE REEMPLAZO ACTUAL: " + (selectedLineupSlot + 1);

            ClearContainer(view.starterCardsContainer);
            List<DerbyPlayerData> starters = runtime.GetLineupPlayers();
            for (int i = 0; i < 5; i++)
            {
                int slot = i;
                DerbyPlayerData player = starters.ElementAtOrDefault(slot);
                PlayerCardView card = CreateCard(view.starterCardsContainer, view.starterPlayerCardPrefab, player, home,
                    player != null ? "VER / MEJORAR" : null,
                    player != null ? (UnityEngine.Events.UnityAction)(() =>
                    {
                        selectedLineupSlot = slot;
                        selectedPlayerId = player.id;
                        ShowPlayerDetail(selectedPlayerId, true);
                    }) : null,
                    slot == selectedLineupSlot ? new Color(0.10f, 0.34f, 0.38f, 1f) : CardDefault);
            }

            ClearContainer(view.reserveCardsContainer);
            List<DerbyPlayerData> reserve = runtime.GetReservePlayers();
            foreach (DerbyPlayerData reservePlayer in reserve)
            {
                DerbyPlayerData captured = reservePlayer;
                CreateCard(view.reserveCardsContainer, view.reservePlayerCardPrefab, captured, home, "VER / INCORPORAR",
                    () => ShowPlayerDetail(captured.id, false), CardDefault);
            }
        }

        private void ShowPlayerDetail(string playerId, bool isStarter)
        {
            DerbyPlayerData player = runtime.FindPlayer(playerId);
            if (player == null || view.playerDetailPanel == null) return;
            selectedPlayerId = playerId;

            DerbyTeamData playerTeam = runtime.FindTeam(player.teamId);
            if (view.detailPortrait != null)
            {
                view.detailPortrait.sprite = PlayerCardArtFactory.GetPortrait(player, playerTeam);
                view.detailPortrait.preserveAspect = true;
            }
            if (view.detailPlayerName != null) view.detailPlayerName.text = player.displayName.ToUpperInvariant();
            if (view.detailPlayerTeamRole != null)
                view.detailPlayerTeamRole.text = (playerTeam != null ? playerTeam.name : player.teamId) + " · " + player.preferredRole;
            if (view.detailPlayerStats != null) view.detailPlayerStats.text = BuildPlayerStats(player);

            BindUpgrade(view.upgradeStrengthButton, playerId, PlayerUpgradeType.Strength, "MEJORAR FUERZA");
            BindUpgrade(view.upgradeSpeedButton, playerId, PlayerUpgradeType.Speed, "MEJORAR VELOCIDAD");
            BindUpgrade(view.upgradeAgilityButton, playerId, PlayerUpgradeType.Agility, "MEJORAR AGILIDAD");
            BindUpgrade(view.upgradeStaminaButton, playerId, PlayerUpgradeType.Stamina, "MEJORAR RESISTENCIA");

            if (view.promotePlayerButton != null)
            {
                view.promotePlayerButton.gameObject.SetActive(!isStarter);
                view.promotePlayerButton.GetComponentInChildren<Text>(true).text = "INCORPORAR EN PUESTO " + (selectedLineupSlot + 1);
                Bind(view.promotePlayerButton, () =>
                {
                    if (runtime.PromoteReservePlayer(playerId, selectedLineupSlot)) ShowTeamManagement();
                    else SetMessage("No se pudo incorporar esa jugadora al puesto seleccionado.");
                });
            }
            view.playerDetailPanel.SetActive(true);
        }

        private void BindUpgrade(Button button, string playerId, PlayerUpgradeType type, string label)
        {
            if (button == null) return;
            button.gameObject.SetActive(true);
            SetButtonLabel(button, label + "  ·  " + UpgradeCostText(playerId, type));
            Bind(button, () => PerformUpgrade(playerId, type));
        }

        private string UpgradeCostText(string playerId, PlayerUpgradeType type)
        {
            int level = runtime.GetUpgradeLevel(playerId, type);
            if (level >= 10) return "MAX";
            return (75 + level * 40) + " RUEDAS";
        }

        private void PerformUpgrade(string playerId, PlayerUpgradeType type)
        {
            if (!runtime.TryUpgrade(playerId, type, out int cost))
            {
                string message = cost > 0 && runtime.Save.wheels < cost
                    ? "No tenés ruedas suficientes para esta mejora."
                    : "Esta mejora llegó al nivel máximo.";
                SetMessage(message);
                ShowPlayerDetail(playerId, runtime.Save.startingLineupIds.Contains(playerId));
                return;
            }

            bool isStarter = runtime.Save.startingLineupIds.Contains(playerId);
            ShowTeamManagement();
            ShowPlayerDetail(playerId, isStarter);
        }

        private void ClosePlayerDetail()
        {
            if (view.playerDetailPanel != null) view.playerDetailPanel.SetActive(false);
        }

        private void ShowStore()
        {
            view.HideAllPanels();
            view.storePanel.SetActive(true);
            RefreshHeader();
            RefreshStoreStatus();
            if (view.buyPackButton != null) SetButtonLabel(view.buyPackButton,
                "COMPRAR SOBRE  ·  " + RollerDerbyGameRuntime.PackPrice + " RUEDAS");
        }

        private void BuyRealMoneyWheels(string productId)
        {
            if (runtime.Iap == null)
            {
                SetMessage("El servicio de Google Play no está inicializado.");
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            runtime.Iap.PurchaseWheels(productId);
#else
            SetMessage("Las compras reales se habilitan en una compilación Android instalada desde Google Play.");
#endif
        }

        private void RefreshStoreStatus()
        {
            if (view == null || view.storeStatusText == null) return;
            view.storeStatusText.text = runtime != null && runtime.Iap != null
                ? runtime.Iap.LastStatus : "Compras reales disponibles al ejecutar la app Android desde Google Play.";
        }

        private void OpenPlayerPack()
        {
            int result = runtime.OpenPack(out DerbyPlayerData newPlayer, out int wheelReward);
            if (result < 0)
            {
                SetMessage("No tenés ruedas suficientes para comprar un sobre.");
                return;
            }
            if (newPlayer != null) ShowPlayerPackResult(newPlayer);
            else ShowWheelPackResult(wheelReward);
        }

        private void ShowWheelPackResult(int wheelReward)
        {
            view.HideAllPanels();
            view.wheelPackResultPanel.SetActive(true);
            if (view.wheelPackRewardText != null) view.wheelPackRewardText.text = "+" + wheelReward + " RUEDAS";
        }

        private void ShowPlayerPackResult(DerbyPlayerData player)
        {
            view.HideAllPanels();
            view.playerPackResultPanel.SetActive(true);
            ClearContainer(view.playerPackCardContainer);
            DerbyTeamData team = runtime.FindTeam(player.teamId);
            CreateCard(view.playerPackCardContainer, view.rewardPlayerCardPrefab, player, team, null, null, CardDefault);
        }

        private void SetMessage(string message)
        {
            if (view != null && view.menuStatusText != null) view.menuStatusText.text = message;
            if (view != null && view.storeStatusText != null && view.storePanel != null && view.storePanel.activeSelf)
                view.storeStatusText.text = message;
        }

        private void PopulateCards(Transform container, List<DerbyPlayerData> players, DerbyTeamData team, PlayerCardView cardPrefab)
        {
            ClearContainer(container);
            if (container == null || cardPrefab == null) return;
            for (int i = 0; i < players.Count; i++)
                CreateCard(container, cardPrefab, players[i], team, null, null, CardBackgroundFor(team));
        }

        private PlayerCardView CreateCard(Transform parent, PlayerCardView cardPrefab, DerbyPlayerData player, DerbyTeamData team,
            string actionLabel, UnityEngine.Events.UnityAction action, Color backgroundColor)
        {
            if (parent == null || cardPrefab == null) return null;
            PlayerCardView card = Instantiate(cardPrefab, parent, false);
            card.name = "PlayerCard_" + (player != null ? player.id : "Empty");
            card.Bind(player, team, runtime, actionLabel, action, backgroundColor);
            return card;
        }

        private static Color CardBackgroundFor(DerbyTeamData team)
        {
            Color color = CardDefault;
            if (team != null && ColorUtility.TryParseHtmlString(team.primaryColor, out Color parsed))
                color = Color.Lerp(CardDefault, parsed, 0.22f);
            return color;
        }

        private static void ClearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);
        }

        private string BuildPlayerStats(DerbyPlayerData player)
        {
            SkaterStats s = runtime.GetEffectiveStats(player);
            return "VELOCIDAD " + s.maxForwardSpeed.ToString("0.0") + "    ACEL. " + s.acceleration.ToString("0.0") +
                   "\nFUERZA " + s.strength.ToString("0.0") + "    EQUILIBRIO " + s.balance.ToString("0.0") +
                   "\nAGILIDAD " + s.depthSpeed.ToString("0.0") + "    STAMINA " + s.maxStamina.ToString("0");
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null) return;
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.text = label;
        }
    }
}
