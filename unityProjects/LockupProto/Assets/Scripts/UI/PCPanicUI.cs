using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PCLockdown.Core;
using PCLockdown.Environment;
using PCLockdown.Gameplay;
using PCLockdown.Moderation;
using PCLockdown.Online;

namespace PCLockdown.UI
{
    /// <summary>
    /// Full WHO BROKE IT? runtime UI (zero external TMP dependency — uses LegacyRuntime.ttf).
    /// Covers: Main Menu (SERVER LIST / PRIVATE ROOM / SETTINGS / ADMIN BANS), 16-player Elevated Lobby Host Console,
    /// In-Game HUD (12 tasks + [E] prompt + Security Cameras), Timed Task Progress Modal (OS/Drivers/Files),
    /// 16-Player Emergency Meeting & Voting + Moderated Chat, Reversible Player Ban/Unban Panel, and End Screen.
    /// </summary>
    public class PCPanicUI : MonoBehaviour
    {
        [Header("Scene Links")]
        [SerializeField] private PlayerController localPlayer;
        [SerializeField] private PlayerInteractor localInteractor;
        [SerializeField] private ChatModerationGuard chatGuard;
        [SerializeField] private Transform lobbySpawnAnchor;
        [SerializeField] private Transform matchSpawnAnchor;

        private enum SubPanel { None, ServerList, PrivateRoom, Settings, AdminBans }
        private enum SettingsTab { Controls, Graphics, AudioMic }

        private SubPanel activeSub = SubPanel.None;
        private SettingsTab activeSettingsTab = SettingsTab.AudioMic;
        private bool showCameraOverlay = false;

        // Timed task state
        private TaskStation activeTimedTask;
        private float timedElapsed = 0f;

        // Chat & Admin Ban state
        private string chatInput = "";
        private string banNameInput = "";
        private string banReasonInput = "مخالفة قوانين الغرفة";
        private readonly List<string> chatLog = new List<string>
        {
            "[System] مرحباً بكم في WHO BROKE IT? (16 لاعب) — ممنوع الشتم (حظر حساب قابل للإزالة من الهوست)."
        };
        private string joinCodeInput = "";
        private string playerNameInput = "";
        private string toastMsg = "";
        private float toastUntil = 0f;

        // GUI styles
        private GUIStyle titleStyle;
        private GUIStyle headerStyle;
        private GUIStyle bodyStyle;
        private GUIStyle btnStyle;
        private GUIStyle promptStyle;
        private GUIStyle boxStyle;
        private GUIStyle nameTagStyle;
        private bool stylesReady = false;

        public void Configure(PlayerController pc, PlayerInteractor pi, ChatModerationGuard guard, Transform lobbyPt, Transform matchPt)
        {
            localPlayer = pc;
            localInteractor = pi;
            chatGuard = guard;
            lobbySpawnAnchor = lobbyPt;
            matchSpawnAnchor = matchPt;
        }

        private void OnEnable()
        {
            TaskStation.OnTimedTaskRequested += HandleTimedTask;
        }

        private void OnDisable()
        {
            TaskStation.OnTimedTaskRequested -= HandleTimedTask;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GameManager.Instance.OnNotice -= ShowToast;
            }
        }

        private void Start()
        {
            playerNameInput = RoomService.SavedName;
            if (chatGuard == null) chatGuard = Object.FindAnyObjectByType<ChatModerationGuard>();
            if (chatGuard != null)
            {
                chatGuard.OnMessageApproved.AddListener(m => chatLog.Add($"[Chat] أنت: {m}"));
                chatGuard.OnMessageBlocked.AddListener(err => { chatLog.Add($"[Moderation] {err}"); ShowToast(err); });
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GameManager.Instance.OnNotice -= ShowToast;
                GameManager.Instance.OnNotice += ShowToast;
            }
        }

        private void Update()
        {
            if (activeTimedTask != null)
            {
                GameTaskEntry task = TaskManager.Instance.GetTask(activeTimedTask.TaskId);
                // Online, the host runs the timer and this window only follows it
                if (!GameManager.Instance.IsOnline)
                {
                    timedElapsed += Time.deltaTime;
                    TaskManager.Instance.SetProgress(activeTimedTask.TaskId, Mathf.Clamp01(timedElapsed / Mathf.Max(0.5f, activeTimedTask.DurationSeconds)));
                }
                if (task.isComplete)
                {
                    ShowToast($"اكتملت المهمة: {task.titleAr}");
                    activeTimedTask = null;
                    timedElapsed = 0f;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (activeTimedTask != null) CancelTimedTask();
                else if (activeSub != SubPanel.None) activeSub = SubPanel.None;
                else if (showCameraOverlay) showCameraOverlay = false;
                else if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Playing) activeSub = SubPanel.Settings;
            }
        }

