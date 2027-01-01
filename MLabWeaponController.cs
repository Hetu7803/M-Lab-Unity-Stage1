using UnityEngine;

namespace MLab
{
    public sealed class MLabWeaponController : MonoBehaviour
    {
        private sealed class WeaponDefinition
        {
            public readonly string Name;
            public readonly int MagazineCapacity;
            public readonly int StartingReserve;
            public readonly float RoundsPerMinute;
            public readonly float VerticalRecoil;
            public readonly float HorizontalRecoil;

            public WeaponDefinition(
                string name,
                int magazineCapacity,
                int startingReserve,
                float roundsPerMinute,
                float verticalRecoil,
                float horizontalRecoil
            )
            {
                Name = name;
                MagazineCapacity = magazineCapacity;
                StartingReserve = startingReserve;
                RoundsPerMinute = roundsPerMinute;
                VerticalRecoil = verticalRecoil;
                HorizontalRecoil = horizontalRecoil;
            }
        }

        private sealed class WeaponState
        {
            public int Magazine;
            public int Reserve;
        }

        private readonly WeaponDefinition[] _definitions =
        {
            new WeaponDefinition("AR-7", 30, 120, 650f, 1f, 0.42f),
            new WeaponDefinition("SM-4", 36, 144, 780f, 0.66f, 0.58f),
            new WeaponDefinition("MR-2", 12, 48, 260f, 1.7f, 0.24f)
        };

        private readonly WeaponState[] _states =
        {
            new WeaponState { Magazine = 30, Reserve = 120 },
            new WeaponState { Magazine = 36, Reserve = 144 },
            new WeaponState { Magazine = 12, Reserve = 48 }
        };

        private MLabGameManager _game;
        private MLabPlayerController _player;
        private MLabHud _hud;
        private int _selectedWeapon;
        private bool _triggerHeld;
        private bool _isReloading;
        private float _nextShotTime;
        private float _reloadRemaining;
        private float _recoilRecoveryRemaining;
        private float _verticalRecoilRemaining;
        private float _horizontalRecoilRemaining;
        private Transform _weaponModel;
        private Vector3 _weaponModelRestPosition;
        private float _visibleWeaponKick;
        private AudioSource _audioSource;
        private AudioClip _shotClip;
        private AudioClip _hitClip;
        private GameObject _muzzleFlash;

        public string CurrentWeaponName => _definitions[_selectedWeapon].Name;
        public int MagazineAmmo => _states[_selectedWeapon].Magazine;
        public int ReserveAmmo => _states[_selectedWeapon].Reserve;
        public bool IsReloading => _isReloading;

        public void Initialize(
            MLabGameManager game,
            MLabPlayerController player,
            MLabHud hud
        )
        {
            _game = game;
            _player = player;
            _hud = hud;
            CreateWeaponModel();
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _shotClip = CreateShotClip();
            _hitClip = CreateHitClip();
        }

        private void Update()
        {
            if (_game == null || _game.IsPaused || _game.IsFinished)
            {
                return;
            }

            RecoverRecoil();
            AnimateWeaponModel();
            if (_isReloading)
            {
                UpdateReload();
                return;
            }

            if (_triggerHeld && Time.time >= _nextShotTime)
            {
                FireRound();
            }
        }

        public void BeginFiring()
        {
            if (_game == null || _game.IsPaused || _game.IsFinished || _isReloading)
            {
                return;
            }

            _triggerHeld = true;
            if (Time.time >= _nextShotTime)
            {
                FireRound();
            }
        }

        public void StopFiring()
        {
            _triggerHeld = false;
        }

        public void SelectWeapon(int index)
        {
            if (
                index < 0
                || index >= _definitions.Length
                || index == _selectedWeapon
                || _isReloading
            )
            {
                return;
            }

            _triggerHeld = false;
            _selectedWeapon = index;
            _hud.Refresh();
            _hud.SetStatus($"{CurrentWeaponName} SELECTED  ·  {MagazineAmmo}/{ReserveAmmo}");
        }

