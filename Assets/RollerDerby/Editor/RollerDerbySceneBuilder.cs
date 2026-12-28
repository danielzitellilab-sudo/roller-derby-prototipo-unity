#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RollerDerby;

namespace RollerDerby.Editor
{
    public static class RollerDerbySceneBuilder
    {
        [MenuItem("Tools/Roller Derby/Open Main Menu Scene")]
        public static void OpenMainMenuScene()
        {
            // The menu UI is serialized directly in MainMenu.unity. This command only opens that scene;
            // it deliberately does not generate or rebuild any UI objects.
            const string scenePath = "Assets/RollerDerby/Scenes/MainMenu.unity";
            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            if (sceneAsset == null)
            {
                Debug.LogError("Main Menu scene was not found at " + scenePath);
                return;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Roller Derby/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("Roller Derby Bootstrap");
            bootstrap.AddComponent<RollerDerbyBootstrap>();

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.backgroundColor = new Color(0.075f, 0.095f, 0.13f, 1f);

            const string folder = "Assets/RollerDerby/Scenes";
            if (!AssetDatabase.IsValidFolder("Assets/RollerDerby")) AssetDatabase.CreateFolder("Assets", "RollerDerby");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/RollerDerby", "Scenes");
            EditorSceneManager.SaveScene(scene, folder + "/RollerDerbyDemo.unity");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = bootstrap;
            Debug.Log("Roller Derby demo scene created at " + folder + "/RollerDerbyDemo.unity");
        }
    }
}
#endif
