#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollerDerby.Editor
{
    /// <summary>
    /// Creates the editable league prefabs and connects them to MainMenu.unity. It runs only from the menu.
    /// Existing prefabs are never regenerated without confirmation.
    /// </summary>
    public static class LeagueUIBuilder
    {
        private const string ScenePath = "Assets/RollerDerby/Scenes/MainMenu.unity";
        private const string UIFolder = "Assets/RollerDerby/Prefabs/UI";
        private const string LeagueFolder = UIFolder + "/League";
        private const string StandingRowPath = LeagueFolder + "/LeagueStandingRow.prefab";
        private const string MatchRowPath = LeagueFolder + "/LeagueMatchRow.prefab";
        private const string PanelsPath = LeagueFolder + "/LeaguePanels.prefab";

        private static readonly Color Shade = new Color(0.005f, 0.012f, 0.025f, 0.84f);
        private static readonly Color Panel = new Color(0.075f, 0.11f, 0.16f, 1f);
        private static readonly Color Primary = new Color(0.06f, 0.58f, 0.62f, 1f);
        private static readonly Color Secondary = new Color(0.17f, 0.23f, 0.32f, 1f);
        private static readonly Color Danger = new Color(0.55f, 0.20f, 0.19f, 1f);
        private static readonly Color League = new Color(0.45f, 0.29f, 0.58f, 1f);
        private static readonly Color Row = new Color(0.105f, 0.15f, 0.21f, 1f);
        private static readonly Color Subtle = new Color(0.65f, 0.82f, 0.89f, 1f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.35f, 1f);

        // Shared by the standings header and its rows so that the columns stay aligned.
        private static readonly string[] ColumnNames = { "PJ", "G", "E", "P", "PF", "PC", "DIF", "PTS" };
        private const float FirstColumn = 0.52f;
        private const float ColumnStep = 0.062f;
        private const float TableWidth = 1640f;

        [MenuItem("Tools/Roller Derby/Install League UI")]
        public static void InstallFromMenu()
        {
            bool anyExists = File.Exists(StandingRowPath) || File.Exists(MatchRowPath) || File.Exists(PanelsPath);
            bool allExist = File.Exists(StandingRowPath) && File.Exists(MatchRowPath) && File.Exists(PanelsPath);
            bool regenerate = !anyExists;
            if (anyExists)
            {
                int choice = EditorUtility.DisplayDialogComplex("Liga",
                    "Los prefabs de la liga ya existen. Regenerarlos descarta los cambios de diseño que les hayas hecho.",
                    allExist ? "Conservar y conectar" : "Cancelar", "Cancelar", "Regenerar");
                if (choice == 1 || (choice == 0 && !allExist)) return;
                regenerate = choice == 2;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Install(regenerate);
        }

        /// <summary>Leaves the scene open and unsaved so the result can be reviewed first.</summary>
        public static void Install(bool regeneratePrefabs)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            MainMenuView menu = Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            Transform overlay = menu != null && menu.optionsPanel != null ? menu.optionsPanel.transform.parent : null;
            if (overlay == null || menu.playButton == null)
            {
                Debug.LogError("No se encontró MainMenuView con sus referencias en " + ScenePath);
                return;
            }

            if (regeneratePrefabs) BuildPrefabs();

            LeagueController current = menu.leagueController;
            if (current != null && regeneratePrefabs)
            {
                Object.DestroyImmediate(current.gameObject);
                current = null;
            }
            if (current == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelsPath);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, overlay);
                instance.SetActive(false);
                menu.leagueController = instance.GetComponent<LeagueController>();
            }
            if (menu.leagueButton == null) menu.leagueButton = AddMenuButton(menu);

            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = menu.leagueController.gameObject;
            Debug.Log("Liga instalada en MainMenu. Revisá la escena y guardala con Ctrl+S.");
        }

        private static Button AddMenuButton(MainMenuView menu)
        {
            Button button = MenuUIFactory.CreateButton(menu.playButton.transform.parent, "LeagueButton", "LIGA",
                new Vector2(0.5f, 0.44f), new Vector2(470f, 82f), null, League, 27);
            button.transform.SetSiblingIndex(menu.playButton.transform.GetSiblingIndex() + 1);
            MoveTo(menu.teamButton, 0.35f);
            MoveTo(menu.storeButton, 0.265f);
            MoveTo(menu.optionsButton, 0.185f);
            return button;
        }

        private static void MoveTo(Button button, float anchorY)
        {
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(rect.anchorMin.x, anchorY);
            rect.anchorMax = new Vector2(rect.anchorMax.x, anchorY);
        }

        private static void BuildPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(LeagueFolder)) AssetDatabase.CreateFolder(UIFolder, "League");
            LeagueStandingRowView standingRow = SavePrefab(BuildStandingRow(), StandingRowPath).GetComponent<LeagueStandingRowView>();
            LeagueMatchRowView matchRow = SavePrefab(BuildMatchRow(), MatchRowPath).GetComponent<LeagueMatchRowView>();
            SavePrefab(BuildPanels(standingRow, matchRow), PanelsPath);
        }

        private static GameObject SavePrefab(GameObject source, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
            Object.DestroyImmediate(source);
            return prefab;
        }

        private static GameObject BuildStandingRow()
        {
            Image background = MenuUIFactory.CreateImage(null, "LeagueStandingRow", Center, new Vector2(TableWidth, 62f), Row);
            Transform root = background.transform;
            LeagueStandingRowView view = background.gameObject.AddComponent<LeagueStandingRowView>();
            view.background = background;
            view.positionText = Text(root, "Position", "1", 0.03f, 0.5f, 60f, 50f, 24);
            view.teamColor = MenuUIFactory.CreateImage(root, "TeamColor", new Vector2(0.065f, 0.5f), new Vector2(26f, 26f), Color.gray);
            view.teamNameText = Text(root, "TeamName", "EQUIPO", 0.28f, 0.5f, 640f, 50f, 24, TextAnchor.MiddleLeft);

            Text[] cells = new Text[ColumnNames.Length];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = Text(root, ColumnNames[i], "0", FirstColumn + ColumnStep * i, 0.5f, 90f, 50f, 24);
            view.playedText = cells[0];
            view.wonText = cells[1];
            view.drawnText = cells[2];
            view.lostText = cells[3];
            view.passesForText = cells[4];
            view.passesAgainstText = cells[5];
            view.differenceText = cells[6];
            view.pointsText = cells[7];
            view.pointsText.fontStyle = FontStyle.Bold;
            view.pointsText.color = Gold;
            return background.gameObject;
        }

        private static GameObject BuildMatchRow()
        {
            Image background = MenuUIFactory.CreateImage(null, "LeagueMatchRow", Center, new Vector2(TableWidth, 92f), Row);
            Transform root = background.transform;
            LeagueMatchRowView view = background.gameObject.AddComponent<LeagueMatchRowView>();
            view.background = background;
            view.homeNameText = Text(root, "HomeName", "LOCAL", 0.21f, 0.5f, 620f, 70f, 26, TextAnchor.MiddleRight);
            view.homeColor = MenuUIFactory.CreateImage(root, "HomeColor", new Vector2(0.42f, 0.5f), new Vector2(28f, 28f), Color.gray);
            view.scoreText = Text(root, "Score", "VS", 0.5f, 0.5f, 200f, 70f, 34, TextAnchor.MiddleCenter, Gold);
            view.scoreText.fontStyle = FontStyle.Bold;
            view.awayColor = MenuUIFactory.CreateImage(root, "AwayColor", new Vector2(0.58f, 0.5f), new Vector2(28f, 28f), Color.gray);
            view.awayNameText = Text(root, "AwayName", "VISITANTE", 0.79f, 0.5f, 620f, 70f, 26, TextAnchor.MiddleLeft);
            return background.gameObject;
        }

        private static GameObject BuildPanels(LeagueStandingRowView standingRow, LeagueMatchRowView matchRow)
        {
            Image shade = MenuUIFactory.CreateStretchPanel(null, "LeaguePanels", Vector2.zero, Vector2.one, Shade);
            Transform root = shade.transform;
            LeagueView view = shade.gameObject.AddComponent<LeagueView>();
            shade.gameObject.AddComponent<LeagueController>();
            view.standingRowPrefab = standingRow;
            view.matchRowPrefab = matchRow;

            Transform panel = CreatePanel(root, "StartPanel", 1000f, 640f, out view.startPanel);
            Title(panel, "LIGA");
            view.startSeasonText = Text(panel, "Season", "TEMPORADA 1", 0.5f, 0.73f, 800f, 50f, 30, TextAnchor.MiddleCenter, Gold);
            Text(panel, "Rules", "8 equipos, 7 fechas. Victoria 3 puntos, empate 1.\n" +
                "Si cerrás el juego durante un partido de liga, perdés 0 - 3.", 0.5f, 0.57f, 880f, 100f, 24);
            view.startMessageText = Text(panel, "Message", "", 0.5f, 0.43f, 880f, 50f, 22, TextAnchor.MiddleCenter, Gold);
            view.startSeasonButton = Button(panel, "StartSeasonButton", "INICIAR TEMPORADA", 0.5f, 0.3f, 460f, 80f, Primary);
            view.startHistoryButton = Button(panel, "HistoryButton", "HISTORIAL", 0.33f, 0.12f, 300f, 66f, Secondary);
            view.startCloseButton = Button(panel, "CloseButton", "VOLVER", 0.67f, 0.12f, 300f, 66f, Secondary);

            panel = CreatePanel(root, "StandingsPanel", 1840f, 980f, out view.standingsPanel);
            view.standingsTitle = Title(panel, "LIGA");
            view.nextMatchText = Text(panel, "NextMatch", "", 0.5f, 0.875f, 1640f, 44f, 26, TextAnchor.MiddleCenter, Gold);
            RectTransform header = MenuUIFactory.CreateRect(panel, "Header", new Vector2(0.5f, 0.815f), new Vector2(0.5f, 0.815f),
                Vector2.zero, new Vector2(TableWidth, 36f));
            Text(header, "Team", "EQUIPO", 0.28f, 0.5f, 640f, 34f, 20, TextAnchor.MiddleLeft, Subtle);
            for (int i = 0; i < ColumnNames.Length; i++)
                Text(header, ColumnNames[i], ColumnNames[i], FirstColumn + ColumnStep * i, 0.5f, 90f, 34f, 20, TextAnchor.MiddleCenter, Subtle);
            view.standingsRows = Rows(panel, 0.795f, 8 * 70f);
            view.playRoundButton = Button(panel, "PlayRoundButton", "VER RIVAL Y JUGAR", 0.17f, 0.075f, 430f, 78f, Primary);
            view.playRoundButtonText = view.playRoundButton.GetComponentInChildren<Text>(true);
            view.fixtureButton = Button(panel, "FixtureButton", "FIXTURE", 0.38f, 0.075f, 270f, 70f, Secondary);
            view.historyButton = Button(panel, "HistoryButton", "HISTORIAL", 0.545f, 0.075f, 270f, 70f, Secondary);
            view.abandonButton = Button(panel, "AbandonButton", "ABANDONAR LIGA", 0.715f, 0.075f, 290f, 70f, Danger);
            view.standingsCloseButton = Button(panel, "CloseButton", "VOLVER", 0.88f, 0.075f, 250f, 70f, Secondary);

            panel = CreatePanel(root, "FixturePanel", 1840f, 800f, out view.fixturePanel);
            Title(panel, "FIXTURE");
            view.fixtureRoundText = Text(panel, "Round", "FECHA 1", 0.5f, 0.82f, 900f, 50f, 28, TextAnchor.MiddleCenter, Gold);
            view.fixtureRows = Rows(panel, 0.75f, 4 * 104f);
            view.previousRoundButton = Button(panel, "PreviousRoundButton", "ANTERIOR", 0.3f, 0.1f, 300f, 72f, Secondary);
            view.fixtureBackButton = Button(panel, "BackButton", "VOLVER A LA TABLA", 0.5f, 0.1f, 380f, 72f, Primary);
            view.nextRoundButton = Button(panel, "NextRoundButton", "SIGUIENTE", 0.7f, 0.1f, 300f, 72f, Secondary);

            panel = CreatePanel(root, "SummaryPanel", 1840f, 900f, out view.summaryPanel);
            view.summaryTitle = Title(panel, "RESUMEN");
            view.summaryResultText = Text(panel, "Result", "", 0.5f, 0.82f, 1200f, 70f, 42, TextAnchor.MiddleCenter, Gold);
            view.summaryResultText.fontStyle = FontStyle.Bold;
            view.summaryRows = Rows(panel, 0.74f, 4 * 104f);
            view.summaryPositionText = Text(panel, "Position", "", 0.5f, 0.21f, 1200f, 50f, 28);
            view.summaryContinueButton = Button(panel, "ContinueButton", "CONTINUAR", 0.5f, 0.09f, 380f, 76f, Primary);

            panel = CreatePanel(root, "SeasonEndPanel", 1200f, 700f, out view.seasonEndPanel);
            view.seasonEndTitle = Title(panel, "FIN DE LA TEMPORADA");
            view.championText = Text(panel, "Champion", "", 0.5f, 0.7f, 1100f, 90f, 42, TextAnchor.MiddleCenter, Gold);
            view.championText.fontStyle = FontStyle.Bold;
            view.finalPositionText = Text(panel, "FinalPosition", "", 0.5f, 0.53f, 1100f, 56f, 30);
            view.prizeText = Text(panel, "Prize", "", 0.5f, 0.41f, 1100f, 56f, 30, TextAnchor.MiddleCenter, Subtle);
            view.newSeasonButton = Button(panel, "NewSeasonButton", "NUEVA TEMPORADA", 0.3f, 0.15f, 420f, 80f, Primary);
            view.finalTableButton = Button(panel, "FinalTableButton", "VER TABLA FINAL", 0.7f, 0.15f, 420f, 80f, Secondary);

            panel = CreatePanel(root, "HistoryPanel", 1500f, 860f, out view.historyPanel);
            Title(panel, "HISTORIAL");
            view.historyTitlesText = Text(panel, "Titles", "TÍTULOS: 0", 0.5f, 0.83f, 900f, 50f, 30, TextAnchor.MiddleCenter, Gold);
            view.historyListText = Text(panel, "List", "", 0.5f, 0.47f, 1400f, 520f, 26, TextAnchor.UpperCenter);
            view.historyBackButton = Button(panel, "BackButton", "VOLVER", 0.5f, 0.08f, 340f, 72f, Secondary);

            panel = CreatePanel(root, "ConfirmPanel", 900f, 420f, out view.confirmPanel);
            // Drawn over the standings, so it needs its own shade to block the buttons behind.
            view.confirmPanel.AddComponent<Image>().color = Shade;
            Title(panel, "¿ABANDONAR LA LIGA?");
            Text(panel, "Message", "Se pierde el progreso de la temporada y no hay premio.", 0.5f, 0.55f, 820f, 90f, 25);
            view.confirmAbandonButton = Button(panel, "ConfirmButton", "ABANDONAR", 0.29f, 0.2f, 340f, 76f, Danger);
            view.cancelAbandonButton = Button(panel, "CancelButton", "SEGUIR JUGANDO", 0.71f, 0.2f, 340f, 76f, Primary);

            view.HideAllPanels();
            return shade.gameObject;
        }

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private static Transform CreatePanel(Transform root, string name, float width, float height, out GameObject panel)
        {
            RectTransform rect = MenuUIFactory.CreateRect(root, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel = rect.gameObject;
            return MenuUIFactory.CreateImage(rect, name + "_Panel", Center, new Vector2(width, height), Panel).transform;
        }

        private static Transform Rows(Transform panel, float topAnchor, float height)
        {
            RectTransform rect = MenuUIFactory.CreateRect(panel, "Rows", new Vector2(0.5f, topAnchor), new Vector2(0.5f, topAnchor),
                Vector2.zero, new Vector2(TableWidth, height), new Vector2(0.5f, 1f));
            VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        private static Text Title(Transform panel, string value)
        {
            Text text = Text(panel, "Title", value, 0.5f, 1f, 1200f, 60f, 38);
            text.fontStyle = FontStyle.Bold;
            text.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            return text;
        }

        private static Text Text(Transform parent, string name, string value, float x, float y, float width, float height,
            int size, TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null)
        {
            return MenuUIFactory.CreateText(parent, name, value, new Vector2(x, y), new Vector2(width, height), size, alignment, color);
        }

        private static Button Button(Transform parent, string name, string label, float x, float y, float width, float height, Color color)
        {
            return MenuUIFactory.CreateButton(parent, name, label, new Vector2(x, y), new Vector2(width, height), null, color, 25);
        }
    }
}
#endif
