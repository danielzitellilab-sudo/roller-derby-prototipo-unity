using UnityEngine;
using UnityEngine.UI;

namespace RollerDerby
{
    /// <summary>Editable visual references for the Boot scene loading screen.</summary>
    public class BootSceneView : MonoBehaviour
    {
        public Image progressFill;
        public Text statusText;

        public void SetProgress(float progress, string message)
        {
            if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(progress);
            if (statusText != null) statusText.text = message;
        }
    }
}
