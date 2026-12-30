using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Atomic JSON local persistence with backup recovery and AES-256-CBC + HMAC-SHA256 protection.
    /// </summary>
    public sealed class SaveSystem
    {
        private readonly string _savePath;
        private readonly string _tempPath;
        private readonly string _backupPath;
        private readonly ISaveEncryptionProvider _encryption;
        private readonly GameEventBus _eventBus;

        public PlayerSaveData CurrentData { get; private set; }
        public string SaveFilePath => _savePath;

        public SaveSystem(
            string directoryPath = null,
            string fileName = "shipsim_profile.dat",
            ISaveEncryptionProvider encryptionProvider = null,
            GameEventBus eventBus = null)
        {
            string baseDir = string.IsNullOrWhiteSpace(directoryPath) ? Application.persistentDataPath : directoryPath;
            Directory.CreateDirectory(baseDir);

            _savePath = Path.Combine(baseDir, fileName);
            _tempPath = _savePath + ".tmp";
            _backupPath = _savePath + ".bak";
            _encryption = encryptionProvider ?? new AesSaveEncryptionProvider(SystemInfo.deviceUniqueIdentifier);
            _eventBus = eventBus;
            CurrentData = PlayerSaveData.CreateDefault();
        }

        public PlayerSaveData LoadOrCreateDefault()
        {
            if (TryReadFile(_savePath, out var primary))
            {
                CurrentData = MigrateIfNeeded(primary);
                return CurrentData;
            }

            if (TryReadFile(_backupPath, out var backup))
            {
                Debug.LogWarning("[SaveSystem] Primary save unreadable; restored from backup.");
                CurrentData = MigrateIfNeeded(backup);
                Save(CurrentData);
                return CurrentData;
            }

            CurrentData = PlayerSaveData.CreateDefault();
            return CurrentData;
        }

        public bool Save(PlayerSaveData data = null)
        {
            var payload = data ?? CurrentData ?? PlayerSaveData.CreateDefault();
            payload.SaveVersion = ProjectConstants.CurrentSaveVersion;
            payload.LastSavedUtcTicks = DateTime.UtcNow.Ticks;

            try
            {
                string json = JsonUtility.ToJson(payload, prettyPrint: false);
                byte[] plainBytes = Encoding.UTF8.GetBytes(json);
                byte[] protectedBytes = _encryption != null ? _encryption.Protect(plainBytes) : plainBytes;

                File.WriteAllBytes(_tempPath, protectedBytes);

                if (File.Exists(_savePath))
                {
                    File.Copy(_savePath, _backupPath, overwrite: true);
                }

                // Atomic replace where supported; fallback to overwrite move on mobile file systems.
                if (File.Exists(_savePath))
                {
                    File.Delete(_savePath);
                }
                File.Move(_tempPath, _savePath);

                CurrentData = payload;
                _eventBus?.Publish(new SaveCompletedEvent(true, "Saved"));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to persist save file: {ex.Message}");
                _eventBus?.Publish(new SaveCompletedEvent(false, ex.Message));
                return false;
            }
        }

        public void DeleteAllSaveFiles()
        {
            TryDelete(_savePath);
            TryDelete(_tempPath);
            TryDelete(_backupPath);
            CurrentData = PlayerSaveData.CreateDefault();
        }

        private bool TryReadFile(string path, out PlayerSaveData data)
        {
            data = null;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                byte[] rawBytes = File.ReadAllBytes(path);
                byte[] plainBytes = _encryption != null ? _encryption.Unprotect(rawBytes) : rawBytes;
                string json = Encoding.UTF8.GetString(plainBytes);
                data = JsonUtility.FromJson<PlayerSaveData>(json);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed reading '{path}': {ex.Message}");
                return false;
            }
        }

        private static PlayerSaveData MigrateIfNeeded(PlayerSaveData data)
        {
            if (data == null) return PlayerSaveData.CreateDefault();
            if (data.Controls == null) data.Controls = new ControlSettingsData();
            if (data.OwnedVessels == null || data.OwnedVessels.Count == 0)
            {
                var fresh = PlayerSaveData.CreateDefault();
                data.OwnedVessels = fresh.OwnedVessels;
                data.ActiveVesselId = fresh.ActiveVesselId;
            }
            data.SaveVersion = ProjectConstants.CurrentSaveVersion;
            return data;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception)
            {
                // Best effort cleanup.
            }
        }
    }
}