        public void SetAimingDownSights(bool aiming)
        {
            _player.SetAimDownSights(aiming);
            _player.ApplyScopeMagnification(
                _game.Profile.settings.scopeMagnification
            );
            if (_weaponModel != null)
            {
                _weaponModel.gameObject.SetActive(!aiming);
            }
            _hud.ShowScopeOverlay(aiming);
        }

        public void StartReload()
        {
            if (_isReloading)
            {
                _hud.SetStatus("RELOADING");
                return;
            }

            var state = _states[_selectedWeapon];
            var definition = _definitions[_selectedWeapon];
            if (state.Magazine == definition.MagazineCapacity)
            {
                _hud.SetStatus("MAGAZINE ALREADY FULL");
                return;
            }
            if (state.Reserve == 0)
            {
                _hud.SetStatus("NO RESERVE AMMUNITION");
                return;
            }

            _triggerHeld = false;
            _isReloading = true;
            _reloadRemaining = 1.25f;
            _hud.SetStatus("RELOADING  ·  WEAPON SWITCH LOCKED");
            _hud.Refresh();
        }

        public void CancelReload()
        {
            if (!_isReloading)
            {
                return;
            }

            _isReloading = false;
            _reloadRemaining = 0f;
            _hud.Refresh();
        }

        private void FireRound()
        {
            var state = _states[_selectedWeapon];
            if (state.Magazine == 0)
            {
                StopFiring();
                _hud.SetStatus("MAGAZINE EMPTY  ·  TAP RELOAD");
                return;
            }

            var definition = _definitions[_selectedWeapon];
            _nextShotTime = Time.time + 60f / definition.RoundsPerMinute;
            state.Magazine--;

            Physics.SyncTransforms();
            var ray = _player.ViewCamera.ViewportPointToRay(
                new Vector3(0.5f, 0.5f, 0f)
            );
            MLabTargetHitbox hitbox = null;
            if (
                Physics.Raycast(ray, out var hit, 85f, Physics.DefaultRaycastLayers)
            )
            {
                hitbox = hit.collider.GetComponentInParent<MLabTargetHitbox>();
            }

            _game.RecordShot(hitbox != null);
            if (hitbox != null)
            {
                hitbox.Hit();
                _audioSource.PlayOneShot(_hitClip, 0.65f);
            }
            var verticalKick = definition.VerticalRecoil
                * Random.Range(0.82f, 1.18f);
            var horizontalKick = Random.Range(
                -definition.HorizontalRecoil,
                definition.HorizontalRecoil
            );
            _player.ApplyRecoil(verticalKick, horizontalKick);
            _verticalRecoilRemaining += verticalKick;
            _horizontalRecoilRemaining += horizontalKick;
            _recoilRecoveryRemaining = 0.24f;
            _visibleWeaponKick = 1f;
            _hud.PlayMuzzleFlash();
            _audioSource.PlayOneShot(_shotClip, 0.75f);
            _hud.Refresh();
        }

        private void UpdateReload()
        {
            _reloadRemaining -= Time.deltaTime;
            if (_reloadRemaining > 0f)
            {
                return;
            }

            var state = _states[_selectedWeapon];
            var capacity = _definitions[_selectedWeapon].MagazineCapacity;
            var roundsToLoad = Mathf.Min(
                capacity - state.Magazine,
                state.Reserve
            );
            state.Magazine += roundsToLoad;
            state.Reserve -= roundsToLoad;
            _isReloading = false;
            _reloadRemaining = 0f;
            _hud.SetStatus("RELOAD COMPLETE");
            _hud.Refresh();
        }

        private void RecoverRecoil()
        {
            if (_recoilRecoveryRemaining <= 0f)
            {
                return;
            }

            var frameDuration = Mathf.Min(
                Time.deltaTime,
                _recoilRecoveryRemaining
            );
            var fraction = frameDuration / _recoilRecoveryRemaining;
            var verticalRecovery = _verticalRecoilRemaining * fraction;
            var horizontalRecovery = _horizontalRecoilRemaining * fraction;
            _verticalRecoilRemaining -= verticalRecovery;
            _horizontalRecoilRemaining -= horizontalRecovery;
            _recoilRecoveryRemaining -= frameDuration;
            _player.ApplyRecoil(-verticalRecovery, -horizontalRecovery);
        }

