#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PixelPipeline.Runtime
{
    /// <summary>
    /// Editor only. What a new component or settings asset starts out with: the package's own
    /// materials and textures, and the objects already in the scene that it needs.
    /// </summary>
    internal static class PixelEditorDefaults
    {
        private const string PackageRoot = "Packages/com.schyro.pixel-pipeline/";

        public static Texture2D CloudNoise => Load<Texture2D>("Textures/CloudNoise.png");
        public static Material RainDrops => Load<Material>("Materials/MAT_PixelRain.mat");
        public static Material RainSplashes => Load<Material>("Materials/MAT_RainSplash.mat");
        public static Material WindStreaks => Load<Material>("Materials/MAT_WindStreaks.mat");
        public static Material Grass => Load<Material>("Materials/MAT_Grass.mat");
        public static Material Foliage => Load<Material>("Materials/MAT_Foliage.mat");

        /// <summary>The settings the current renderer draws with, or else the first asset in the project.</summary>
        public static PixelPipelineSettings FindSettings()
        {
            PixelPipelineSettings active = PixelRendererFeature.FindActiveSettings();
            if (active != null)
                return active;

            string[] guids = AssetDatabase.FindAssets("t:" + nameof(PixelPipelineSettings));
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<PixelPipelineSettings>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        public static PixelEnvironmentController FindController()
        {
            return Object.FindFirstObjectByType<PixelEnvironmentController>();
        }

        public static Camera FindCamera()
        {
            return Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        }

        /// <summary>The directional lights to use as sun and moon. Only a light named so is taken for the moon.</summary>
        public static void FindSunAndMoon(out Light sun, out Light moon)
        {
            sun = null;
            moon = null;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.InstanceID))
            {
                if (light.type != LightType.Directional)
                    continue;

                if (light.name.IndexOf("moon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    moon = moon != null ? moon : light;
                else if (sun == null || light == RenderSettings.sun)
                    sun = light;
            }
        }

        private static T Load<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(PackageRoot + path);
        }
    }
}
#endif
