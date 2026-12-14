using System;
using System.Collections.Generic;
using UnityEngine;

namespace StreetRacer
{
    public enum UpgradeType
    {
        Engine,
        Turbo,
        Brakes,
        Tires,
        Handling,
        Nitro
    }

    /// <summary>
    /// Small PlayerPrefs-backed profile store. All public mutators save immediately.
    /// </summary>
    public static class PlayerProfile
    {
        public const int VehicleCount = 8;
        public const int MaxUpgradeLevel = 5;
        public const int StarterCurrency = 5000;

        private const string SaveKey = "StreetRacer.PlayerProfile.v1";
        private const int CurrentVersion = 1;
        private const int UpgradeTypesPerVehicle = 6;

        [Serializable]
        private sealed class BestTimeEntry
        {
            public string key;
            public float seconds;
        }

        [Serializable]
        private sealed class ProfileData
        {
            public int version;
            public int currency;
            public int selectedVehicle;
            public bool[] unlockedVehicles;
            public int[] upgradeLevels;
            public List<BestTimeEntry> bestTimes;
            public int raceCompletionCount;
            public float masterVolume;
            public float musicVolume;
            public float sfxVolume;
            public float controlSensitivity;
            public bool tiltControls;
            public string language;
        }

        private static ProfileData data;
        private static bool loaded;

        private static readonly int[] VehicleUnlockCosts = { 0, 2500, 5000, 8500, 13000, 19000, 27000, 38000 };
        private static readonly int[] UpgradeBaseCosts = { 600, 500, 450, 450, 550, 700 };
        private static readonly float[] UpgradeCostScales = { 1.55f, 1.60f, 1.50f, 1.50f, 1.55f, 1.65f };

        private static ProfileData CreateDefaultData()
        {
            ProfileData defaults = new ProfileData();
            defaults.version = CurrentVersion;
            defaults.currency = StarterCurrency;
            defaults.selectedVehicle = 0;
            defaults.unlockedVehicles = new bool[VehicleCount];
            defaults.unlockedVehicles[0] = true;
            defaults.upgradeLevels = new int[VehicleCount * UpgradeTypesPerVehicle];
            defaults.bestTimes = new List<BestTimeEntry>();
            defaults.raceCompletionCount = 0;
            defaults.masterVolume = 1f;
            defaults.musicVolume = 0.8f;
            defaults.sfxVolume = 1f;
            defaults.controlSensitivity = 1f;
            defaults.tiltControls = false;
            defaults.language = "en";
            return defaults;
        }

        /// <summary>Load and sanitize the saved profile, or initialize a safe starter profile.</summary>
        public static void Load()
        {
            ProfileData loadedData = null;
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    loadedData = JsonUtility.FromJson<ProfileData>(PlayerPrefs.GetString(SaveKey));
                }
                catch (Exception)
                {
                    loadedData = null;
                }
            }

            if (loadedData == null || loadedData.version != CurrentVersion)
            {
                data = CreateDefaultData();
                loaded = true;
                Save();
                return;
            }