        private void CreateWeaponModel()
        {
            var model = new GameObject("Original training carbine model");
            model.transform.SetParent(_player.ViewCamera.transform, false);
            _weaponModel = model.transform;
            _weaponModel.localScale = Vector3.one * 0.40f;
            _weaponModelRestPosition = new Vector3(0.38f, -0.36f, 0.95f);
            _weaponModel.localPosition = _weaponModelRestPosition;

            var receiver = CreateModelPart(
                "Carbine receiver",
                new Vector3(0f, 0f, 0.06f),
                new Vector3(0.14f, 0.12f, 0.29f),
                new Color(0.17f, 0.23f, 0.22f)
            );
            receiver.transform.SetParent(_weaponModel, false);
            var barrel = CreateModelPart(
                "Carbine barrel",
                new Vector3(0f, 0.025f, 0.31f),
                new Vector3(0.065f, 0.06f, 0.40f),
                new Color(0.095f, 0.12f, 0.115f)
            );
            barrel.transform.SetParent(_weaponModel, false);
            var stock = CreateModelPart(
                "Carbine stock",
                new Vector3(0f, 0.025f, -0.22f),
                new Vector3(0.105f, 0.095f, 0.22f),
                new Color(0.26f, 0.31f, 0.27f)
            );
            stock.transform.SetParent(_weaponModel, false);
            var grip = CreateModelPart(
                "Carbine grip",
                new Vector3(0f, -0.13f, -0.005f),
                new Vector3(0.09f, 0.20f, 0.105f),
                new Color(0.12f, 0.16f, 0.15f)
            );
            grip.transform.SetParent(_weaponModel, false);
            var sight = CreateModelPart(
                "Training optic",
                new Vector3(0f, 0.095f, 0.09f),
                new Vector3(0.08f, 0.08f, 0.11f),
                new Color(0.76f, 0.94f, 0.41f)
            );
            sight.transform.SetParent(_weaponModel, false);
            var scopeTube = CreateModelPart(
                "Rifle scope tube",
                new Vector3(0f, 0.16f, 0.09f),
                new Vector3(0.085f, 0.085f, 0.34f),
                new Color(0.09f, 0.13f, 0.13f)
            );
            scopeTube.transform.SetParent(_weaponModel, false);
            var scopeLens = CreateModelPart(
                "Scope front lens",
                new Vector3(0f, 0.16f, 0.29f),
                new Vector3(0.14f, 0.14f, 0.035f),
                new Color(0.22f, 0.52f, 0.55f)
            );
            scopeLens.transform.SetParent(_weaponModel, false);
            var magazine = CreateModelPart(
                "Rifle magazine",
                new Vector3(0f, -0.17f, 0.12f),
                new Vector3(0.12f, 0.26f, 0.16f),
                new Color(0.11f, 0.15f, 0.14f)
            );
            magazine.transform.SetParent(_weaponModel, false);

            CreateArm(
                "Left forearm",
                new Vector3(-0.08f, -0.25f, 0.53f),
                new Vector3(-0.18f, -0.10f, 0.02f),
                new Color(0.27f, 0.33f, 0.27f)
            );
            CreateArm(
                "Right forearm",
                new Vector3(0.22f, -0.27f, -0.04f),
                new Vector3(0.10f, -0.08f, 0.18f),
                new Color(0.27f, 0.33f, 0.27f)
            );
            CreateHand("Left glove", new Vector3(-0.06f, -0.17f, 0.48f));
            CreateHand("Right glove", new Vector3(0.19f, -0.19f, 0.02f));

            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Muzzle flash";
            flash.transform.SetParent(_weaponModel, false);
            flash.transform.localPosition = new Vector3(0f, 0.025f, 0.55f);
            flash.transform.localScale = new Vector3(0.16f, 0.16f, 0.32f);
            Destroy(flash.GetComponent<Collider>());
            flash.GetComponent<Renderer>().sharedMaterial =
                MLabMaterialFactory.Create(new Color(1f, 0.68f, 0.12f));
            var flashLight = flash.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.58f, 0.16f);
            flashLight.intensity = 4f;
            flashLight.range = 3f;
            flash.SetActive(false);
            _muzzleFlash = flash;
        }

