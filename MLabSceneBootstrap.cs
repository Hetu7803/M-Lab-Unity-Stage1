using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace MLab
{
    public sealed class MLabSceneBootstrap : MonoBehaviour
    {
        private readonly Dictionary<int, Material> _materials =
            new Dictionary<int, Material>();

        private MLabGameManager _game;
        private MLabPlayerController _player;
        private MLabWeaponController _weapon;
        private MLabHud _hud;
        private MLabProfile _profile;
        private string _profileLoadError;

        private void Awake()
        {
            Application.targetFrameRate = 120;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;
            QualitySettings.shadowDistance = 28f;
            QualitySettings.SetQualityLevel(1, true);
            Input.gyro.updateInterval = 1f / 120f;

            _profile = MLabProfileStore.Load(out _profileLoadError);
            BuildArena();
            CreateEventSystem();
            CreatePlayer();
            CreateGameSystems();

            _hud.Initialize(_game, _player, _weapon, _profile, _profileLoadError);
            _player.Initialize(_game, _profile.settings);
            _weapon.Initialize(_game, _player, _hud);
            _game.Initialize(_profile, _player, _weapon, _hud);
            _game.StartSession(MLabDrill.Flick);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _game != null)
            {
                _game.SaveProfile();
                _weapon.StopFiring();
            }
        }

        private void OnApplicationQuit()
        {
            if (_game != null)
            {
                _game.SaveProfile();
            }
        }

        private void BuildArena()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.39f, 0.46f, 0.44f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.34f, 0.42f, 0.40f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 100f;

            var ground = CreateBlock(
                "Range floor",
                new Vector3(0f, -0.25f, 13f),
                new Vector3(46f, 0.5f, 62f),
                new Color(0.19f, 0.25f, 0.22f),
                0.15f
            );
            ground.isStatic = true;
            CreateBlock(
                "Range backstop",
                new Vector3(0f, 3f, 34f),
                new Vector3(46f, 6f, 0.7f),
                new Color(0.17f, 0.23f, 0.22f),
                0.4f
            ).isStatic = true;
            CreateBlock(
                "West boundary",
                new Vector3(-23f, 3f, 13f),
                new Vector3(0.6f, 6f, 43f),
                new Color(0.13f, 0.19f, 0.18f),
                0.3f
            ).isStatic = true;
            CreateBlock(
                "East boundary",
                new Vector3(23f, 3f, 13f),
                new Vector3(0.6f, 6f, 43f),
                new Color(0.13f, 0.19f, 0.18f),
                0.3f
            ).isStatic = true;

            CreateBlock(
                "North target wall",
                new Vector3(0f, 2.5f, 20f),
                new Vector3(28f, 5f, 0.5f),
                new Color(0.29f, 0.35f, 0.31f),
                0.1f
            ).isStatic = true;
            CreateBlock(
                "Center container",
                new Vector3(-8f, 1.25f, 8f),
                new Vector3(4f, 2.5f, 3f),
                new Color(0.30f, 0.37f, 0.32f),
                0.2f
            ).isStatic = true;
            CreateBlock(
                "East container",
                new Vector3(9f, 1.35f, 13f),
                new Vector3(4f, 2.7f, 3.5f),
                new Color(0.37f, 0.32f, 0.25f),
                0.2f
            ).isStatic = true;
            CreateBlock(
                "Low cover west",
                new Vector3(-4f, 0.75f, 5.5f),
                new Vector3(3.4f, 1.5f, 0.55f),
                new Color(0.25f, 0.32f, 0.28f),
                0.1f
            ).isStatic = true;
            CreateBlock(
                "Low cover east",
                new Vector3(4.6f, 0.7f, 8.2f),
                new Vector3(3.4f, 1.4f, 0.55f),
                new Color(0.25f, 0.32f, 0.28f),
                0.1f
            ).isStatic = true;

            for (var index = -3; index <= 3; index++)
            {
                CreateBlock(
                    $"Target lane marker {index + 4}",
                    new Vector3(index * 3.8f, 0.035f, 17f),
                    new Vector3(0.065f, 0.035f, 7f),
                    new Color(0.69f, 0.79f, 0.42f),
                    0f
                ).isStatic = true;
            }

            var sunObject = new GameObject("Range lighting");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.89f, 0.70f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(48f, -31f, 0f);
            sunObject.isStatic = true;
        }

        private GameObject CreateBlock(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Color color,
            float metallic
        )
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = objectName;
            block.transform.SetParent(transform, false);
            block.transform.SetPositionAndRotation(position, Quaternion.identity);
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial =
                GetMaterial(color, metallic);
            return block;
        }

        private Material GetMaterial(Color color, float metallic)
        {
            var key = color.GetHashCode();
            if (_materials.TryGetValue(key, out var material))
            {
                return material;
            }

            material = MLabMaterialFactory.Create(color, metallic);
            _materials.Add(key, material);
            return material;
        }

        private static void CreateEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystem = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(StandaloneInputModule)
            );
            DontDestroyOnLoad(eventSystem);
        }

        private void CreatePlayer()
        {
            var playerObject = new GameObject("Player");
            playerObject.transform.SetPositionAndRotation(
                new Vector3(0f, 0.15f, -11f),
                Quaternion.identity
            );
            var controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.34f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 45f;

            var cameraObject = new GameObject("First Person Camera");
            cameraObject.transform.SetParent(playerObject.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.48f, 0.05f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 90f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.backgroundColor = new Color(0.31f, 0.39f, 0.40f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.AddComponent<AudioListener>();

            _player = playerObject.AddComponent<MLabPlayerController>();
            _player.Configure(controller, camera);
        }

        private void CreateGameSystems()
        {
            _game = gameObject.AddComponent<MLabGameManager>();
            _weapon = gameObject.AddComponent<MLabWeaponController>();
            _hud = gameObject.AddComponent<MLabHud>();
        }
    }
}
