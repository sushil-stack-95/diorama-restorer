using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DioramaRestorer.Core
{
    [Serializable]
    public sealed class PlayerSettingsData
    {
        public float sfxVolume = 0.85f;
        public string haptics = "subtle"; // off | subtle | full
        public bool leftHandedTray;
        public bool reducedMotion;
        public bool colorblindHints;
    }

    [Serializable]
    public sealed class MaskDeltaData
    {
        public int width = 64;
        public int height = 64;
        public int channelMask = 15;
        public string rleBase64 = string.Empty;
        public string checksum = string.Empty;
    }

    [Serializable]
    public sealed class MaskDeltaEntry
    {
        public string partId;
        public MaskDeltaData delta;
    }

    [Serializable]
    public sealed class InProgressSaveData
    {
        public string currentDioramaId;
        public List<string> snappedPartIds = new();
        public List<string> solvedPuzzleIds = new();
        public List<MaskDeltaEntry> maskDeltas = new();
        public float elapsedSec;
    }

    [Serializable]
    public sealed class SaveSnapshotData
    {
        public string userId = string.Empty;
        public int schemaVersion = 3;
        public int revision;
        public int baseRevision;
        public string updatedAt = string.Empty;
        public int coins;
        public int stars;
        public List<string> completedIds = new();
        public List<string> unlockedShelfIds = new() { "shelf_vintage_garage" };
        public List<string> ownedEntitlements = new();
        public string activeBoosterExpiry;
        public PlayerSettingsData settings = new();
        public InProgressSaveData inProgressState;
    }

    /// <summary>
    /// Offline-first persistence with Android-safe atomic write fallback, backend-compatible
    /// maskDeltas object-map serialization, and 409 merge handling (SDD v1.1 + QA-008 fix).
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        private const string SaveFileName = "save_snapshot_v3.json";
        private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private string TempPath => SavePath + ".tmp";

        public SaveSnapshotData Current { get; private set; } = new();
        public bool HasPendingSync { get; private set; }

        public void LoadLocal()
        {
            if (!File.Exists(SavePath))
            {
                Current = CreateNewSnapshot();
                SaveLocalAtomic();
                return;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                SaveSnapshotData loaded = JsonUtility.FromJson<SaveSnapshotData>(json);
                Current = MigrateIfNeeded(loaded ?? CreateNewSnapshot());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Corrupt save fallback: {ex.Message}");
                Current = CreateNewSnapshot();
            }
        }

        public void SaveLocalAtomic()
        {
            Current.baseRevision = Current.revision;
            Current.revision += 1;
            Current.updatedAt = DateTime.UtcNow.ToString("O");

            string json = JsonUtility.ToJson(Current, false);
            File.WriteAllText(TempPath, json);

            try
            {
                if (File.Exists(SavePath))
                {
                    File.Replace(TempPath, SavePath, SavePath + ".bak", true);
                }
                else
                {
                    File.Move(TempPath, SavePath);
                }
            }
            catch (IOException)
            {
                // Fallback for Android/IL2CPP filesystems where File.Replace can throw on cross-flags.
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(TempPath, SavePath);
            }

            HasPendingSync = true;
        }

        /// <summary>
        /// Serializes maskDeltas as a JSON object map (`Record&lt;partId, MaskDelta&gt;`) matching
        /// `shared/schemas/save-snapshot.v3.schema.json` and the Node.js backend validator.
        /// </summary>
        public string SerializeForBackendApi()
        {
            StringBuilder sb = new(1024);
            string baseJson = JsonUtility.ToJson(Current, false);
            if (Current.inProgressState == null || Current.inProgressState.maskDeltas.Count == 0)
            {
                return baseJson.Replace("\"maskDeltas\":[]", "\"maskDeltas\":{}");
            }

            int arrStart = baseJson.IndexOf("\"maskDeltas\":[", StringComparison.Ordinal);
            if (arrStart < 0) return baseJson;
            int arrEnd = baseJson.IndexOf(']', arrStart);
            if (arrEnd < 0) return baseJson;

            sb.Append(baseJson, 0, arrStart);
            sb.Append("\"maskDeltas\":{");
            for (int i = 0; i < Current.inProgressState.maskDeltas.Count; i++)
            {
                MaskDeltaEntry entry = Current.inProgressState.maskDeltas[i];
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(entry.partId).Append("\":");
                sb.Append(JsonUtility.ToJson(entry.delta, false));
            }
            sb.Append('}');
            sb.Append(baseJson, arrEnd + 1, baseJson.Length - (arrEnd + 1));
            return sb.ToString();
        }

        public void ApplyConflictMergeHint(SaveSnapshotData serverMergedHint)
        {
            if (serverMergedHint == null) return;
            Current.revision = serverMergedHint.revision;
            Current.baseRevision = serverMergedHint.revision;
            Current.coins = serverMergedHint.coins;
            Current.stars = Math.Max(Current.stars, serverMergedHint.stars);
            Current.ownedEntitlements = serverMergedHint.ownedEntitlements ?? new List<string>();
            MergeUnique(Current.completedIds, serverMergedHint.completedIds);
            MergeUnique(Current.unlockedShelfIds, serverMergedHint.unlockedShelfIds);
            SaveLocalAtomic();
        }

        public async Task SyncIfNeededAsync(Func<string, Task<bool>> uploadJsonHandler)
        {
            if (!HasPendingSync || uploadJsonHandler == null) return;
            bool ok = await uploadJsonHandler(SerializeForBackendApi());
            if (ok) HasPendingSync = false;
        }

        private static SaveSnapshotData CreateNewSnapshot() => new()
        {
            userId = "usr_" + Guid.NewGuid().ToString("N")[..12],
            updatedAt = DateTime.UtcNow.ToString("O")
        };

        private static void MergeUnique(List<string> target, List<string> incoming)
        {
            if (incoming == null) return;
            foreach (string id in incoming)
            {
                if (!target.Contains(id)) target.Add(id);
            }
        }

        private static SaveSnapshotData MigrateIfNeeded(SaveSnapshotData data)
        {
            if (data.schemaVersion < 3)
            {
                data.schemaVersion = 3;
                data.unlockedShelfIds ??= new List<string> { "shelf_vintage_garage" };
                data.ownedEntitlements ??= new List<string>();
                data.settings ??= new PlayerSettingsData();
            }
            return data;
        }
    }
}