        private void AnimateWeaponModel()
        {
            if (_weaponModel == null || !_weaponModel.gameObject.activeSelf)
            {
                return;
            }

            _visibleWeaponKick = Mathf.MoveTowards(
                _visibleWeaponKick,
                0f,
                Time.deltaTime * 5f
            );
            _weaponModel.localPosition = _weaponModelRestPosition
                + new Vector3(
                    0f,
                    0.055f * _visibleWeaponKick,
                    -0.065f * _visibleWeaponKick
                );
        }

        private void CreateArm(
            string name,
            Vector3 start,
            Vector3 end,
            Color sleeveColor
        )
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = name;
            arm.transform.SetParent(_weaponModel, false);
            arm.transform.localPosition = (start + end) * 0.5f;
            arm.transform.localRotation = Quaternion.FromToRotation(
                Vector3.up,
                end - start
            );
            arm.transform.localScale = new Vector3(
                0.13f,
                Vector3.Distance(start, end) * 0.5f + 0.08f,
                0.13f
            );
            Destroy(arm.GetComponent<Collider>());
            arm.GetComponent<Renderer>().sharedMaterial =
                MLabMaterialFactory.Create(sleeveColor);
        }

        private void CreateHand(string name, Vector3 position)
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hand.name = name;
            hand.transform.SetParent(_weaponModel, false);
            hand.transform.localPosition = position;
            hand.transform.localScale = new Vector3(0.14f, 0.10f, 0.18f);
            Destroy(hand.GetComponent<Collider>());
            hand.GetComponent<Renderer>().sharedMaterial =
                MLabMaterialFactory.Create(new Color(0.36f, 0.39f, 0.31f));
        }

        public void ShowMuzzleFlash()
        {
            if (_muzzleFlash != null)
            {
                StopCoroutine(nameof(HideMuzzleFlash));
                _muzzleFlash.SetActive(true);
                StartCoroutine(HideMuzzleFlash());
            }
        }

        private System.Collections.IEnumerator HideMuzzleFlash()
        {
            yield return new WaitForSeconds(0.06f);
            if (_muzzleFlash != null)
            {
                _muzzleFlash.SetActive(false);
            }
        }

        private static AudioClip CreateShotClip() =>
            CreateNoiseClip("Rifle shot", 0.18f, 75f, 0.34f);

        private static AudioClip CreateHitClip() =>
            CreateNoiseClip("Target hit", 0.10f, 880f, 0.18f);

        private static AudioClip CreateNoiseClip(
            string name,
            float duration,
            float frequency,
            float volume
        )
        {
            const int sampleRate = 22050;
            var sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            for (var index = 0; index < sampleCount; index++)
            {
                var time = index / (float)sampleRate;
                var envelope = Mathf.Exp(-time * (name == "Rifle shot" ? 24f : 18f));
                var noise = Mathf.Sin(index * 12.9898f) * 0.65f
                    + Mathf.Sin(index * 78.233f) * 0.35f;
                var tone = Mathf.Sin(2f * Mathf.PI * frequency * time);
                samples[index] = volume * envelope
                    * (name == "Rifle shot" ? noise * 0.8f + tone * 0.2f : tone);
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static GameObject CreateModelPart(
            string objectName,
            Vector3 position,
            Vector3 scale,
            Color color
        )
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = objectName;
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            part.GetComponent<Renderer>().sharedMaterial =
                MLabMaterialFactory.Create(color);
            return part;
        }
    }
}
