using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PCLockdown.Moderation
{
    [Serializable]
    public class PlayerBanRecord
    {
        public string playerId;
        public string playerName;
        public string reason;
        public string bannedBy;
        public string bannedAt;
    }

    [Serializable]
    public class PlayerBanDatabase
    {
        public List<PlayerBanRecord> records = new List<PlayerBanRecord>();
    }

    /// <summary>
    /// Reversible Player/Account Ban Manager for "WHO BROKE IT?" (NO hardware/HWID bans!).
    /// Lets the Host / Admin ban a player by ID/Name and unban them anytime with one click.
    /// Persisted locally in JSON (who_broke_it_bans.json); sync with your backend for online play.
    /// </summary>
    public class PlayerBanManager : MonoBehaviour
    {
        public static PlayerBanManager Instance { get; private set; }

        [Header("Ban Storage")]
        [SerializeField] private bool checkLocalPlayerOnStart = true;

        private string banFilePath;
        private PlayerBanDatabase db = new PlayerBanDatabase();

        public IReadOnlyList<PlayerBanRecord> BannedPlayers => db.records;
        public event Action OnBanListChanged;
        public event Action<PlayerBanRecord> OnPlayerBanned;
        public event Action<string> OnPlayerUnbanned;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsurePath();
            LoadDatabase();
        }

        private void Start()
        {
            if (checkLocalPlayerOnStart && IsPlayerBanned("local_host", out PlayerBanRecord rec))
            {
                Debug.LogWarning($"[PlayerBanManager] Local account is currently banned: {rec.reason}");
            }
        }

        private void EnsurePath()
        {
            if (string.IsNullOrEmpty(banFilePath))
                banFilePath = Path.Combine(Application.persistentDataPath, "who_broke_it_bans.json");
        }

        public bool IsPlayerBanned(string playerId, out PlayerBanRecord matched)
        {
            matched = null;
            if (string.IsNullOrWhiteSpace(playerId)) return false;
            EnsurePath();
            foreach (var r in db.records)
            {
                if (string.Equals(r.playerId, playerId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matched = r;
                    return true;
                }
            }
            return false;
        }

        public bool IsNameBanned(string playerName, out PlayerBanRecord matched)
        {
            matched = null;
            if (string.IsNullOrWhiteSpace(playerName)) return false;
            foreach (var r in db.records)
            {
                if (string.Equals(r.playerName, playerName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matched = r;
                    return true;
                }
            }
            return false;
        }

        public void BanPlayer(string playerId, string playerName, string reason, string bannedBy = "Admin")
        {
            EnsurePath();
            string cleanId = string.IsNullOrWhiteSpace(playerId) ? $"player_{Guid.NewGuid():N}".Substring(0, 12) : playerId.Trim();
            string cleanName = string.IsNullOrWhiteSpace(playerName) ? cleanId : playerName.Trim();

            if (IsPlayerBanned(cleanId, out PlayerBanRecord existing))
            {
                existing.reason = reason;
                existing.bannedBy = bannedBy;
                existing.bannedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                SaveDatabase();
                OnBanListChanged?.Invoke();
                return;
            }

            PlayerBanRecord record = new PlayerBanRecord
            {
                playerId = cleanId,
                playerName = cleanName,
                reason = string.IsNullOrWhiteSpace(reason) ? "مخالفة قوانين الغرفة" : reason.Trim(),
                bannedBy = bannedBy,
                bannedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };

            db.records.Add(record);
            SaveDatabase();
            Debug.LogWarning($"[PlayerBanManager] Banned player '{cleanName}' ({cleanId}) — Reason: {record.reason}");
            OnPlayerBanned?.Invoke(record);
            OnBanListChanged?.Invoke();
        }

        public bool UnbanPlayer(string playerId)
        {
            EnsurePath();
            int removed = db.records.RemoveAll(r => string.Equals(r.playerId, playerId?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                SaveDatabase();
                Debug.Log($"[PlayerBanManager] Unbanned player ID: {playerId}");
                OnPlayerUnbanned?.Invoke(playerId);
                OnBanListChanged?.Invoke();
                return true;
            }
            return false;
        }

        public bool UnbanByName(string playerName)
        {
            EnsurePath();
            int removed = db.records.RemoveAll(r => string.Equals(r.playerName, playerName?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                SaveDatabase();
                OnPlayerUnbanned?.Invoke(playerName);
                OnBanListChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void ClearAllBans()
        {
            EnsurePath();
            db.records.Clear();
            SaveDatabase();
            OnBanListChanged?.Invoke();
        }

        public void LoadDatabase()
        {
            EnsurePath();
            if (!File.Exists(banFilePath)) { db = new PlayerBanDatabase(); return; }
            try
            {
                string json = File.ReadAllText(banFilePath, Encoding.UTF8);
                db = JsonUtility.FromJson<PlayerBanDatabase>(json) ?? new PlayerBanDatabase();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PlayerBanManager] Failed to load bans: {ex.Message}");
                db = new PlayerBanDatabase();
            }
        }

        public void SaveDatabase()
        {
            EnsurePath();
            try
            {
                string json = JsonUtility.ToJson(db, true);
                File.WriteAllText(banFilePath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PlayerBanManager] Failed to save bans: {ex.Message}");
            }
        }

        public static string DefaultBanFilePath => Path.Combine(Application.persistentDataPath, "who_broke_it_bans.json");
    }
}
