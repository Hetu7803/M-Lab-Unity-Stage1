using System;
using System.Collections.Generic;
using UnityEngine;

namespace MLab
{
    public enum MLabDrill
    {
        Flick,
        Tracking,
        Recoil
    }

    public sealed class MLabGameManager : MonoBehaviour
    {
        private const float SessionLengthSeconds = 60f;
        private const float RespawnDelaySeconds = 0.6f;

        private readonly List<MLabTarget> _targets = new List<MLabTarget>();

        private MLabProfile _profile;
        private MLabPlayerController _player;
        private MLabWeaponController _weapon;
        private MLabHud _hud;
        private float _remainingTime;
        private float _targetRespawnTime;
        private int _pendingRespawns;
        private int _hits;
        private int _shots;
        private int _headshots;
        private bool _sessionPaused;
        private bool _sessionFinished;
        private bool _resultSaved;
        private Material _movingTargetMaterial;
        private Material _recoilTargetMaterial;
        private Material _helmetMaterial;
        private Material _chestMaterial;

        public MLabDrill CurrentDrill { get; private set; }
        public float RemainingTime => _remainingTime;
        public int Hits => _hits;
        public int Shots => _shots;
        public int Headshots => _headshots;
        public int ElapsedSeconds =>
            Mathf.RoundToInt(SessionLengthSeconds - _remainingTime);
        public float Accuracy => _shots == 0 ? 0f : 100f * _hits / _shots;
        public bool IsPaused => _sessionPaused;
        public bool IsFinished => _sessionFinished;
        public int TargetsRemaining => _targets.Count;
        public MLabProfile Profile => _profile;

        public void Initialize(
            MLabProfile profile,
            MLabPlayerController player,
            MLabWeaponController weapon,
            MLabHud hud
        )
        {
            _profile = profile;
            _player = player;
            _weapon = weapon;
            _hud = hud;
            _movingTargetMaterial = CreateTargetMaterial(
                new Color(0.38f, 0.78f, 0.56f)
            );
            _recoilTargetMaterial = CreateTargetMaterial(
                new Color(0.87f, 0.55f, 0.25f)
            );
            _helmetMaterial = CreateTargetMaterial(
                new Color(0.16f, 0.23f, 0.22f)
            );
            _chestMaterial = CreateTargetMaterial(
                new Color(0.91f, 0.83f, 0.55f)
            );
        }

        private void Update()
        {
            if (_sessionPaused || _sessionFinished)
            {
                return;
            }

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);
            if (_pendingRespawns > 0)
            {
                _targetRespawnTime -= Time.deltaTime;
                if (_targetRespawnTime <= 0f)
                {
                    _pendingRespawns--;
                    SpawnTarget();
                    if (_pendingRespawns > 0)
                    {
                        _targetRespawnTime = RespawnDelaySeconds;
                    }
                }
            }

            if (_remainingTime <= 0f)
            {
                FinishSession();
            }

            _hud.Refresh();
        }

        public void StartSession(MLabDrill drill)
        {
            if (_shots > 0)
            {
                SaveSessionResult();
            }

            ClearTargets();
            CurrentDrill = drill;
            _remainingTime = SessionLengthSeconds;
            _pendingRespawns = 0;
            _targetRespawnTime = 0f;
            _hits = 0;
            _shots = 0;
            _headshots = 0;
            _sessionPaused = false;
            _sessionFinished = false;
            _resultSaved = false;

            var initialTargets = drill == MLabDrill.Tracking ? 1 : 2;
            for (var index = 0; index < initialTargets; index++)
            {
                SpawnTarget();
            }

            _hud.Refresh();
            _hud.ShowPauseOverlay(false);
            _hud.SetStatus($"{drill.ToString().ToUpperInvariant()} DRILL  ·  60 SEC");
        }

        public void TogglePause()
        {
            if (_sessionFinished)
            {
                return;
            }

            _sessionPaused = !_sessionPaused;
            _weapon.StopFiring();
            _hud.ShowPauseOverlay(_sessionPaused);
            _hud.Refresh();
        }

