#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using PCLockdown.Moderation;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Unity Editor Admin window to view, add, and REMOVE (unban) player bans anytime.
    /// Menu: Tools -> WHO BROKE IT? -> Manage Player Bans (Admin)
    /// </summary>
    public class PlayerBanWindow : EditorWindow
    {
        private PlayerBanDatabase db = new PlayerBanDatabase();
        private string newPlayerId = "";
        private string newPlayerName = "";
        private string newReason = "مخالفة قوانين الغرفة";
        private Vector2 scroll;

        [MenuItem("Tools/WHO BROKE IT?/Manage Player Bans (Admin)")]
        public static void Open()
        {
            var win = GetWindow<PlayerBanWindow>("WHO BROKE IT? — Bans");
            win.minSize = new Vector2(460, 360);
            win.Load();
        }

        private void OnEnable() => Load();

        private string FilePath => PlayerBanManager.DefaultBanFilePath;

        private void Load()
        {
            if (PlayerBanManager.Instance != null)
            {
                PlayerBanManager.Instance.LoadDatabase();
            }
            if (!File.Exists(FilePath)) { db = new PlayerBanDatabase(); return; }
            try
            {
                db = JsonUtility.FromJson<PlayerBanDatabase>(File.ReadAllText(FilePath, Encoding.UTF8)) ?? new PlayerBanDatabase();
            }
            catch
            {
                db = new PlayerBanDatabase();
            }
        }

        private void Save()
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(db, true), Encoding.UTF8);
            if (PlayerBanManager.Instance != null) PlayerBanManager.Instance.LoadDatabase();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("WHO BROKE IT? — إدارة حظر اللاعبين (Admin)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("الحظر على حساب/اسم اللاعب فقط (ليس باند هاردوير). يمكنك فك الحظر عن أي لاعب بضغطة زر.", MessageType.Info);

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("إضافة حظر لاعب", EditorStyles.boldLabel);
            newPlayerId = EditorGUILayout.TextField("Player ID", newPlayerId);
            newPlayerName = EditorGUILayout.TextField("اسم اللاعب", newPlayerName);
            newReason = EditorGUILayout.TextField("السبب", newReason);
            if (GUILayout.Button("حظر اللاعب (Ban)", GUILayout.Height(26)))
            {
                string id = string.IsNullOrWhiteSpace(newPlayerId) ? $"player_{Guid.NewGuid():N}".Substring(0, 10) : newPlayerId.Trim();
                string nm = string.IsNullOrWhiteSpace(newPlayerName) ? id : newPlayerName.Trim();
                db.records.RemoveAll(r => string.Equals(r.playerId, id, StringComparison.OrdinalIgnoreCase));
                db.records.Add(new PlayerBanRecord
                {
                    playerId = id,
                    playerName = nm,
                    reason = newReason,
                    bannedBy = "Admin",
                    bannedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
                });
                Save();
                newPlayerId = "";
                newPlayerName = "";
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"قائمة المحظورين ({db.records.Count})", EditorStyles.boldLabel);
            if (GUILayout.Button("تحديث", GUILayout.Width(70))) Load();
            if (db.records.Count > 0 && GUILayout.Button("فك الكل", GUILayout.Width(70)))
            {
                if (EditorUtility.DisplayDialog("فك جميع الحظورات", "هل تريدين إزالة الحظر عن كل اللاعبين؟", "نعم", "إلغاء"))
                {
                    db.records.Clear();
                    Save();
                }
            }
            EditorGUILayout.EndHorizontal();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = db.records.Count - 1; i >= 0; i--)
            {
                var r = db.records[i];
                EditorGUILayout.BeginHorizontal("box");
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField($"{r.playerName}  ({r.playerId})", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"السبب: {r.reason}  •  بواسطة: {r.bannedBy}  •  {r.bannedAt}");
                EditorGUILayout.EndVertical();
                if (GUILayout.Button("فك الحظر (Unban)", GUILayout.Width(130), GUILayout.Height(32)))
                {
                    db.records.RemoveAt(i);
                    Save();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
