using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PixelPipeline.Editor
{
    /// <summary>
    /// Fills in missing shader references before a player is built. Nothing else points at these
    /// shaders, so without the references a build leaves them out and the game has no pixel look,
    /// while the editor, which finds shaders by name, shows nothing wrong.
    /// </summary>
    internal sealed class PixelBuildPreparation : IPreprocessBuildWithReport
    {
        // Ahead of URP, which reads the renderers to decide which shader variants to keep.
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report)
        {
            int prepared = PixelPipelineSetup.PrepareForBuild();
            if (prepared > 0)
                Debug.Log($"[PixelPipeline] Added missing shader references to {prepared} renderer(s) for this build.");
        }
    }
}
