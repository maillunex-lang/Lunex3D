using UnityEngine;
using UnityEngine.Rendering;

namespace Lunex.Diagnostics
{
    public sealed class AL01Diagnostic : MonoBehaviour
    {
        private string summary;

        private void Start()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            string pipelineName = pipeline != null ? pipeline.name : "Built-in";
            summary = $"AL-01 ready | {pipelineName} | {SystemInfo.graphicsDeviceType}";
            Debug.Log($"{summary} | {Screen.width}x{Screen.height} | {Screen.orientation}");
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(24, 24, Screen.width - 48, 40), summary);
        }
    }
}