        public void SetPausedForSettings(bool paused)
        {
            if (_sessionFinished)
            {
                return;
            }

            _sessionPaused = paused;
            _weapon.StopFiring();
            _hud.ShowPauseOverlay(false);
            _hud.Refresh();
        }

        public void RecordShot(bool hit)
        {
            if (_sessionPaused || _sessionFinished)
            {
                return;
            }

            _shots++;
            if (hit)
            {
                _hits++;
            }

            _hud.Refresh();
        }

        public void OnTargetHit(MLabTarget target, bool headshot)
        {
            if (_sessionPaused || _sessionFinished || target == null)
            {
                return;
            }

            _targets.Remove(target);
            if (headshot)
            {
                _headshots++;
                _hud.SetStatus("HEADSHOT  ·  CLEAN HIT");
            }
            else
            {
                _hud.SetStatus("BODY HIT  ·  TARGET ACQUIRED");
            }
            _pendingRespawns++;
            if (_targetRespawnTime <= 0f)
            {
                _targetRespawnTime = RespawnDelaySeconds;
            }

            _hud.ShowHitMarker(headshot);
            _hud.Refresh();
        }

        public void RegisterTarget(MLabTarget target)
        {
            if (target != null && !_targets.Contains(target))
            {
                _targets.Add(target);
            }
        }

        public void FinishSession()
        {
            if (_sessionFinished)
            {
                return;
            }

            _sessionFinished = true;
            _sessionPaused = true;
            _weapon.StopFiring();
            SaveSessionResult();
            _hud.ShowPauseOverlay(false);
            _hud.ShowResultsOverlay();
            _hud.Refresh();
        }

        public bool SaveProfile()
        {
            return MLabProfileStore.Save(_profile, out var error)
                ? true
                : ReportSaveError(error);
        }

        private bool ReportSaveError(string error)
        {
            _hud.SetStatus(error);
            return false;
        }

        private void SaveSessionResult()
        {
            if (_shots == 0 || _resultSaved)
            {
                return;
            }

            _resultSaved = true;
            _profile.sessions.Add(
                new MLabSessionResult
                {
                    drill = CurrentDrill.ToString(),
                    hits = _hits,
                    shots = _shots,
                    durationSeconds = Mathf.RoundToInt(
                        SessionLengthSeconds - _remainingTime
                    ),
                    headshots = _headshots,
                    completedAtUtc = DateTime.UtcNow.ToString("O")
                }
            );
            SaveProfile();
        }

        private void SpawnTarget()
        {
            if (_targets.Count >= 3 || _sessionFinished)
            {
                return;
            }

            var x = UnityEngine.Random.Range(-5.2f, 5.2f);
            var z = UnityEngine.Random.Range(3f, 11f);
            var targetObject = new GameObject(
                $"{CurrentDrill} Target {_targets.Count + 1}"
            );
            targetObject.transform.SetParent(transform, true);
            targetObject.transform.position = new Vector3(x, 0f, z);
            targetObject.transform.localScale = Vector3.one * 1.15f;

            var target = targetObject.AddComponent<MLabTarget>();
            target.Initialize(
                this,
                CurrentDrill,
                UnityEngine.Random.Range(1.0f, 3.1f),
                UnityEngine.Random.value < 0.5f ? -1f : 1f,
                CurrentDrill == MLabDrill.Recoil
                    ? _recoilTargetMaterial
                    : _movingTargetMaterial,
                _helmetMaterial,
                _chestMaterial
            );
            _targets.Add(target);
        }

        private void ClearTargets()
        {
            foreach (var target in _targets)
            {
                if (target != null)
                {
                    Destroy(target.gameObject);
                }
            }
            _targets.Clear();
        }

        private static Material CreateTargetMaterial(Color color) =>
            MLabMaterialFactory.Create(color);

        private void OnDestroy()
        {
            Destroy(_movingTargetMaterial);
            Destroy(_recoilTargetMaterial);
            Destroy(_helmetMaterial);
            Destroy(_chestMaterial);
        }
    }
}