            Sanitize(loadedData);
            data = loadedData;
            loaded = true;
        }

        /// <summary>Persist the current profile to PlayerPrefs.</summary>
        public static void Save()
        {
            EnsureLoaded();
            data.version = CurrentVersion;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static void EnsureLoaded()
        {
            if (!loaded)
                Load();
        }

        private static void Sanitize(ProfileData profile)
        {
            if (profile.unlockedVehicles == null)
                profile.unlockedVehicles = new bool[VehicleCount];
            else if (profile.unlockedVehicles.Length != VehicleCount)
            {
                bool[] resized = new bool[VehicleCount];
                Array.Copy(profile.unlockedVehicles, resized, Math.Min(profile.unlockedVehicles.Length, VehicleCount));
                profile.unlockedVehicles = resized;
            }
            profile.unlockedVehicles[0] = true;

            int upgradeCount = VehicleCount * UpgradeTypesPerVehicle;
            if (profile.upgradeLevels == null)
                profile.upgradeLevels = new int[upgradeCount];
            else if (profile.upgradeLevels.Length != upgradeCount)
            {
                int[] resized = new int[upgradeCount];
                Array.Copy(profile.upgradeLevels, resized, Math.Min(profile.upgradeLevels.Length, upgradeCount));
                profile.upgradeLevels = resized;
            }
            for (int i = 0; i < profile.upgradeLevels.Length; i++)
                profile.upgradeLevels[i] = Mathf.Clamp(profile.upgradeLevels[i], 0, MaxUpgradeLevel);

            if (profile.bestTimes == null)
                profile.bestTimes = new List<BestTimeEntry>();
            profile.bestTimes.RemoveAll(delegate(BestTimeEntry entry)
            {
                return entry == null || string.IsNullOrEmpty(entry.key) || !IsValidTime(entry.seconds);
            });

            profile.currency = Mathf.Max(0, profile.currency);
            profile.raceCompletionCount = Mathf.Max(0, profile.raceCompletionCount);
            profile.selectedVehicle = IsValidVehicle(profile.selectedVehicle) && profile.unlockedVehicles[profile.selectedVehicle]
                ? profile.selectedVehicle
                : 0;
            profile.masterVolume = Mathf.Clamp01(IsFinite(profile.masterVolume) ? profile.masterVolume : 1f);
            profile.musicVolume = Mathf.Clamp01(IsFinite(profile.musicVolume) ? profile.musicVolume : 0.8f);
            profile.sfxVolume = Mathf.Clamp01(IsFinite(profile.sfxVolume) ? profile.sfxVolume : 1f);
            profile.controlSensitivity = Mathf.Clamp(IsFinite(profile.controlSensitivity) ? profile.controlSensitivity : 1f, 0.1f, 3f);
            profile.language = NormalizeLanguage(profile.language);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsValidTime(float seconds)
        {
            return IsFinite(seconds) && seconds > 0f;
        }

        private static string NormalizeLanguage(string language)
        {
            if (string.Equals(language, "fa", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(language, "fa-IR", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(language, "persian", StringComparison.OrdinalIgnoreCase))
                return "fa";
            return "en";
        }

        private static bool IsValidVehicle(int vehicleIndex)
        {
            return vehicleIndex >= 0 && vehicleIndex < VehicleCount;
        }

        private static bool IsValidUpgrade(UpgradeType type)
        {
            return (int)type >= 0 && (int)type < UpgradeTypesPerVehicle;
        }

        private static int UpgradeArrayIndex(int vehicleIndex, UpgradeType type)
        {
            return vehicleIndex * UpgradeTypesPerVehicle + (int)type;
        }

        public static bool IsUnlocked(int vehicleIndex)
        {
            EnsureLoaded();
            return IsValidVehicle(vehicleIndex) && data.unlockedVehicles[vehicleIndex];
        }

        /// <summary>Unlock a vehicle by paying its listed cost; returns false if invalid or unaffordable.</summary>
        public static bool UnlockVehicle(int vehicleIndex)
        {
            EnsureLoaded();
            if (!IsValidVehicle(vehicleIndex))
                return false;
            if (data.unlockedVehicles[vehicleIndex])
                return true;

            int cost = GetVehicleUnlockCost(vehicleIndex);
            if (data.currency < cost)
                return false;

            data.currency -= cost;
            data.unlockedVehicles[vehicleIndex] = true;
            Save();
            return true;
        }

        public static int GetVehicleUnlockCost(int vehicleIndex)
        {
            return IsValidVehicle(vehicleIndex) ? VehicleUnlockCosts[vehicleIndex] : -1;
        }

        public static bool SetSelectedVehicle(int vehicleIndex)
        {
            EnsureLoaded();
            if (!IsValidVehicle(vehicleIndex) || !data.unlockedVehicles[vehicleIndex])
                return false;
            if (data.selectedVehicle != vehicleIndex)
            {
                data.selectedVehicle = vehicleIndex;
                Save();
            }
            return true;
        }

        public static int GetSelectedVehicle()
        {
            EnsureLoaded();
            return data.selectedVehicle;
        }

        public static int UpgradeLevel(int vehicleIndex, UpgradeType type)
        {
            EnsureLoaded();
            if (!IsValidVehicle(vehicleIndex) || !IsValidUpgrade(type))
                return 0;
            return data.upgradeLevels[UpgradeArrayIndex(vehicleIndex, type)];
        }

        public static bool TryUpgrade(int vehicleIndex, UpgradeType type)
        {
            EnsureLoaded();
            if (!IsValidVehicle(vehicleIndex) || !IsValidUpgrade(type) || !data.unlockedVehicles[vehicleIndex])
                return false;

            int level = UpgradeLevel(vehicleIndex, type);
            if (level >= MaxUpgradeLevel)
                return false;

            int cost = GetUpgradeCost(type, level);
            if (data.currency < cost)
                return false;

            data.currency -= cost;
            data.upgradeLevels[UpgradeArrayIndex(vehicleIndex, type)] = level + 1;
            Save();
            return true;
        }

        /// <summary>Returns the cost of the next level, or -1 for an invalid type/maximum level.</summary>
        public static int GetUpgradeCost(UpgradeType type, int currentLevel)
        {
            if (!IsValidUpgrade(type) || currentLevel < 0 || currentLevel >= MaxUpgradeLevel)
                return -1;
            return Mathf.RoundToInt(UpgradeBaseCosts[(int)type] * Mathf.Pow(UpgradeCostScales[(int)type], currentLevel));
        }

        /// <summary>Returns the cumulative performance multiplier for a vehicle's upgrade.</summary>
        public static float GetUpgradeEffectFactor(UpgradeType type, int level)
        {
            if (!IsValidUpgrade(type))
                return 1f;
            level = Mathf.Clamp(level, 0, MaxUpgradeLevel);
            float perLevel;
            switch (type)
            {
                case UpgradeType.Engine: perLevel = 0.055f; break;
                case UpgradeType.Turbo: perLevel = 0.075f; break;
                case UpgradeType.Brakes: perLevel = 0.06f; break;
                case UpgradeType.Tires: perLevel = 0.05f; break;
                case UpgradeType.Handling: perLevel = 0.055f; break;
                case UpgradeType.Nitro: perLevel = 0.08f; break;
                default: return 1f;
            }
            return 1f + (perLevel * level);
        }

        public static float GetUpgradeEffectFactor(int vehicleIndex, UpgradeType type)
        {
            return GetUpgradeEffectFactor(type, UpgradeLevel(vehicleIndex, type));
        }

        public static int GetCurrency()
        {
            EnsureLoaded();
            return data.currency;
        }

        /// <summary>Add currency; negative values can deduct currency, but balance never drops below zero.</summary>
        public static void Award(int amount)
        {
            EnsureLoaded();
            long next = (long)data.currency + amount;
            data.currency = (int)Math.Max(0L, Math.Min((long)int.MaxValue, next));
            Save();
        }

        public static void SetBestTime(string modeOrMapKey, float seconds)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(modeOrMapKey) || !IsValidTime(seconds))
                return;

            string key = modeOrMapKey.Trim();
            for (int i = 0; i < data.bestTimes.Count; i++)
            {
                if (string.Equals(data.bestTimes[i].key, key, StringComparison.OrdinalIgnoreCase))
                {
                    if (seconds < data.bestTimes[i].seconds)
                    {
                        data.bestTimes[i].seconds = seconds;
                        Save();
                    }
                    return;
                }
            }

            BestTimeEntry entry = new BestTimeEntry();
            entry.key = key;
            entry.seconds = seconds;
            data.bestTimes.Add(entry);
            Save();
        }

        /// <summary>Returns zero when no valid best time has been recorded for the key.</summary>
        public static float GetBestTime(string modeOrMapKey)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(modeOrMapKey))
                return 0f;
            string key = modeOrMapKey.Trim();
            for (int i = 0; i < data.bestTimes.Count; i++)
            {
                if (string.Equals(data.bestTimes[i].key, key, StringComparison.OrdinalIgnoreCase))
                    return data.bestTimes[i].seconds;
            }
            return 0f;
        }

        public static int GetRaceCompletionCount()
        {
            EnsureLoaded();
            return data.raceCompletionCount;
        }

        public static void AddRaceCompletion()
        {
            EnsureLoaded();
            if (data.raceCompletionCount < int.MaxValue)
                data.raceCompletionCount++;
            Save();
        }

        public static float MasterVolume
        {
            get { EnsureLoaded(); return data.masterVolume; }
            set { EnsureLoaded(); SetVolume(ref data.masterVolume, value); }
        }

        public static float MusicVolume
        {
            get { EnsureLoaded(); return data.musicVolume; }
            set { EnsureLoaded(); SetVolume(ref data.musicVolume, value); }
        }

        public static float SfxVolume
        {
            get { EnsureLoaded(); return data.sfxVolume; }
            set { EnsureLoaded(); SetVolume(ref data.sfxVolume, value); }
        }

        public static float GetMasterVolume() { return MasterVolume; }
        public static void SetMasterVolume(float value) { MasterVolume = value; }
        public static float GetMusicVolume() { return MusicVolume; }
        public static void SetMusicVolume(float value) { MusicVolume = value; }
        public static float GetSfxVolume() { return SfxVolume; }
        public static void SetSfxVolume(float value) { SfxVolume = value; }

        private static void SetVolume(ref float target, float value)
        {
            value = Mathf.Clamp01(IsFinite(value) ? value : 1f);
            if (!Mathf.Approximately(target, value))
            {
                target = value;
                Save();
            }
        }

        public static float ControlSensitivity
        {
            get { EnsureLoaded(); return data.controlSensitivity; }
            set
            {
                EnsureLoaded();
                float clamped = Mathf.Clamp(IsFinite(value) ? value : 1f, 0.1f, 3f);
                if (!Mathf.Approximately(data.controlSensitivity, clamped))
                {
                    data.controlSensitivity = clamped;
                    Save();
                }
            }
        }

        public static float GetControlSensitivity() { return ControlSensitivity; }
        public static void SetControlSensitivity(float value) { ControlSensitivity = value; }

        public static bool TiltControls
        {
            get { EnsureLoaded(); return data.tiltControls; }
            set
            {
                EnsureLoaded();
                if (data.tiltControls != value)
                {
                    data.tiltControls = value;
                    Save();
                }
            }
        }

        public static bool GetTiltControls() { return TiltControls; }
        public static void SetTiltControls(bool enabled) { TiltControls = enabled; }

        public static string Language
        {
            get { EnsureLoaded(); return data.language; }
            set { SetLanguage(value); }
        }

        public static string GetLanguage() { return Language; }
        public static void SetLanguage(string language)
        {
            EnsureLoaded();
            string normalized = NormalizeLanguage(language);
            if (!string.Equals(data.language, normalized, StringComparison.Ordinal))
            {
                data.language = normalized;
                Save();
            }
        }
    }
}
