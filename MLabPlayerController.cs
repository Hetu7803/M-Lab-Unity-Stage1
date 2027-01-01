using System.Collections;
using UnityEngine;

namespace MLab
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MLabPlayerController : MonoBehaviour
    {
        private CharacterController _characterController;
        private Camera _camera;
        private MLabGameManager _game;
        private MLabSettings _settings;
        private float _pitch;
        private Vector2 _movement;
        private Vector3 _gyroBias;
        private bool _gyroEnabled;
        private bool _isCalibrating;
        private bool _aimDownSights;
        private float _baseFieldOfView = 72f;

        public Camera ViewCamera => _camera;
        public bool GyroSupported => SystemInfo.supportsGyroscope;
        public bool GyroEnabled => _gyroEnabled;
        public bool IsCalibrating => _isCalibrating;

        public void Configure(CharacterController controller, Camera playerCamera)
        {
            _characterController = controller;
            _camera = playerCamera;
        }

        public void Initialize(MLabGameManager game, MLabSettings settings)
        {
            _game = game;
            _settings = settings;
            _baseFieldOfView = _camera.fieldOfView;
            _gyroBias = new Vector3(
                settings.gyroBiasX,
                settings.gyroBiasY,
                settings.gyroBiasZ
            );
            SetGyroEnabled(settings.gyroEnabled);
        }

        private void Update()
        {
            if (_isCalibrating)
            {
                return;
            }

            if (_game == null || _game.IsPaused || _game.IsFinished)
            {
                return;
            }

            Move();
            if (_gyroEnabled && GyroSupported)
            {
                ApplyGyroRotation();
            }
        }

        public void SetMovement(Vector2 movement)
        {
            _movement = Vector2.ClampMagnitude(movement, 1f);
        }

        public void ApplyTouchLook(Vector2 screenDelta)
        {
            if (_game == null || _game.IsPaused || _game.IsFinished)
            {
                return;
            }

            var sensitivity = _settings.cameraSensitivity;
            if (_aimDownSights)
            {
                sensitivity *= _settings.adsSensitivity;
            }

            var degreesPerPixel = 180f / Mathf.Max(1, Screen.height);
            var yawSign = _settings.invertTouchX ? -1f : 1f;
            var pitchSign = _settings.invertTouchY ? -1f : 1f;
            ApplyLook(
                screenDelta.x * degreesPerPixel * sensitivity * yawSign,
                -screenDelta.y * degreesPerPixel * sensitivity * pitchSign
            );
        }

        public void ApplyRecoil(float verticalKick, float horizontalKick)
        {
            if (_game == null || _game.IsPaused)
            {
                return;
            }

            ApplyLook(horizontalKick, -verticalKick);
        }

        public void SetGyroEnabled(bool enabled)
        {
            _gyroEnabled = enabled && GyroSupported;
            _settings.gyroEnabled = _gyroEnabled;
            Input.gyro.updateInterval = 1f / 120f;
            Input.gyro.enabled = _gyroEnabled;
        }

        public void SetAimDownSights(bool enabled)
        {
            _aimDownSights = enabled;
        }

        public void ApplyScopeMagnification(float magnification)
        {
            if (_camera == null)
            {
                return;
            }

            var baseFovRadians = _baseFieldOfView * Mathf.Deg2Rad;
            var zoomedFovRadians = 2f
                * Mathf.Atan(Mathf.Tan(baseFovRadians / 2f) / magnification);
            _camera.fieldOfView = _aimDownSights
                ? zoomedFovRadians * Mathf.Rad2Deg
                : _baseFieldOfView;
        }

        public IEnumerator CalibrateGyroscope(System.Action<string> finished)
        {
            if (!GyroSupported)
            {
                finished?.Invoke("This device does not report a gyroscope.");
                yield break;
            }

            SetGyroEnabled(true);
            _settings.gyroEnabled = true;
            _isCalibrating = true;
            finished?.Invoke("Keep the phone still… calibrating for 2 seconds");

            var samples = 0;
            var sum = Vector3.zero;
            var elapsed = 0f;
            while (elapsed < 2f)
            {
                if (Input.gyro.enabled)
                {
                    sum += Input.gyro.rotationRateUnbiased;
                    samples++;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (samples > 0)
            {
                _gyroBias = sum / samples;
                _settings.gyroBiasX = _gyroBias.x;
                _settings.gyroBiasY = _gyroBias.y;
                _settings.gyroBiasZ = _gyroBias.z;
                _settings.gyroCalibrated = true;
            }

            _isCalibrating = false;
            finished?.Invoke(
                samples > 0
                    ? "Gyro calibrated and saved"
                    : "No gyroscope samples received; try again"
            );
        }

        private void ApplyGyroRotation()
        {
            var rate = Input.gyro.rotationRateUnbiased - _gyroBias;
            var sensitivity = _settings.gyroSensitivity;
            if (_aimDownSights)
            {
                sensitivity *= _settings.adsSensitivity;
            }

            var yawSign = _settings.invertGyroX ? -1f : 1f;
            var pitchSign = _settings.invertGyroY ? -1f : 1f;
            ApplyLook(
                rate.y
                    * Mathf.Rad2Deg
                    * sensitivity
                    * yawSign
                    * Time.unscaledDeltaTime,
                -rate.x
                    * Mathf.Rad2Deg
                    * sensitivity
                    * pitchSign
                    * Time.unscaledDeltaTime
            );
        }

        private void Move()
        {
            var direction = transform.right * _movement.x
                + transform.forward * _movement.y;
            _characterController.SimpleMove(direction * 4.2f);
        }

        private void ApplyLook(float yawDegrees, float pitchDegrees)
        {
            transform.Rotate(0f, yawDegrees, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch + pitchDegrees, -78f, 78f);
            _camera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
