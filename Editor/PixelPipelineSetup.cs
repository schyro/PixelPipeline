using System;
using System.Collections.Generic;
using System.Linq;
using PixelPipeline.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PixelPipeline.Editor
{
    /// <summary>
    /// Everything a project needs before the pipeline works, as a list of checks that can each be
    /// fixed on its own. It covers every pipeline asset the project uses, on any quality level, so
    /// switching quality or making a build does not turn the pixel look off.
    /// </summary>
    public static class PixelPipelineSetup
    {
        /// <summary>One thing the project needs, whether it is in place, and how to put it there.</summary>
        public sealed class Check
        {
            public string Title { get; internal set; }
            /// <summary>What is wrong and what it causes. Null when the check passes.</summary>
            public string Problem { get; internal set; }
            /// <summary>Null when only the user can fix it.</summary>
            public Action Fix { get; internal set; }
            public bool Passed => Problem == null;
        }

        private const string ScreenSpaceShadowsTypeName =
            "UnityEngine.Rendering.Universal.ScreenSpaceShadows, Unity.RenderPipelines.Universal.Runtime";
        private const string UrpScreenSpaceShadowsShader = "Hidden/Universal Render Pipeline/ScreenSpaceShadows";

        // At 1024 over a typical shadow distance one shadow texel spans about four internal pixels,
        // too coarse for the filtered edge to be snapped into a clean pixel line.
        private const int MinimumShadowResolution = 2048;

        private static readonly (string Property, string Shader)[] FeatureShaders =
        {
            ("downsampleShader", "Hidden/PixelPipeline/PointDownsample"),
            ("outlineShader", "Hidden/PixelPipeline/Outline"),
            ("compositeShader", "Hidden/PixelPipeline/Composite"),
            ("cloudShadowsShader", "Hidden/PixelPipeline/CloudShadows"),
            ("upscaleShader", "Hidden/PixelPipeline/SharpUpscale"),
            ("screenSpaceShadowsShader", "Hidden/PixelPipeline/ScreenSpaceShadows"),
            ("godRaysShader", "Hidden/PixelPipeline/GodRays"),
            ("deferredLightingShader", "Hidden/PixelPipeline/DeferredLighting")
        };

        // A pipeline asset in use and the renderer of it that draws, or should draw, the pixel look.
        private readonly struct Target
        {
            public readonly UniversalRenderPipelineAsset Pipeline;
            public readonly UniversalRendererData Renderer;
            public readonly PixelRendererFeature Feature;

            public Target(UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer)
            {
                Pipeline = pipeline;
                Renderer = renderer;
                Feature = FindFeature(renderer);
            }
        }

        [MenuItem("Tools/Pixel Pipeline/Set Up Project", priority = 1)]
        public static void SetUpFromMenu()
        {
            FixAll();
            PixelPipelineSettingsWindow.OpenSetup();
        }

        /// <summary>Fixes every failed check that can be fixed, as one undo step, and logs what it did.</summary>
        public static void FixAll()
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set Up Pixel Pipeline");

            var attempted = new HashSet<string>();
            var fixedTitles = new List<string>();
            // Evaluated again after each fix, since one can be what the next one needs.
            while (Evaluate().FirstOrDefault(check => !check.Passed && check.Fix != null && attempted.Add(check.Title)) is { } next)
            {
                next.Fix();
                fixedTitles.Add(next.Title);
            }

            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();

            List<Check> open = Evaluate().Where(check => !check.Passed).ToList();
            string done = fixedTitles.Count > 0 ? "Set up: " + string.Join(", ", fixedTitles) + "." : "Nothing needed fixing.";
            if (open.Count == 0)
                Debug.Log($"[PixelPipeline] {done} The project is ready.");
            else
                Debug.LogWarning($"[PixelPipeline] {done} Still open: " + string.Join(" ", open.Select(check => check.Problem)));
        }

        public static List<Check> Evaluate()
        {
            var checks = new List<Check>();
            List<UniversalRenderPipelineAsset> pipelines = FindPipelines();
            checks.Add(new Check
            {
                Title = "Universal Render Pipeline",
                Problem = pipelines.Count > 0
                    ? null
                    : "No Universal Render Pipeline asset is in use. Create one with Assets > Create > Rendering > " +
                      "URP Asset (with Universal Renderer) and assign it under Project Settings > Graphics."
            });
            if (pipelines.Count == 0)
                return checks;

            var targets = new List<Target>();
            var unsupported = new List<string>();
            foreach (UniversalRenderPipelineAsset pipeline in pipelines)
            {
                UniversalRendererData renderer = FindRenderer(pipeline);
                if (renderer != null)
                    targets.Add(new Target(pipeline, renderer));
                else
                    unsupported.Add(pipeline.name);
            }

            if (unsupported.Count > 0)
            {
                checks.Add(new Check
                {
                    Title = "Universal Renderer",
                    Problem = $"The default renderer of {Join(unsupported)} is not a Universal Renderer. The 2D renderer is not supported."
                });
            }

            Add(checks, targets, "Pixel Renderer Feature",
                target => target.Feature != null,
                names => $"{names} has no Pixel Renderer Feature, so nothing is pixelated.",
                target => target.Renderer.name,
                target => AddFeature(target.Renderer, typeof(PixelRendererFeature), "PixelRendererFeature"));

            List<Target> ready = targets.Where(target => target.Feature != null).ToList();
            Add(checks, ready, "Settings asset",
                target => GetSettings(target.Feature) != null,
                names => $"The feature on {names} has no settings asset, which switches the whole pipeline off.",
                target => target.Renderer.name,
                target => AssignSettings(target.Feature, FindOrCreateSettings()));

            Add(checks, ready, "Shaders for builds",
                target => HasShaders(target.Feature),
                names => $"The feature on {names} is missing shader references. The editor finds the shaders by name, but a build would leave them out.",
                target => target.Renderer.name,
                target => AssignShaders(target.Feature));

            Add(checks, ready, "Screen Space Shadows",
                target => HasActiveScreenSpaceShadows(target.Renderer),
                names => $"{names} has no active Screen Space Shadows feature, so a build drops the shader variants that hard shadow edges need.",
                target => target.Renderer.name,
                target => EnsureScreenSpaceShadows(target.Renderer));

            Add(checks, targets, "Rendering Path",
                target => target.Renderer.usesDeferredLighting,
                names => $"{names} uses a forward rendering path, where lit materials keep smooth lighting instead of light bands.",
                target => target.Renderer.name,
                target =>
                {
                    Undo.RecordObject(target.Renderer, "Use Deferred+");
                    target.Renderer.renderingMode = RenderingMode.DeferredPlus;
                    EditorUtility.SetDirty(target.Renderer);
                });

            Add(checks, targets, "Opaque Texture",
                target => target.Pipeline.supportsCameraOpaqueTexture && target.Pipeline.opaqueDownsampling == Downsampling.None,
                names => $"Water needs the Opaque Texture of {names}, on and at full size, to show what lies below its surface.",
                target => target.Pipeline.name,
                target => EnableOpaqueTexture(target.Pipeline));

            Add(checks, targets, "Shadow Resolution",
                target => target.Pipeline.mainLightShadowmapResolution >= MinimumShadowResolution,
                names => $"The main light shadow map of {names} is smaller than {MinimumShadowResolution}, which makes pixel shadow edges ragged.",
                target => target.Pipeline.name,
                target =>
                {
                    Undo.RecordObject(target.Pipeline, "Raise Shadow Resolution");
                    target.Pipeline.mainLightShadowmapResolution = MinimumShadowResolution;
                    EditorUtility.SetDirty(target.Pipeline);
                });

            List<PixelPipelineSettings> profiles = ready
                .Select(target => GetSettings(target.Feature))
                .Where(settings => settings != null)
                .Distinct()
                .ToList();
            List<PixelPipelineSettings> incomplete = profiles.Where(settings => settings.IsMissingEffectAssets).ToList();
            checks.Add(new Check
            {
                Title = "Effect assets",
                Problem = incomplete.Count == 0
                    ? null
                    : $"{Join(incomplete.Select(settings => settings.name))} is missing the cloud noise or a rain or wind streak material, and those effects stay invisible without them.",
                Fix = () =>
                {
                    foreach (PixelPipelineSettings settings in incomplete)
                    {
                        Undo.RecordObject(settings, "Assign Effect Assets");
                        settings.AssignMissingEffectAssets();
                        EditorUtility.SetDirty(settings);
                    }
                }
            });

            return checks;
        }

        /// <summary>
        /// The part a player cannot do without, on every renderer in the project that carries the
        /// feature: shader references and the feature that keeps the shadow variants. Returns what
        /// it changed.
        /// </summary>
        internal static int PrepareForBuild()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(UniversalRendererData)))
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                PixelRendererFeature feature = FindFeature(renderer);
                if (feature == null)
                    continue;

                if (GetSettings(feature) == null)
                {
                    Debug.LogWarning(
                        $"[PixelPipeline] The Pixel Renderer Feature on {renderer.name} has no settings asset, so this " +
                        "build shows no pixel look with that renderer.",
                        renderer);
                }

                if (HasShaders(feature) && HasActiveScreenSpaceShadows(renderer))
                    continue;

                AssignShaders(feature);
                EnsureScreenSpaceShadows(renderer);
                changed++;
            }

            if (changed > 0)
                AssetDatabase.SaveAssets();
            return changed;
        }

        private static void Add(
            List<Check> checks,
            List<Target> targets,
            string title,
            Func<Target, bool> passes,
            Func<string, string> describe,
            Func<Target, string> name,
            Action<Target> fix)
        {
            // Pipeline assets can share a renderer, which then needs fixing once.
            List<Target> failing = targets.Where(target => !passes(target)).ToList();
            checks.Add(new Check
            {
                Title = title,
                Problem = failing.Count > 0 ? describe(Join(failing.Select(name).Distinct())) : null,
                Fix = () =>
                {
                    foreach (Target target in failing)
                    {
                        if (!passes(new Target(target.Pipeline, target.Renderer)))
                            fix(target);
                    }
                }
            });
        }

        private static string Join(IEnumerable<string> names)
        {
            return string.Join(", ", names);
        }

        // The default pipeline and the one of every quality level.
        private static List<UniversalRenderPipelineAsset> FindPipelines()
        {
            var pipelines = new List<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset main)
                pipelines.Add(main);

            for (int level = 0; level < QualitySettings.count; level++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(level) is UniversalRenderPipelineAsset asset && !pipelines.Contains(asset))
                    pipelines.Add(asset);
            }

            return pipelines;
        }

        // A renderer that already has the feature, whichever it is, or else the default one.
        private static UniversalRendererData FindRenderer(UniversalRenderPipelineAsset pipeline)
        {
            UniversalRendererData[] renderers = pipeline.rendererDataList.ToArray().OfType<UniversalRendererData>().ToArray();
            UniversalRendererData existing = renderers.FirstOrDefault(renderer => FindFeature(renderer) != null);
            if (existing != null)
                return existing;

            int index = new SerializedObject(pipeline).FindProperty("m_DefaultRendererIndex").intValue;
            return index >= 0 && index < pipeline.rendererDataList.Length
                ? pipeline.rendererDataList[index] as UniversalRendererData
                : null;
        }

        private static PixelRendererFeature FindFeature(ScriptableRendererData renderer)
        {
            return renderer != null ? renderer.rendererFeatures.OfType<PixelRendererFeature>().FirstOrDefault() : null;
        }

        private static PixelPipelineSettings GetSettings(PixelRendererFeature feature)
        {
            return feature.Settings;
        }

        private static void AssignSettings(PixelRendererFeature feature, PixelPipelineSettings settings)
        {
            SerializedObject serializedFeature = new(feature);
            serializedFeature.FindProperty("settings").objectReferenceValue = settings;
            serializedFeature.ApplyModifiedProperties();
        }

        private static PixelPipelineSettings FindOrCreateSettings()
        {
            PixelPipelineSettings existing = PixelPipelineSettingsWindow.FindDefaultSettings();
            if (existing != null)
                return existing;

            string folder = AssetDatabase.IsValidFolder("Assets/Settings") ? "Assets/Settings" : "Assets";
            var settings = ScriptableObject.CreateInstance<PixelPipelineSettings>();
            settings.AssignMissingEffectAssets();
            AssetDatabase.CreateAsset(settings, AssetDatabase.GenerateUniqueAssetPath(folder + "/PixelPipelineSettings.asset"));
            return settings;
        }

        private static bool HasShaders(PixelRendererFeature feature)
        {
            SerializedObject serializedFeature = new(feature);
            return FeatureShaders.All(entry => serializedFeature.FindProperty(entry.Property).objectReferenceValue != null);
        }

        private static void AssignShaders(PixelRendererFeature feature)
        {
            SerializedObject serializedFeature = new(feature);
            foreach ((string propertyName, string shaderName) in FeatureShaders)
            {
                SerializedProperty property = serializedFeature.FindProperty(propertyName);
                if (property.objectReferenceValue != null)
                    continue;

                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                    throw new InvalidOperationException($"Shader '{shaderName}' was not found.");

                property.objectReferenceValue = shader;
            }

            serializedFeature.ApplyModifiedProperties();
        }

        private static void EnableOpaqueTexture(UniversalRenderPipelineAsset pipeline)
        {
            SerializedObject serializedPipeline = new(pipeline);
            serializedPipeline.FindProperty("m_RequireOpaqueTexture").boolValue = true;
            serializedPipeline.FindProperty("m_OpaqueDownsampling").intValue = (int)Downsampling.None;
            serializedPipeline.ApplyModifiedProperties();
        }

        // The pixel shadow pass writes URP's screen-space shadow texture, which Lit reads through its
        // _MAIN_LIGHT_SHADOWS_SCREEN variant. URP strips that variant from a build unless an active
        // Screen Space Shadows feature is on the renderer, so the feature has to be there even though
        // the pixel pass replaces its result.
        private static ScriptableRendererFeature FindScreenSpaceShadows(ScriptableRendererData renderer)
        {
            Type type = Type.GetType(ScreenSpaceShadowsTypeName);
            return renderer.rendererFeatures.FirstOrDefault(feature => feature != null && feature.GetType() == type);
        }

        private static bool HasActiveScreenSpaceShadows(ScriptableRendererData renderer)
        {
            ScriptableRendererFeature feature = FindScreenSpaceShadows(renderer);
            return feature != null && feature.isActive;
        }

        private static void EnsureScreenSpaceShadows(ScriptableRendererData renderer)
        {
            ScriptableRendererFeature existing = FindScreenSpaceShadows(renderer);
            if (existing != null)
            {
                Undo.RecordObject(existing, "Enable Screen Space Shadows");
                existing.SetActive(true);
                EditorUtility.SetDirty(existing);
                return;
            }

            Type type = Type.GetType(ScreenSpaceShadowsTypeName);
            if (type == null)
            {
                Debug.LogWarning("[PixelPipeline] URP's Screen Space Shadows feature type was not found; add it to the renderer by hand.");
                return;
            }

            ScriptableRendererFeature feature = AddFeature(renderer, type, "ScreenSpaceShadows");

            // Without the reference a player cannot find URP's hidden shader and the feature logs an
            // error every frame, even though its output is never used.
            SerializedObject serializedShadows = new(feature);
            SerializedProperty shader = serializedShadows.FindProperty("m_Shader");
            if (shader != null)
            {
                shader.objectReferenceValue = Shader.Find(UrpScreenSpaceShadowsShader);
                serializedShadows.ApplyModifiedProperties();
            }
        }

        [InitializeOnLoadMethod]
        private static void WatchUndo()
        {
            Undo.undoRedoPerformed -= RestoreRedoneFeatures;
            Undo.undoRedoPerformed += RestoreRedoneFeatures;
        }

        // Undoing an added feature takes it out of the renderer's file, and redo brings the object
        // back without putting it into the file again, so it would be gone after the next load.
        private static void RestoreRedoneFeatures()
        {
            foreach (UniversalRenderPipelineAsset pipeline in FindPipelines())
            {
                foreach (ScriptableRendererData renderer in pipeline.rendererDataList)
                {
                    if (renderer == null || !EditorUtility.IsPersistent(renderer))
                        continue;

                    for (int index = 0; index < renderer.rendererFeatures.Count; index++)
                    {
                        ScriptableRendererFeature feature = renderer.rendererFeatures[index];
                        if (feature == null || EditorUtility.IsPersistent(feature))
                            continue;

                        AssetDatabase.AddObjectToAsset(feature, renderer);
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);
                        SerializedObject serializedRenderer = new(renderer);
                        SerializedProperty featureMap = serializedRenderer.FindProperty("m_RendererFeatureMap");
                        if (index < featureMap.arraySize)
                            featureMap.GetArrayElementAtIndex(index).longValue = localId;
                        serializedRenderer.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(renderer);
                    }
                }
            }
        }

        // The same bookkeeping URP's renderer inspector does when a feature is added by hand.
        private static ScriptableRendererFeature AddFeature(ScriptableRendererData renderer, Type type, string name)
        {
            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            feature.name = name;
            Undo.RegisterCreatedObjectUndo(feature, "Add Renderer Feature");
            AssetDatabase.AddObjectToAsset(feature, renderer);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            SerializedObject serializedRenderer = new(renderer);
            SerializedProperty features = serializedRenderer.FindProperty("m_RendererFeatures");
            SerializedProperty featureMap = serializedRenderer.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            featureMap.arraySize++;
            featureMap.GetArrayElementAtIndex(featureMap.arraySize - 1).longValue = localId;
            serializedRenderer.ApplyModifiedProperties();
            EditorUtility.SetDirty(renderer);
            return feature;
        }
    }
}
