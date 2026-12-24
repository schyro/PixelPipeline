using System.Collections.Generic;
using PixelPipeline.Runtime;
using UnityEditor;
using UnityEngine;

namespace PixelPipeline.Editor
{
    /// <summary>
    /// The ordinary Inspector with a note above it for everything that keeps the component from
    /// working. These components do nothing while something is missing, so without a note there is
    /// no telling why.
    /// </summary>
    public abstract class PixelComponentEditor : UnityEditor.Editor
    {
        private readonly List<string> _problems = new();

        public override void OnInspectorGUI()
        {
            if (!serializedObject.isEditingMultipleObjects)
            {
                _problems.Clear();
                CollectProblems(_problems);
                foreach (string problem in _problems)
                    EditorGUILayout.HelpBox(problem, MessageType.Warning);
            }

            DrawDefaultInspector();
        }

        protected abstract void CollectProblems(List<string> problems);

        protected T Reference<T>(string property) where T : Object
        {
            return serializedObject.FindProperty(property).objectReferenceValue as T;
        }

        /// <summary>Notes a missing settings asset, or one the renderer does not draw with.</summary>
        protected static void CheckSettings(PixelPipelineSettings settings, string consequence, List<string> problems)
        {
            if (settings == null)
            {
                problems.Add("Settings is empty, so this component does nothing.");
                return;
            }

            PixelPipelineSettings rendered = PixelRendererFeature.FindActiveSettings(settings);
            if (rendered != null && rendered != settings)
                problems.Add($"The renderer draws with '{rendered.name}', not with '{settings.name}'. {consequence}");
        }

        /// <summary>The settings of the controller an effect follows, or null after noting why there are none.</summary>
        protected PixelPipelineSettings CheckController(List<string> problems, bool needsCamera)
        {
            var controller = Reference<PixelEnvironmentController>("environmentController");
            if (controller == null)
            {
                problems.Add("Environment Controller is empty, so nothing is drawn.");
                return null;
            }

            if (needsCamera && controller.TargetCamera == null)
                problems.Add("The Environment Controller has no Target Camera, so nothing is drawn.");
            if (controller.Profile == null)
                problems.Add("The Environment Controller has no Settings, so nothing is drawn.");
            return controller.Profile;
        }
    }

    [CustomEditor(typeof(PixelEnvironmentController))]
    public sealed class PixelEnvironmentControllerEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            var settings = Reference<PixelPipelineSettings>("settings");
            CheckSettings(settings, "Clouds, god rays, and rain only follow this controller's weather when both use the same asset.", problems);

            bool dayNight = settings != null && settings.Environment.DayNight.Enabled;
            if (dayNight && Reference<Light>("sunLight") == null)
                problems.Add("Sun Light is empty, so the time of day does not move the sunlight.");

            var camera = Reference<Camera>("targetCamera");
            if (camera == null)
                problems.Add("Target Camera is empty, so it does not rain and the sky colour does not follow the time of day.");
            else if (dayNight && camera.clearFlags != CameraClearFlags.SolidColor)
                problems.Add($"The background of '{camera.name}' is not a solid colour, so the sky colours of the day and night cycle do not show. Set its Background Type to Solid Color.");
        }
    }

    [CustomEditor(typeof(PixelRainRenderer))]
    public sealed class PixelRainRendererEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            PixelPipelineSettings settings = CheckController(problems, true);
            if (settings == null)
                return;

            PixelRainSettings rain = settings.Environment.Rain;
            if (rain.DropMaterial == null)
                problems.Add("The Rain page of the settings has no Drop Material, so no drops are drawn.");
            if (rain.Impacts && rain.SplashMaterial == null)
                problems.Add("The Rain page of the settings has no Splash Material, so drops land without a splash.");
        }
    }

    [CustomEditor(typeof(PixelWindStreakRenderer))]
    public sealed class PixelWindStreakRendererEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            PixelPipelineSettings settings = CheckController(problems, false);
            if (settings != null && settings.Environment.WindStreaks.Enabled && settings.Environment.WindStreaks.Material == null)
                problems.Add("The Wind Streaks page of the settings has no Material, so no streaks are drawn.");
        }
    }

    [CustomEditor(typeof(PixelWaterPlanarReflection))]
    public sealed class PixelWaterPlanarReflectionEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            var reflection = (PixelWaterPlanarReflection)target;
            var settings = Reference<PixelPipelineSettings>("settings");
            CheckSettings(settings, "The water is drawn with the renderer's asset.", problems);
            if (settings != null && !settings.Water.EnablePlanarReflection)
                problems.Add("Planar Reflection is off in the settings.");
            if (Reference<Camera>("targetCamera") == null && Camera.main == null)
                problems.Add("Target Camera is empty and no camera is tagged MainCamera, so there is no reflection.");
            if (reflection.gameObject.layer == 0)
                problems.Add("The water is on the Default layer. Its own layer is left out of the reflection, so nothing on Default is mirrored. Put the water on a layer of its own.");
            if (reflection.IsBlockedByAnother)
                problems.Add("Another water surface already provides the reflection. There is one at a time, and every water material shows it, which is right for surfaces at the same height.");
        }
    }

    [CustomEditor(typeof(PixelWaterShoreline))]
    public sealed class PixelWaterShorelineEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            if (((PixelWaterShoreline)target).gameObject.layer == 0)
                problems.Add("The water is on the Default layer. Its own layer does not count as shore, so ground and rocks on Default get no foam. Put the water on a layer of its own.");
        }
    }

    [CustomEditor(typeof(PixelPerfectIsometricCamera))]
    public sealed class PixelPerfectIsometricCameraEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            CheckSettings(Reference<PixelPipelineSettings>("settings"), "The camera snaps to a pixel grid of the wrong size unless both use the same asset.", problems);

            var rig = (PixelPerfectIsometricCamera)target;
            var camera = Reference<Camera>("controlledCamera");
            if (camera == null)
                camera = rig.GetComponentInChildren<Camera>();
            if (camera == null)
                problems.Add("Controlled Camera is empty and there is no camera on this object or below it.");
            else if (!camera.orthographic)
                problems.Add($"'{camera.name}' is a perspective camera. It is switched to orthographic when the game starts.");
        }
    }

    [CustomEditor(typeof(GrassSpawner))]
    public sealed class GrassSpawnerEditor : PixelComponentEditor
    {
        protected override void CollectProblems(List<string> problems)
        {
            if (Reference<Material>("grassMaterial") == null)
                problems.Add("Grass Material is empty, so no grass is drawn.");
        }
    }
}
