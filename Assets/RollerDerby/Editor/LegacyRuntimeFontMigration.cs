#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollerDerby.Editor
{
    /// <summary>
    /// Automatically normalizes every serialized uGUI Text component to Unity's
    /// supported built-in LegacyRuntime.ttf font. Runs on editor load and only
    /// saves scenes/prefabs when a Text component actually needs changing.
    /// </summary>
    [InitializeOnLoad]
    public static class LegacyRuntimeFontMigration
    {
        private const string BuiltInFontName = "LegacyRuntime.ttf";
        private static readonly string[] AssetSearchRoots = { "Assets" };
        private static bool s_RanThisDomain;

        static LegacyRuntimeFontMigration()
        {
            EditorApplication.delayCall += RunIfNeeded;
        }

        private static void RunIfNeeded()
        {
            if (s_RanThisDomain)
                return;

            // Entering Play Mode also reloads the domain, but scenes cannot be opened for editing there.
            // The check already ran when the scripts were loaded in Edit Mode.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunIfNeeded;
                return;
            }

            s_RanThisDomain = true;

            Font legacyRuntimeFont;
            try
            {
                legacyRuntimeFont = Resources.GetBuiltinResource<Font>(BuiltInFontName);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Roller Derby] Could not load " + BuiltInFontName + ". UI fonts were not changed. " + exception.Message);
                return;
            }

            if (legacyRuntimeFont == null)
            {
                Debug.LogError("[Roller Derby] Unity returned a null font for " + BuiltInFontName + ". UI fonts were not changed.");
                return;
            }

            int updatedSceneTexts = 0;
            int updatedPrefabTexts = 0;
            int scannedSceneTexts = 0;
            int scannedPrefabTexts = 0;
            int processedScenes = 0;
            int processedPrefabs = 0;

            Scene originalActiveScene = SceneManager.GetActiveScene();

            try
            {
                string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", AssetSearchRoots);
                foreach (string guid in sceneGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path))
                        continue;

                    bool openedByMigration = false;
                    Scene scene = SceneManager.GetSceneByPath(path);
                    try
                    {
                        if (!scene.IsValid() || !scene.isLoaded)
                        {
                            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                            openedByMigration = true;
                        }

                        if (!scene.IsValid() || !scene.isLoaded)
                            throw new InvalidOperationException("Unity did not load scene " + path);

                        int inspected;
                        int changed = ApplyToScene(scene, legacyRuntimeFont, out inspected);
                        scannedSceneTexts += inspected;
                        updatedSceneTexts += changed;
                        processedScenes++;

                        if (changed > 0)
                        {
                            EditorSceneManager.MarkSceneDirty(scene);
                            if (!EditorSceneManager.SaveScene(scene))
                                throw new InvalidOperationException("Unity could not save scene " + path);
                        }
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError("[Roller Derby] LegacyRuntime font migration failed for scene " + path + ": " + exception);
                    }
                    finally
                    {
                        if (openedByMigration && scene.IsValid() && scene.isLoaded)
                            EditorSceneManager.CloseScene(scene, true);
                    }
                }

                string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", AssetSearchRoots);
                foreach (string guid in prefabGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path))
                        continue;

                    GameObject root = null;
                    try
                    {
                        root = PrefabUtility.LoadPrefabContents(path);
                        if (root == null)
                            throw new InvalidOperationException("Unity returned a null prefab root.");

                        int inspected;
                        int changed = ApplyToHierarchy(root, legacyRuntimeFont, out inspected);
                        scannedPrefabTexts += inspected;
                        updatedPrefabTexts += changed;
                        processedPrefabs++;

                        if (changed > 0)
                        {
                            PrefabUtility.SaveAsPrefabAsset(root, path);
                        }
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError("[Roller Derby] LegacyRuntime font migration failed for prefab " + path + ": " + exception);
                    }
                    finally
                    {
                        if (root != null)
                            PrefabUtility.UnloadPrefabContents(root);
                    }
                }

                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                    SceneManager.SetActiveScene(originalActiveScene);
            }

            Debug.Log("[Roller Derby] LegacyRuntime.ttf verification complete. Checked " +
                      processedScenes + " scenes (" + scannedSceneTexts + " Text components) and " +
                      processedPrefabs + " prefabs (" + scannedPrefabTexts + " Text components). Updated " +
                      updatedSceneTexts + " scene Text components and " + updatedPrefabTexts +
                      " prefab Text components.");
        }

        private static int ApplyToScene(Scene scene, Font font, out int inspected)
        {
            int changed = 0;
            inspected = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                int rootInspected;
                changed += ApplyToHierarchy(root, font, out rootInspected);
                inspected += rootInspected;
            }
            return changed;
        }

        private static int ApplyToHierarchy(GameObject root, Font font, out int inspected)
        {
            int changed = 0;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            inspected = texts.Length;
            foreach (Text text in texts)
            {
                if (text == null || text.font == font)
                    continue;

                Undo.RecordObject(text, "Assign LegacyRuntime UI Font");
                text.font = font;
                EditorUtility.SetDirty(text);
                changed++;
            }
            return changed;
        }
    }
}
#endif
