using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelPipeline.Runtime
{
    [DisallowMultipleComponent]
    public sealed class PixelPerfectIsometricCamera : MonoBehaviour
    {
        [SerializeField] private PixelPipelineSettings settings;
        [SerializeField] private Camera controlledCamera;
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 fixedRotation = new(20f, 45f, 0f);
        [SerializeField, Min(0f)] private float followSharpness = 12f;

        [Header("Optional Input")]
        [SerializeField] private bool enableOrbit = true;
        [SerializeField, Min(0f)] private float orbitSensitivity = 3f;
        [SerializeField, Range(1f, 89f)] private float minimumPitch = 10f;
        [SerializeField, Range(1f, 89f)] private float maximumPitch = 60f;
        [SerializeField] private bool enableZoom = true;
        [SerializeField, Min(0f)] private float zoomSpeed = 2f;
        [SerializeField, Min(0.01f)] private float minimumZoom = 3f;
        [SerializeField, Min(0.01f)] private float maximumZoom = 15f;

        private static readonly Dictionary<Camera, Vector2> SnapRemainders = new();

        // Where the rig would be without a pixel grid, and where the grid last put it.
        private Vector3 _smoothPosition;
        private Vector3 _snappedPosition;
        private float _pitch;
        private float _yaw;
        private InputAction _orbitButtonAction;
        private InputAction _lookDeltaAction;
        private InputAction _zoomAction;

#if UNITY_EDITOR
        // Only a camera the rig carries: it moves itself, so one elsewhere would not follow.
        private void Reset()
        {
            settings = PixelEditorDefaults.FindSettings();
            controlledCamera = GetComponentInChildren<Camera>();
        }
#endif

        private void OnEnable()
        {
            _orbitButtonAction ??= new InputAction(
                "Pixel Camera Orbit",
                InputActionType.Button,
                "<Mouse>/rightButton");
            _lookDeltaAction ??= new InputAction(
                "Pixel Camera Look",
                InputActionType.Value,
                "<Pointer>/delta");
            _zoomAction ??= new InputAction(
                "Pixel Camera Zoom",
                InputActionType.Value,
                "<Mouse>/scroll/y");

            _orbitButtonAction.Enable();
            _lookDeltaAction.Enable();
            _zoomAction.Enable();
        }

        private void Awake()
        {
            ResolveCamera();
            _pitch = fixedRotation.x;
            _yaw = fixedRotation.y;
            _smoothPosition = followTarget != null ? followTarget.position : transform.position;
            _snappedPosition = transform.position;

            if (controlledCamera != null && !controlledCamera.orthographic)
            {
                Debug.LogWarning("[PixelPipeline] Pixel-perfect camera requires Orthographic projection; enabling it now.", this);
                controlledCamera.orthographic = true;
            }
        }

        private void LateUpdate()
        {
            ResolveCamera();
            if (controlledCamera == null || settings == null)
                return;

            HandleInput();
            FollowTarget();
            transform.rotation = Quaternion.Euler(_pitch, _yaw, fixedRotation.z);
            transform.position = _smoothPosition;
            SnapToPixelGrid();
            _snappedPosition = transform.position;
        }

        private void FollowTarget()
        {
            if (followTarget != null)
            {
                float remaining = Mathf.Exp(-followSharpness * Time.unscaledDeltaTime);
                _smoothPosition = followTarget.position + (_smoothPosition - followTarget.position) * remaining;
                return;
            }

            // Nothing to follow: whatever moved the rig since the last frame moves the camera.
            _smoothPosition += transform.position - _snappedPosition;
        }

        /// <summary>
        /// Moves the rig so its camera sits on a grid of whole internal pixels that is fixed to the
        /// world, and keeps what that took away for the upscale to put back. Still scenery then
        /// covers the same pixels in every frame while the picture glides instead of stepping.
        /// </summary>
        private void SnapToPixelGrid()
        {
            Transform view = controlledCamera.transform;
            Vector2 viewSize = new Vector2(controlledCamera.aspect, 1f) * (controlledCamera.orthographicSize * 2f);
            Vector2 pixelSize = viewSize / settings.GetInternalResolution(controlledCamera.aspect);

            // How far along the screen's axes the camera is from the world's origin, in pixels.
            Vector2 offGrid = new(
                PixelsPastGrid(Vector3.Dot(view.position, view.right), pixelSize.x),
                PixelsPastGrid(Vector3.Dot(view.position, view.up), pixelSize.y));

            transform.position -= view.right * (offGrid.x * pixelSize.x) + view.up * (offGrid.y * pixelSize.y);
            SnapRemainders[controlledCamera] = offGrid * pixelSize / viewSize;
        }

        // The signed distance to the nearest grid line, at most half a pixel.
        private static float PixelsPastGrid(float distance, float pixelSize)
        {
            float pixels = distance / pixelSize;
            return pixels - Mathf.Round(pixels);
        }

        private void OnDisable()
        {
            _orbitButtonAction?.Disable();
            _lookDeltaAction?.Disable();
            _zoomAction?.Disable();

            if (controlledCamera != null)
                SnapRemainders.Remove(controlledCamera);
        }

        private void OnDestroy()
        {
            _orbitButtonAction?.Dispose();
            _lookDeltaAction?.Dispose();
            _zoomAction?.Dispose();
        }

        private void HandleInput()
        {
            if (enableOrbit && _orbitButtonAction.IsPressed())
            {
                Vector2 delta = _lookDeltaAction.ReadValue<Vector2>();
                _yaw += delta.x * orbitSensitivity * 0.02f;
                _pitch = Mathf.Clamp(
                    _pitch - delta.y * orbitSensitivity * 0.02f,
                    minimumPitch,
                    maximumPitch);
            }

            if (!enableZoom)
                return;

            // The Input System already scales one wheel notch to 1 on every platform.
            float scroll = Mathf.Clamp(_zoomAction.ReadValue<float>(), -1f, 1f);
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                float min = Mathf.Min(minimumZoom, maximumZoom);
                float max = Mathf.Max(minimumZoom, maximumZoom);
                controlledCamera.orthographicSize = Mathf.Clamp(
                    controlledCamera.orthographicSize - scroll * zoomSpeed,
                    min,
                    max);
            }
        }

        private void ResolveCamera()
        {
            if (controlledCamera == null)
                controlledCamera = GetComponentInChildren<Camera>();
        }

        /// <summary>What snapping took from this camera's position, as a share of its view.</summary>
        internal static Vector2 GetSnapRemainder(Camera camera)
        {
            return camera != null && SnapRemainders.TryGetValue(camera, out Vector2 remainder)
                ? remainder
                : Vector2.zero;
        }
    }
}
