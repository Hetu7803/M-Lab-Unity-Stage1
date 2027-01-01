using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MLab
{
    [Serializable]
    public sealed class MLabSettings
    {
        public float cameraSensitivity = 0.55f;
        public float adsSensitivity = 0.55f;
        public float gyroSensitivity = 1.0f;
        public float scopeMagnification = 1.8f;
        public bool invertTouchX = false;
        public bool invertTouchY;
        public bool invertGyroX;
        public bool invertGyroY;
        public bool gyroEnabled;
        public float gyroBiasX;
        public float gyroBiasY;
        public float gyroBiasZ;
        public bool gyroCalibrated;
    }

    [Serializable]
    public sealed class MLabSessionResult
    {
        public string drill;
        public int hits;
        public int shots;
        public int headshots;
        public int durationSeconds;
        public string completedAtUtc;

        public float AccuracyPercent =>
            shots == 0 ? 0f : 100f * hits / shots;
    }

    [Serializable]
    public sealed class MLabProfile
    {
        public MLabSettings settings = new MLabSettings();
        public List<MLabSessionResult> sessions = new List<MLabSessionResult>();
    }

    public static class MLabProfileStore
    {
        private const int MaximumSavedSessions = 100;

        public static string ProfilePath =>
            Path.Combine(Application.persistentDataPath, "mlab-profile.json");

        public static MLabProfile Load(out string error)
        {
            error = null;
            if (!File.Exists(ProfilePath))
            {
                return new MLabProfile();
            }

            try
            {
                var json = File.ReadAllText(ProfilePath);
                var profile = JsonUtility.FromJson<MLabProfile>(json);
                if (profile == null)
                {
                    throw new InvalidDataException(
                        "The saved M Lab profile could not be decoded."
                    );
                }

                profile.settings ??= new MLabSettings();
                profile.sessions ??= new List<MLabSessionResult>();
                return profile;
            }
            catch (Exception exception)
            {
                error = "Saved profile could not be read. Defaults are in use.";
                Debug.LogError(
                    $"Failed to load M Lab profile at {ProfilePath}: {exception}"
                );
                return new MLabProfile();
            }
        }

        public static bool Save(MLabProfile profile, out string error)
        {
            error = null;
            try
            {
                while (profile.sessions.Count > MaximumSavedSessions)
                {
                    profile.sessions.RemoveAt(0);
                }

                var directory = Path.GetDirectoryName(ProfilePath);
                if (string.IsNullOrEmpty(directory))
                {
                    throw new InvalidOperationException(
                        "Could not determine the profile directory."
                    );
                }

                Directory.CreateDirectory(directory);
                File.WriteAllText(ProfilePath, JsonUtility.ToJson(profile, true));
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save the profile. Check device storage.";
                Debug.LogError(
                    $"Failed to save M Lab profile at {ProfilePath}: {exception}"
                );
                return false;
            }
        }
    }
}
