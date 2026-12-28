using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RollerDerby
{
    /// <summary>Loads persistent game data and asynchronously transitions to MainMenu using the editable Boot scene UI.</summary>
    [RequireComponent(typeof(BootSceneView))]
    public class BootSceneController : MonoBehaviour
    {
        private BootSceneView view;

        private void Start()
        {
            RollerDerbyGameRuntime.Ensure();
            view = GetComponent<BootSceneView>();
            if (view == null)
            {
                Debug.LogError("BootSceneView no está configurado. Revisá las referencias de BootSceneView en Boot.unity.", this);
                enabled = false;
                return;
            }
            view.SetProgress(0f, "CARGANDO DATOS… 0%");
            StartCoroutine(LoadMenu());
        }

        private IEnumerator LoadMenu()
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(RollerDerbyGameRuntime.MenuSceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                view.SetProgress(0f, "NO SE PUDO CARGAR EL MENÚ");
                yield break;
            }

            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);
                view.SetProgress(progress, "CARGANDO DATOS… " + Mathf.RoundToInt(progress * 100f) + "%");
                yield return null;
            }

            view.SetProgress(1f, "LISTO");
            yield return null;
            operation.allowSceneActivation = true;
        }
    }
}
