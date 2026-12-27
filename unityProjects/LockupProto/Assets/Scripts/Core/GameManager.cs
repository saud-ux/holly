using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.Core
{
    public enum GamePhase
    {
        MainMenu,
        Lobby,
        Playing,
        Meeting,
        TechWin,
        SaboteurWin
    }

    /// <summary>
    /// PC PANIC GameManager supporting 16 players, host-selected 1/2/3 Impostors,
    /// 12 tasks, voting/ejection, sabotage/power state, and lobby countdown.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("WHO BROKE IT? Match Settings")]
        [SerializeField] private int maxPlayers = PCPanicConfig.MaxPlayers; // 16
        [SerializeField] private int impostorCount = 2; // 1, 2, or 3
        [SerializeField] private int targetPCsToDeliver = 1;
        [SerializeField] private float lobbyCountdownSeconds = 45f;
        [SerializeField] private float matchDurationSeconds = 540f; // 9 min for 16 players
        [SerializeField] private bool startInMainMenu = true;

        [Header("Runtime State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.MainMenu;
        [SerializeField] private int deliveredPCs = 0;
        [SerializeField] private float remainingTime;
        [SerializeField] private float lobbyTimer;
        [SerializeField] private bool powerOnline = true;
        [SerializeField] private string lastResultMessage = "";

        private List<PlayerSlotInfo> players = new List<PlayerSlotInfo>();

        public int MaxPlayers => maxPlayers;
        public int ImpostorCount => impostorCount;
        public GamePhase CurrentPhase => currentPhase;
        public int DeliveredPCs => deliveredPCs;
        public int TargetPCs => targetPCsToDeliver;
        public float RemainingTime => remainingTime;
        public float LobbyTimer => lobbyTimer;
        public bool PowerOnline => powerOnline;
        public string LastResultMessage => lastResultMessage;
        public IReadOnlyList<PlayerSlotInfo> Players => players;

        public PlayerSlotInfo LocalPlayer => players.Count > 0 ? players[0] : null;

        public event Action<int, int> OnProgressChanged;
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<bool> OnPowerChanged;
        public event Action<float> OnTimerTick;
        public event Action OnRosterChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            impostorCount = Mathf.Clamp(PCPanicConfig.HostImpostorCount, 1, 3);
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
        }

        private void Start()
        {
            remainingTime = matchDurationSeconds;
            lobbyTimer = lobbyCountdownSeconds;
            SetPhase(startInMainMenu ? GamePhase.MainMenu : GamePhase.Lobby);
            OnRosterChanged?.Invoke();
        }

        private void Update()
        {
            if (currentPhase == GamePhase.Lobby)
            {
                if (lobbyTimer > 0f)
                {
                    lobbyTimer = Mathf.Max(0f, lobbyTimer - Time.deltaTime);
                    OnTimerTick?.Invoke(lobbyTimer);
                }
                return;
            }

            if (currentPhase != GamePhase.Playing) return;

            remainingTime -= Time.deltaTime;
            OnTimerTick?.Invoke(Mathf.Max(0f, remainingTime));

            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                lastResultMessage = "انتهى الوقت! فاز المخربون (Impostors).";
                SetPhase(GamePhase.SaboteurWin);
            }
        }

        public void SetImpostorCount(int count)
        {
            impostorCount = Mathf.Clamp(count, 1, 3);
            PCPanicConfig.HostImpostorCount = impostorCount;
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            OnRosterChanged?.Invoke();
        }

        public void EnterLobby()
        {
            lobbyTimer = lobbyCountdownSeconds;
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            SetPhase(GamePhase.Lobby);
            OnRosterChanged?.Invoke();
        }

        public void ReturnToMainMenu()
        {
            SetPhase(GamePhase.MainMenu);
        }

        public void StartMatch()
        {
            deliveredPCs = 0;
            remainingTime = matchDurationSeconds;
            powerOnline = true;
            lastResultMessage = "";
            players = PCPanicConfig.BuildDefault16Roster(impostorCount);
            if (TaskManager.Instance != null) TaskManager.Instance.ResetAllTasks();

            SetPhase(GamePhase.Playing);
            OnProgressChanged?.Invoke(deliveredPCs, targetPCsToDeliver);
            OnPowerChanged?.Invoke(powerOnline);
            OnRosterChanged?.Invoke();
        }

        public void RegisterDeliveredPC(bool containsFaultyPart)
        {
            if (currentPhase != GamePhase.Playing) return;
            if (containsFaultyPart)
            {
                remainingTime = Mathf.Max(0f, remainingTime - 25f);
                lastResultMessage = "تم تركيب جهاز مخرب! (-25 ثانية)";
                return;
            }
            deliveredPCs++;
            OnProgressChanged?.Invoke(deliveredPCs, targetPCsToDeliver);
            TaskManager.Instance?.CompleteTask(TaskId.BuildPC);
            if (deliveredPCs >= targetPCsToDeliver)
            {
                CheckWinConditions();
            }
        }

        public void TriggerTechWinByTasks()
        {
            if (currentPhase != GamePhase.Playing) return;
            lastResultMessage = "أتم التقنيون جميع المهام! فاز فريق التقنيين.";
            SetPhase(GamePhase.TechWin);
        }

        public void SetPowerState(bool isOnline)
        {
            if (powerOnline == isOnline) return;
            powerOnline = isOnline;
            OnPowerChanged?.Invoke(powerOnline);
            if (!isOnline)
                TaskManager.Instance?.SabotageTask(TaskId.RestoreBreaker);
            else
                TaskManager.Instance?.CompleteTask(TaskId.RestoreBreaker);
        }

        public void TriggerEmergencyMeeting()
        {
            if (currentPhase != GamePhase.Playing) return;
            TaskManager.Instance?.CompleteTask(TaskId.CallEmergencyMeeting);
            foreach (var p in players)
            {
                p.votesReceived = 0;
                p.hasVoted = false;
            }
            SetPhase(GamePhase.Meeting);
            OnRosterChanged?.Invoke();
        }

        public string CastVoteAndResolve(int targetSlotIndex)
        {
            if (currentPhase != GamePhase.Meeting) return "";
            if (targetSlotIndex >= 0 && targetSlotIndex < players.Count && players[targetSlotIndex].isAlive)
            {
                PlayerSlotInfo target = players[targetSlotIndex];
                target.isAlive = false;
                string roleAr = target.role == PlayerRole.Impostor ? "مُخرِّب (Impostor)!" : "تقني بريء.";
                lastResultMessage = $"تم التصويت على طرد {target.displayName} ({target.colorNameAr}) — كان {roleAr}";
            }
            else
            {
                lastResultMessage = "تم تخطي التصويت — لم يُطرد أحد.";
            }

            OnRosterChanged?.Invoke();
            if (!CheckWinConditions())
            {
                SetPhase(GamePhase.Playing);
            }
            return lastResultMessage;
        }

        public void ResumeFromMeeting()
        {
            if (currentPhase != GamePhase.Meeting) return;
            SetPhase(GamePhase.Playing);
        }

        private bool CheckWinConditions()
        {
            int aliveTech = 0;
            int aliveImp = 0;
            foreach (var p in players)
            {
                if (!p.isAlive) continue;
                if (p.role == PlayerRole.Impostor) aliveImp++;
                else aliveTech++;
            }

            if (aliveImp == 0)
            {
                lastResultMessage = "تم كشف وطرد جميع المخربين! فاز التقنيون.";
                SetPhase(GamePhase.TechWin);
                return true;
            }
            if (aliveImp >= aliveTech)
            {
                lastResultMessage = "تساوى عدد المخربين مع التقنيين! فاز المخربون.";
                SetPhase(GamePhase.SaboteurWin);
                return true;
            }
            if (TaskManager.Instance != null && TaskManager.Instance.CoreCompletedCount >= TaskManager.Instance.CoreTotalCount)
            {
                lastResultMessage = "أكمل التقنيون كل مهام الـ PC والسيت أب! فاز التقنيون.";
                SetPhase(GamePhase.TechWin);
                return true;
            }
            return false;
        }

        private void SetPhase(GamePhase newPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }
    }
}