        private void HandleTimedTask(TaskStation station)
        {
            if (station == null) return;
            activeTimedTask = station;
            timedElapsed = 0f;
        }

        private void CancelTimedTask()
        {
            if (GameManager.Instance.IsOnline) MatchSync.Instance.RequestCancelTimedTask();
            activeTimedTask = null;
            timedElapsed = 0f;
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            activeSub = SubPanel.None;
            activeTimedTask = null;
            showCameraOverlay = false;

            if (localPlayer != null)
            {
                GameManager gm = GameManager.Instance;
                // In an online lobby everyone has their own spot, which CrewLineup knows
                if (phase == GamePhase.Lobby && lobbySpawnAnchor != null && !gm.IsOnline)
                    localPlayer.Teleport(lobbySpawnAnchor.position, lobbySpawnAnchor.rotation);
                else if (phase == GamePhase.Playing && matchSpawnAnchor != null)
                {
                    Vector3 offset = gm.IsOnline ? matchSpawnAnchor.rotation * PCPanicConfig.MatchSpawnOffset(gm.LocalPlayer.slotIndex) : Vector3.zero;
                    localPlayer.Teleport(matchSpawnAnchor.position + offset, matchSpawnAnchor.rotation);
                }
            }
        }

        private void ShowToast(string msg)
        {
            toastMsg = msg;
            toastUntil = Time.time + 3.5f;
        }

        private void InitStyles()
        {
            if (stylesReady) return;
            stylesReady = true;

            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            titleStyle.normal.textColor = new Color(0.92f, 0.97f, 1f);

            headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            headerStyle.normal.textColor = new Color(0.45f, 0.86f, 1f);

            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            bodyStyle.normal.textColor = new Color(0.92f, 0.95f, 0.98f);

            btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, padding = new RectOffset(14, 14, 8, 8) };
            btnStyle.normal.textColor = Color.white;

            promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            promptStyle.normal.textColor = new Color(0.98f, 0.92f, 0.42f);

            boxStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(14, 14, 12, 12) };

            nameTagStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            nameTagStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            InitStyles();
            if (GameManager.Instance == null) return;

            GamePhase phase = GameManager.Instance.CurrentPhase;

            switch (phase)
            {
                case GamePhase.MainMenu:
                    DrawMainMenu();
                    break;
                case GamePhase.Lobby:
                    DrawLobbyHUD();
                    break;
                case GamePhase.Playing:
                    DrawPlayingHUD();
                    break;
                case GamePhase.Meeting:
                    DrawMeetingUI();
                    break;
                case GamePhase.TechWin:
                case GamePhase.SaboteurWin:
                    DrawEndScreen(phase == GamePhase.TechWin);
                    break;
            }

            if (activeSub != SubPanel.None) DrawSubPanel();
            if (Time.time < toastUntil && !string.IsNullOrEmpty(toastMsg))
            {
                Rect tr = new Rect(Screen.width * 0.5f - 230, 18, 460, 42);
                GUI.color = new Color(0.06f, 0.12f, 0.20f, 0.94f);
                GUI.Box(tr, "", boxStyle);
                GUI.color = Color.white;
                GUI.Label(tr, toastMsg, promptStyle);
            }
        }

        private void DrawMainMenu()
        {
            // Dark frosted left sidebar matching PDF Page 1
            GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.84f);
            GUI.Box(new Rect(36, 36, 360, Screen.height - 72), "", boxStyle);
            GUI.color = Color.white;

            GUI.Label(new Rect(60, 62, 320, 56), $"{PCPanicConfig.GameTitle}", titleStyle);
            GUI.Label(new Rect(62, 118, 320, 38), "16-Player Ocean Research Lab • PC Building & Social Deduction", bodyStyle);

            float y = 185;
            // Starting practice while a room is opening would pull the player out of it
            GUI.enabled = RoomService.Instance.State == RoomState.Offline;
            if (GUI.Button(new Rect(62, y, 306, 48), "PRACTICE (OFFLINE)", btnStyle))
                GameManager.Instance.EnterLobby();
            GUI.enabled = true;
            y += 62;
            if (GUI.Button(new Rect(62, y, 306, 46), "SERVER LIST", btnStyle))
                activeSub = SubPanel.ServerList;
            y += 58;
            if (GUI.Button(new Rect(62, y, 306, 46), "PRIVATE ROOM", btnStyle))
                activeSub = SubPanel.PrivateRoom;
            y += 58;
            if (GUI.Button(new Rect(62, y, 306, 46), "SETTINGS", btnStyle))
                activeSub = SubPanel.Settings;
            y += 58;
            if (GUI.Button(new Rect(62, y, 306, 42), "ADMIN / BANS (فك الحظر)", btnStyle))
                activeSub = SubPanel.AdminBans;

            // Quick category pills matching PDF Page 1
            y += 56;
            if (GUI.Button(new Rect(62, y, 98, 34), "CONTROLS")) { activeSettingsTab = SettingsTab.Controls; activeSub = SubPanel.Settings; }
            if (GUI.Button(new Rect(166, y, 98, 34), "GRAPHICS")) { activeSettingsTab = SettingsTab.Graphics; activeSub = SubPanel.Settings; }
            if (GUI.Button(new Rect(270, y, 98, 34), "AUDIO & MIC")) { activeSettingsTab = SettingsTab.AudioMic; activeSub = SubPanel.Settings; }

            GUI.Label(new Rect(62, Screen.height - 86, 260, 40), $"{PCPanicConfig.Version}\nPress ESC to Quit", bodyStyle);
        }

        private void DrawLobbyHUD()
        {
            var gm = GameManager.Instance;
            if (gm.IsOnline)
            {
                DrawOnlineLobbyHUD(gm);
                return;
            }
            int secs = Mathf.CeilToInt(gm.LobbyTimer);

            // Top countdown display matching PDF Page 4 ("MATCH STARTING IN 0:45")
            Rect cr = new Rect(Screen.width * 0.5f - 170, 18, 340, 74);
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.90f);
            GUI.Box(cr, "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(cr.x + 12, cr.y + 8, 316, 26), "MATCH STARTING IN", headerStyle);
            GUI.Label(new Rect(cr.x + 12, cr.y + 34, 316, 32), $"0:{secs:00}   |   Players: {gm.Players.Count}/{gm.MaxPlayers}   |   PRACTICE", bodyStyle);

            // Host Console on right
            Rect hr = new Rect(Screen.width - 310, 110, 290, 272);
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.92f);
            GUI.Box(hr, "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(hr.x + 16, hr.y + 12, 260, 26), "HOST CONSOLE (LOBBY)", headerStyle);
            GUI.Label(new Rect(hr.x + 16, hr.y + 44, 260, 24), $"Impostors Count: {gm.ImpostorCount}", bodyStyle);

            DrawImpostorButtons(gm, hr.x + 16, hr.y + 72);
            GUI.backgroundColor = new Color(0.16f, 0.72f, 0.36f);
            if (GUI.Button(new Rect(hr.x + 16, hr.y + 126, 256, 46), "START MATCH", btnStyle))
                gm.StartMatch();
            GUI.backgroundColor = Color.white;

            if (GUI.Button(new Rect(hr.x + 16, hr.y + 184, 122, 34), "SETTINGS")) activeSub = SubPanel.Settings;
            if (GUI.Button(new Rect(hr.x + 150, hr.y + 184, 122, 34), "BANS (Admin)")) activeSub = SubPanel.AdminBans;
            if (GUI.Button(new Rect(hr.x + 16, hr.y + 224, 256, 30), "MAIN MENU")) gm.ReturnToMainMenu();
        }

        private void DrawNameTags(GameManager gm)
        {
            Camera view = localPlayer != null ? localPlayer.ViewCamera : null;
            if (view == null) return;
            foreach (PlayerSlotInfo player in gm.Players)
            {
                OnlinePlayer other = player.isLocalPlayer ? null : OnlinePlayer.FindClient(player.clientId);
                if (other == null) continue;
                Vector3 aboveHead = other.transform.position + Vector3.up * 2.0f;
                Vector3 onScreen = view.WorldToScreenPoint(aboveHead);
                // Names must not give players away through walls
                bool isHidden = Physics.Linecast(view.transform.position, aboveHead, ~0, QueryTriggerInteraction.Ignore);
                if (onScreen.z <= 0f || isHidden) continue;

                Rect tag = new Rect(onScreen.x - 100, Screen.height - onScreen.y - 24, 200, 24);
                GUI.color = Color.black;
                GUI.Label(new Rect(tag.x + 1, tag.y + 1, tag.width, tag.height), player.displayName, nameTagStyle);
                GUI.color = IsFellowImpostor(gm, player) ? new Color(1f, 0.45f, 0.40f) : Color.white;
                GUI.Label(tag, player.displayName, nameTagStyle);
                GUI.color = Color.white;
            }
        }

        private static bool IsFellowImpostor(GameManager gm, PlayerSlotInfo player)
        {
            return !player.isLocalPlayer && player.role == PlayerRole.Impostor && gm.LocalPlayer != null && gm.LocalPlayer.role == PlayerRole.Impostor;
        }

        /// <summary>Tells an impostor in an online match who is on their side.</summary>
        private void DrawFellowImpostors(GameManager gm)
        {
            string names = "";
            foreach (PlayerSlotInfo player in gm.Players)
            {
                if (IsFellowImpostor(gm, player)) names += (names.Length > 0 ? "، " : "") + player.displayName;
            }
            if (names.Length == 0) return;
            GUI.color = new Color(0.30f, 0.07f, 0.07f, 0.88f);
            GUI.Box(new Rect(14, 176, 330, 40), "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(28, 185, 306, 24), $"المخربين معك: {names}", bodyStyle);
        }

        private void DrawImpostorButtons(GameManager gm, float x, float y)
        {
            for (int i = 1; i <= 3; i++)
            {
                GUI.backgroundColor = gm.ImpostorCount == i ? new Color(0.92f, 0.28f, 0.22f) : Color.gray;
                if (GUI.Button(new Rect(x + (i - 1) * 86, y, 78, 34), $"{i} Imp"))
                    gm.SetImpostorCount(i);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawOnlineLobbyHUD(GameManager gm)
        {
            RoomService room = RoomService.Instance;
            DrawNameTags(gm);

            Rect cr = new Rect(Screen.width * 0.5f - 170, 18, 340, 92);
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.90f);
            GUI.Box(cr, "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(cr.x + 16, cr.y + 8, 200, 26), "ROOM CODE", headerStyle);
            GUI.Label(new Rect(cr.x + 16, cr.y + 32, 230, 54), room.Code, titleStyle);
            if (GUI.Button(new Rect(cr.x + 248, cr.y + 42, 76, 34), "COPY"))
            {
                GUIUtility.systemCopyBuffer = room.Code;
                ShowToast("انتسخ الكود. أرسله لأصحابك.");
            }

            Rect pr = new Rect(20, 110, 290, 52 + gm.MaxPlayers * 23);
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.92f);
            GUI.Box(pr, "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(pr.x + 16, pr.y + 10, 260, 26), $"PLAYERS ({gm.Players.Count}/{gm.MaxPlayers})", headerStyle);
            for (int i = 0; i < gm.Players.Count; i++)
            {
                PlayerSlotInfo player = gm.Players[i];
                float y = pr.y + 42 + i * 23;
                GUI.color = player.outfitColor;
                GUI.DrawTexture(new Rect(pr.x + 16, y + 4, 14, 14), Texture2D.whiteTexture);
                GUI.color = Color.white;
                string tags = (room.Members[i].isHost ? "  [HOST]" : "") + (player.isLocalPlayer ? "  (أنت)" : "");
                GUI.Label(new Rect(pr.x + 40, y, 240, 22), player.displayName + tags, bodyStyle);
            }

            Rect hr = new Rect(Screen.width - 310, 110, 290, 246);
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.92f);
            GUI.Box(hr, "", boxStyle);
            GUI.color = Color.white;
            if (room.IsHost)
            {
                GUI.Label(new Rect(hr.x + 16, hr.y + 12, 260, 26), "HOST CONSOLE (LOBBY)", headerStyle);
                GUI.Label(new Rect(hr.x + 16, hr.y + 40, 260, 24), $"Impostors Count: {gm.ImpostorCount}", bodyStyle);
                DrawImpostorButtons(gm, hr.x + 16, hr.y + 66);
                bool canStart = gm.Players.Count >= GameManager.MinOnlinePlayers;
                GUI.enabled = canStart;
                GUI.backgroundColor = new Color(0.16f, 0.72f, 0.36f);
                if (GUI.Button(new Rect(hr.x + 16, hr.y + 108, 256, 40), canStart ? "START MATCH" : "بانتظار لاعب ثاني", btnStyle))
                    gm.StartMatch();
                GUI.backgroundColor = Color.white;
                GUI.enabled = true;
            }
            else
            {
                GUI.Label(new Rect(hr.x + 16, hr.y + 12, 260, 26), "WAITING FOR HOST", headerStyle);
                GUI.Label(new Rect(hr.x + 16, hr.y + 44, 258, 40), "الهوست هو اللي يبدأ المباراة.", bodyStyle);
            }
            if (GUI.Button(new Rect(hr.x + 16, hr.y + 158, 256, 30), "SETTINGS")) activeSub = SubPanel.Settings;
            if (GUI.Button(new Rect(hr.x + 16, hr.y + 196, 256, 34), room.IsHost ? "CLOSE ROOM" : "LEAVE ROOM", btnStyle))
                _ = room.LeaveRoomAsync();
        }

        private void DrawPlayingHUD()
        {
            var gm = GameManager.Instance;
            int min = Mathf.FloorToInt(gm.RemainingTime / 60f);
            int sec = Mathf.FloorToInt(gm.RemainingTime % 60f);
            string roleStr = gm.LocalPlayer != null && gm.LocalPlayer.role == PlayerRole.Impostor ? "IMPOSTOR (Saboteur)" : "TECHNICIAN";
            int aliveCount = 0;
            foreach (var p in gm.Players) if (p.isAlive) aliveCount++;
            if (gm.IsOnline)
            {
                DrawNameTags(gm);
                DrawFellowImpostors(gm);
            }

            // Top-left status bar
            GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.86f);
            GUI.Box(new Rect(14, 14, 330, 156), "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(28, 22, 300, 26), PCPanicConfig.GameTitle, headerStyle);
            GUI.color = gm.LocalPlayer != null && gm.LocalPlayer.role == PlayerRole.Impostor ? new Color(1f, 0.45f, 0.40f) : new Color(0.50f, 1f, 0.62f);
            GUI.Label(new Rect(28, 48, 300, 22), $"Role: {roleStr}", bodyStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(28, 70, 300, 22), $"Time: {min:00}:{sec:00}   |   Alive: {aliveCount}/{gm.Players.Count}", bodyStyle);
            GUI.Label(new Rect(28, 92, 300, 22), $"Power: {(gm.PowerOnline ? "ONLINE" : "OFFLINE (Fix Breaker!)")}   |   Mic: {Mathf.RoundToInt(PCPanicConfig.ProximityVoiceMeters)}m", bodyStyle);
            GUI.Label(new Rect(28, 114, 300, 42), "WASD Move • RMB Look • [V] Cam • [E] Use • [Q] Drop", bodyStyle);

            // Top-right 12 tasks tracker
            if (TaskManager.Instance != null)
            {
                Rect tr = new Rect(Screen.width - 332, 14, 318, 326);
                GUI.color = new Color(0.05f, 0.11f, 0.19f, 0.84f);
                GUI.Box(tr, "", boxStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(tr.x + 12, tr.y + 8, 294, 24), $"TASKS ({TaskManager.Instance.CoreCompletedCount}/{TaskManager.Instance.CoreTotalCount})", headerStyle);

                float ty = tr.y + 36;
                foreach (var t in TaskManager.Instance.Tasks)
                {
                    string mark = t.isComplete ? "[✓]" : (t.progress > 0f ? $"[{Mathf.RoundToInt(t.progress * 100)}%]" : "[ ]");
                    GUI.Label(new Rect(tr.x + 12, ty, 296, 21), $"{mark} {t.number}. {t.titleAr} ({t.roomAr})", bodyStyle);
                    ty += 22;
                }
            }

            // Bottom quick buttons
            if (GUI.Button(new Rect(14, Screen.height - 52, 118, 36), showCameraOverlay ? "CLOSE CAM" : "CAMERAS"))
                showCameraOverlay = !showCameraOverlay;
            if (GUI.Button(new Rect(140, Screen.height - 52, 108, 36), "SETTINGS"))
                activeSub = SubPanel.Settings;
            if (GUI.Button(new Rect(256, Screen.height - 52, 126, 36), "ADMIN / BANS"))
                activeSub = SubPanel.AdminBans;

            if (gm.IsLocalPlayerEjected)
            {
                Rect er = new Rect(Screen.width * 0.5f - 210, Screen.height - 116, 420, 44);
                GUI.Box(er, "أنت خارج الجولة — مشاهدة فقط", promptStyle);
                if (GUI.Button(new Rect(390, Screen.height - 52, 140, 36), "LEAVE TO LOBBY"))
                    gm.EnterLobby();
            }

            // Context interaction prompt (e.g., "INSTALL GPU [E]" matching PDF Page 6)
            if (localInteractor != null && !string.IsNullOrEmpty(localInteractor.CurrentPrompt))
            {
                Rect pr = new Rect(Screen.width * 0.5f - 190, Screen.height - 116, 380, 44);
                GUI.color = new Color(0.04f, 0.09f, 0.15f, 0.90f);
                GUI.Box(pr, "", boxStyle);
                GUI.color = Color.white;
                GUI.Label(pr, localInteractor.CurrentPrompt, promptStyle);
            }

            // Security camera feed switcher overlay
            if (showCameraOverlay && SecurityCameraRig.Instance != null)
            {
                Rect camRect = new Rect(Screen.width * 0.5f - 200, 74, 400, 86);
                GUI.color = new Color(0.03f, 0.08f, 0.14f, 0.92f);
                GUI.Box(camRect, "", boxStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(camRect.x + 16, camRect.y + 10, 368, 26), $"SECURITY CAM: {SecurityCameraRig.Instance.CurrentLabel}", headerStyle);
                if (GUI.Button(new Rect(camRect.x + 16, camRect.y + 42, 100, 30), "< PREV")) SecurityCameraRig.Instance.PrevCamera();
                if (GUI.Button(new Rect(camRect.x + 284, camRect.y + 42, 100, 30), "NEXT >")) SecurityCameraRig.Instance.NextCamera();
            }

            // Timed task overlay (OS Install / Drivers / Download / Upload / Fuel)
            if (activeTimedTask != null)
            {
                var task = TaskManager.Instance?.GetTask(activeTimedTask.TaskId);
                float pct = task != null ? task.progress : 0f;
                Rect mr = new Rect(Screen.width * 0.5f - 210, Screen.height * 0.5f - 75, 420, 150);
                GUI.color = new Color(0.04f, 0.10f, 0.18f, 0.96f);
                GUI.Box(mr, "", boxStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(mr.x + 20, mr.y + 14, 380, 28), task != null ? task.titleAr : "Task In Progress", headerStyle);
                GUI.Box(new Rect(mr.x + 20, mr.y + 54, 380, 28), "");
                GUI.color = new Color(0.18f, 0.80f, 0.98f);
                GUI.DrawTexture(new Rect(mr.x + 22, mr.y + 56, 376 * pct, 24), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(mr.x + 20, mr.y + 88, 200, 24), $"{Mathf.RoundToInt(pct * 100)}% Completed", bodyStyle);
                if (GUI.Button(new Rect(mr.x + 280, mr.y + 98, 120, 34), "CANCEL")) CancelTimedTask();
            }
        }

        private void DrawMeetingUI()
        {
            var gm = GameManager.Instance;
            Rect r = new Rect(Screen.width * 0.5f - 460, Screen.height * 0.5f - 280, 920, 560);
            GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.96f);
            GUI.Box(r, "", boxStyle);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x + 24, r.y + 14, 600, 34), "EMERGENCY MEETING & VOTING (16 PLAYERS)", headerStyle);
            GUI.Label(new Rect(r.x + 24, r.y + 44, 600, 22), "اختاري مشتبهاً للتصويت وطرده أو تخطي التصويت — المايك مفتوح للجميع أثناء الاجتماع.", bodyStyle);

            int aliveVoters = 0;
            int votesIn = 0;
            foreach (var p in gm.Players)
            {
                if (!p.isAlive) continue;
                aliveVoters++;
                if (p.hasVoted) votesIn++;
            }
            GUI.Label(new Rect(r.x + 640, r.y + 14, 260, 34), $"{Mathf.CeilToInt(gm.MeetingTimer)}s   |   {votesIn}/{aliveVoters} voted", headerStyle);

            PlayerSlotInfo me = gm.LocalPlayer;
            bool canVote = me != null && me.isAlive && !me.hasVoted;

            // 16 player voting grid (4 columns x 4 rows)
            for (int i = 0; i < gm.Players.Count && i < 16; i++)
            {
                var p = gm.Players[i];
                int col = i % 4;
                int row = i / 4;
                float px = r.x + 24 + col * 218;
                float py = r.y + 80 + row * 68;

                GUI.color = p.isAlive ? p.outfitColor : Color.gray;
                GUI.Box(new Rect(px, py, 208, 58), "");
                GUI.color = Color.white;
                GUI.Label(new Rect(px + 8, py + 4, 192, 22), $"{(p.isAlive && p.hasVoted ? "✓ " : "")}{p.displayName} ({p.colorNameAr})", bodyStyle);

                if (p.isAlive)
                {
                    GUI.enabled = canVote;
                    if (GUI.Button(new Rect(px + 8, py + 28, 192, 24), "VOTE"))
                    {
                        canVote = false;
                        gm.CastVote(me.slotIndex, p.slotIndex);
                    }
                    GUI.enabled = true;
                }
                else
                {
                    GUI.Label(new Rect(px + 8, py + 28, 192, 22), "مطرود / خارج الجولة", bodyStyle);
                }
            }

            // Moderated Chat box (bottom of meeting modal)
            float cy = r.y + 362;
            GUI.Box(new Rect(r.x + 24, cy, 620, 128), "");
            int start = Mathf.Max(0, chatLog.Count - 5);
            float ly = cy + 6;
            for (int i = start; i < chatLog.Count; i++)
            {
                GUI.Label(new Rect(r.x + 34, ly, 600, 22), chatLog[i], bodyStyle);
                ly += 22;
            }
            chatInput = GUI.TextField(new Rect(r.x + 24, cy + 136, 490, 34), chatInput);
            if (GUI.Button(new Rect(r.x + 524, cy + 136, 120, 34), "SEND") && !string.IsNullOrWhiteSpace(chatInput))
            {
                if (chatGuard != null) chatGuard.ValidateAndSendMessage(chatInput);
                else chatLog.Add($"[Chat] أنت: {chatInput}");
                chatInput = "";
            }

            GUI.enabled = canVote;
            if (GUI.Button(new Rect(r.x + 670, cy + 16, 222, 48), "SKIP VOTE", btnStyle))
                gm.CastVote(me.slotIndex, GameManager.SkipVote);
            GUI.enabled = true;
            if (!canVote)
                GUI.Label(new Rect(r.x + 670, cy + 78, 222, 42), me != null && me.isAlive ? "تم تسجيل صوتك، بانتظار الباقين" : "أنت خارج الجولة", bodyStyle);
        }

        private void DrawEndScreen(bool techWon)
        {
            Rect r = new Rect(Screen.width * 0.5f - 280, Screen.height * 0.5f - 140, 560, 280);
            GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.96f);
            GUI.Box(r, "", boxStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 24, r.y + 28, 512, 42), techWon ? "TECHNICIANS WIN!" : "IMPOSTORS WIN!", titleStyle);
            GUI.Label(new Rect(r.x + 24, r.y + 84, 512, 60), GameManager.Instance.LastResultMessage, bodyStyle);
            GameManager gm = GameManager.Instance;
            Rect left = new Rect(r.x + 24, r.y + 190, 240, 48);
            Rect right = new Rect(r.x + 296, r.y + 190, 240, 48);
            if (gm.IsOnline)
            {
                if (!gm.IsAuthority) GUI.Label(left, "بانتظار الهوست يرجّعكم للوبي.", bodyStyle);
                else if (GUI.Button(left, "BACK TO LOBBY", btnStyle)) gm.ReturnToOnlineLobby();
                if (GUI.Button(right, gm.IsAuthority ? "CLOSE ROOM" : "LEAVE ROOM", btnStyle)) _ = RoomService.Instance.LeaveRoomAsync();
                return;
            }
            if (GUI.Button(left, "BACK TO LOBBY", btnStyle))
                gm.EnterLobby();
            if (GUI.Button(right, "MAIN MENU", btnStyle))
                gm.ReturnToMainMenu();
        }

        private void DrawSubPanel()
        {
            Rect r = new Rect(Screen.width * 0.5f - 250, Screen.height * 0.5f - 190, 500, 380);
            GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.96f);
            GUI.Box(r, "", boxStyle);
            GUI.color = Color.white;

            if (GUI.Button(new Rect(r.x + 448, r.y + 10, 38, 30), "X")) activeSub = SubPanel.None;

            if (activeSub == SubPanel.ServerList)
            {
                GUI.Label(new Rect(r.x + 20, r.y + 14, 380, 28), "SERVER LIST (Public Rooms)", headerStyle);
                GUI.Label(new Rect(r.x + 20, r.y + 62, 460, 50), "ما فيه غرف عامة حاليًا. العب مع أصحابك بكود من PRIVATE ROOM.", bodyStyle);
            }
            else if (activeSub == SubPanel.PrivateRoom)
            {
                RoomService room = RoomService.Instance;
                GUI.Label(new Rect(r.x + 20, r.y + 14, 380, 28), "PRIVATE ROOM", headerStyle);

                GUI.enabled = room.State == RoomState.Offline;
                GUI.Label(new Rect(r.x + 20, r.y + 56, 460, 24), "اسمك في اللعبة:", bodyStyle);
                playerNameInput = GUI.TextField(new Rect(r.x + 20, r.y + 82, 460, 34), playerNameInput, RoomService.MaxNameLength);
                if (GUI.Button(new Rect(r.x + 20, r.y + 130, 460, 44), "CREATE ROOM", btnStyle))
                    _ = room.CreateRoomAsync(playerNameInput);

                GUI.Label(new Rect(r.x + 20, r.y + 196, 460, 24), "أو ادخل بكود من صاحبك:", bodyStyle);
                joinCodeInput = GUI.TextField(new Rect(r.x + 20, r.y + 222, 300, 40), joinCodeInput, 12);
                if (GUI.Button(new Rect(r.x + 330, r.y + 222, 150, 40), "JOIN", btnStyle))
                    _ = room.JoinRoomAsync(joinCodeInput, playerNameInput);
                GUI.enabled = true;

                GUI.color = room.State == RoomState.Offline ? new Color(1f, 0.55f, 0.48f) : Color.white;
                string status = room.State == RoomState.Connecting ? "جاري الاتصال..."
                    : room.State == RoomState.Leaving ? "جاري الخروج من الغرفة..."
                    : room.LastError;
                GUI.Label(new Rect(r.x + 20, r.y + 284, 460, 60), status, bodyStyle);
                GUI.color = Color.white;
            }
            else if (activeSub == SubPanel.Settings)
            {
                GUI.Label(new Rect(r.x + 20, r.y + 14, 360, 28), "SETTINGS", headerStyle);
                if (GUI.Button(new Rect(r.x + 20, r.y + 52, 146, 32), "CONTROLS")) activeSettingsTab = SettingsTab.Controls;
                if (GUI.Button(new Rect(r.x + 176, r.y + 52, 146, 32), "GRAPHICS")) activeSettingsTab = SettingsTab.Graphics;
                if (GUI.Button(new Rect(r.x + 332, r.y + 52, 148, 32), "AUDIO & MIC")) activeSettingsTab = SettingsTab.AudioMic;

                float sy = r.y + 104;
                if (activeSettingsTab == SettingsTab.Controls)
                {
                    GUI.Label(new Rect(r.x + 20, sy, 440, 24), $"Mouse Sensitivity: {PCPanicConfig.MouseSensitivity:0.0}", bodyStyle);
                    PCPanicConfig.MouseSensitivity = GUI.HorizontalSlider(new Rect(r.x + 20, sy + 28, 440, 22), PCPanicConfig.MouseSensitivity, 0.5f, 5f);
                    GUI.Label(new Rect(r.x + 20, sy + 72, 440, 120), "WASD — Move\nHold Right Mouse — Look (First-Person)\nV — Switch First-Person / Isometric Camera\nE — Interact / Pick Up / Install\nQ — Drop Held Part\nESC — Settings / Close Overlay", bodyStyle);
                }
                else if (activeSettingsTab == SettingsTab.Graphics)
                {
                    GUI.Label(new Rect(r.x + 20, sy, 440, 24), "Quality Preset:", bodyStyle);
                    string[] qs = { "LOW", "MEDIUM", "HIGH" };
                    for (int i = 0; i < qs.Length; i++)
                    {
                        if (GUI.Button(new Rect(r.x + 20 + i * 150, sy + 34, 138, 38), qs[i]))
                        {
                            PCPanicConfig.QualityPreset = i;
                            QualitySettings.SetQualityLevel(Mathf.Min(i, QualitySettings.names.Length - 1));
                            ShowToast($"Graphics: {qs[i]}");
                        }
                    }
                }
                else
                {
                    GUI.Label(new Rect(r.x + 20, sy, 440, 24), $"Master Volume: {Mathf.RoundToInt(PCPanicConfig.MasterVolume * 100)}%", bodyStyle);
                    PCPanicConfig.MasterVolume = GUI.HorizontalSlider(new Rect(r.x + 20, sy + 28, 440, 22), PCPanicConfig.MasterVolume, 0f, 1f);
                    AudioListener.volume = PCPanicConfig.MasterVolume;

                    GUI.Label(new Rect(r.x + 20, sy + 74, 440, 24), $"Proximity Voice Range: {Mathf.RoundToInt(PCPanicConfig.ProximityVoiceMeters)} m  (4m – 35m)", bodyStyle);
                    float range = GUI.HorizontalSlider(new Rect(r.x + 20, sy + 104, 440, 22), PCPanicConfig.ProximityVoiceMeters, 4f, 35f);
                    PCPanicConfig.ProximityVoiceMeters = range;
                    ProximityVoiceManager.Instance?.SetMaxHearingDistance(range);
                    GUI.Label(new Rect(r.x + 20, sy + 140, 440, 48), "صوت ثلاثي الأبعاد (Linear 3D Audio): أي لاعب أبعد من المسافة المحددة يختفي صوته تماماً.", bodyStyle);
                }
            }
            else if (activeSub == SubPanel.AdminBans)
            {
                var bm = PlayerBanManager.Instance;
                GUI.Label(new Rect(r.x + 20, r.y + 14, 400, 28), "ADMIN / PLAYER BANS (قابل للإزالة)", headerStyle);
                GUI.Label(new Rect(r.x + 20, r.y + 44, 460, 24), "حظر حساب/اسم اللاعب فقط (ليس باند هاردوير). اضغطي UNBAN لفك الحظر.", bodyStyle);

                banNameInput = GUI.TextField(new Rect(r.x + 20, r.y + 76, 175, 30), banNameInput);
                banReasonInput = GUI.TextField(new Rect(r.x + 202, r.y + 76, 175, 30), banReasonInput);
                if (GUI.Button(new Rect(r.x + 384, r.y + 76, 96, 30), "BAN"))
                {
                    if (bm != null && !string.IsNullOrWhiteSpace(banNameInput))
                    {
                        string pid = banNameInput.Trim().ToLowerInvariant().Replace(" ", "_");
                        bm.BanPlayer(pid, banNameInput.Trim(), banReasonInput, "Host");
                        ShowToast($"تم حظر {banNameInput.Trim()}");
                        banNameInput = "";
                    }
                }

                float by = r.y + 120;
                if (bm == null || bm.BannedPlayers.Count == 0)
                {
                    GUI.Label(new Rect(r.x + 20, by + 20, 460, 30), "لا يوجد لاعبون محظورون حالياً.", bodyStyle);
                }
                else
                {
                    int shown = 0;
                    for (int i = bm.BannedPlayers.Count - 1; i >= 0 && shown < 5; i--, shown++)
                    {
                        var rec = bm.BannedPlayers[i];
                        GUI.Box(new Rect(r.x + 20, by, 460, 42), "");
                        GUI.Label(new Rect(r.x + 28, by + 4, 320, 34), $"{rec.playerName} — {rec.reason} ({rec.bannedAt})", bodyStyle);
                        if (GUI.Button(new Rect(r.x + 362, by + 6, 110, 30), "UNBAN"))
                        {
                            bm.UnbanPlayer(rec.playerId);
                            ShowToast($"تم فك الحظر عن {rec.playerName}");
                            break;
                        }
                        by += 48;
                    }
                }
            }
        }
    }
}
