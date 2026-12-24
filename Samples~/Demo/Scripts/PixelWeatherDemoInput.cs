using PixelPipeline.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelPipeline.Demo
{
    /// <summary>Keyboard controls of the demo scene, and the panel in the corner that lists them.</summary>
    public sealed class PixelWeatherDemoInput : MonoBehaviour
    {
        [SerializeField] private PixelEnvironmentController environmentController;

        private const float RowHeight = 24f;

        private GUIStyle _keyStyle;
        private GUIStyle _labelStyle;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || environmentController == null)
                return;

            if (keyboard.digit1Key.wasPressedThisFrame)
                environmentController.SetWeather(PixelWeatherState.Sunny);
            else if (keyboard.digit2Key.wasPressedThisFrame)
                environmentController.SetWeather(PixelWeatherState.Cloudy);
            else if (keyboard.digit3Key.wasPressedThisFrame)
                environmentController.SetWeather(PixelWeatherState.Rain);

            if (keyboard.tKey.wasPressedThisFrame)
                environmentController.TimePassing = !environmentController.TimePassing;
        }

        private void OnGUI()
        {
            if (environmentController == null || Event.current.type != EventType.Repaint)
                return;

            _keyStyle ??= CreateStyle(TextAnchor.MiddleCenter, FontStyle.Bold);
            _labelStyle ??= CreateStyle(TextAnchor.MiddleLeft, FontStyle.Normal);

            // Laid out for a 720 pixel high screen and scaled with the real one.
            float scale = Screen.height / 720f;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            const int Rows = 6;
            const float PanelHeight = Rows * RowHeight + 16f;
            var panel = new Rect(16f, 720f - 16f - PanelHeight, 184f, PanelHeight);
            DrawBox(panel, new Color(0.05f, 0.08f, 0.1f, 0.7f));

            float y = panel.y + 8f;
            DrawRow(panel.x, ref y, "1", "Sunny");
            DrawRow(panel.x, ref y, "2", "Cloudy");
            DrawRow(panel.x, ref y, "3", "Rain");
            DrawRow(panel.x, ref y, "T", environmentController.TimePassing ? "Pause time" : "Resume time");
            DrawRow(panel.x, ref y, "Right drag", "Orbit");
            DrawRow(panel.x, ref y, "Wheel", "Zoom");

            GUI.matrix = previousMatrix;
        }

        private void DrawRow(float x, ref float y, string key, string label)
        {
            var keyRect = new Rect(x + 8f, y + 2f, 76f, RowHeight - 4f);
            DrawBox(keyRect, new Color(1f, 1f, 1f, 0.16f));
            GUI.Label(keyRect, key, _keyStyle);
            GUI.Label(new Rect(keyRect.xMax + 10f, y, 90f, RowHeight), label, _labelStyle);
            y += RowHeight;
        }

        private static void DrawBox(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 4f);
        }

        private static GUIStyle CreateStyle(TextAnchor alignment, FontStyle fontStyle)
        {
            return new GUIStyle(GUI.skin.label)
            {
                alignment = alignment,
                fontStyle = fontStyle,
                fontSize = 13,
                padding = new RectOffset(),
                normal = { textColor = Color.white }
            };
        }
    }
}
