using System;
using System.Collections.Generic;
using UnityEngine;
using PCLockdown.PCBuilding;

namespace PCLockdown.Core
{
    public enum TaskId
    {
        CollectPCParts,          // 1. المستودع
        BuildPC,                 // 2. الورشة
        CollectSetupPeripherals, // 3. الكافتيريا (الشاشة والكيبورد) وغرفة النوم (الماوس)
        AssembleSetup,           // 4. غرفة السيت أب
        InstallOS,               // 5. غرفة السيت أب (0% -> 100%)
        InstallDrivers,          // 6. غرفة السيت أب
        DownloadFiles,           // 7. غرفة التحكم
        UploadFiles,             // 8. غرفة السيرفرات
        RestoreBreaker,          // 9. غرفة السيرفرات
        RefuelGenerator,         // 10. الرصيف الخشبي
        CheckHelipadSignal,      // 11. مهبط الهليكوبتر
        CallEmergencyMeeting     // 12. الطاولة الدائرية
    }

    [Serializable]
    public class GameTaskEntry
    {
        public TaskId id;
        public int number;
        public string titleAr;
        public string roomAr;
        public string descriptionAr;
        public float progress; // 0..1
        public bool isComplete;
        public bool isSabotageable;
    }

    /// <summary>
    /// Tracks all 12 PC PANIC tasks from the design PDF, progress bars, and sabotage interrupts.
    /// </summary>
    public class TaskManager : MonoBehaviour
    {
        public static TaskManager Instance { get; private set; }

        [SerializeField] private List<GameTaskEntry> tasks = new List<GameTaskEntry>();

        private static readonly PCPartType[] BuildParts =
        {
            PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.Cooler,
            PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU
        };
        private static readonly PCPartType[] Peripherals =
        {
            PCPartType.Monitor, PCPartType.Keyboard, PCPartType.Mouse
        };

        private readonly HashSet<PCPartType> collectedParts = new HashSet<PCPartType>();

        public IReadOnlyList<GameTaskEntry> Tasks => tasks;
        public event Action OnTasksChanged;

        public int CompletedCount
        {
            get
            {
                int c = 0;
                foreach (var t in tasks) if (t.isComplete) c++;
                return c;
            }
        }

        // Core win tasks (11 actionable tasks; task 12 is emergency meeting button)
        public int CoreTotalCount => 11;

        public int CoreCompletedCount
        {
            get
            {
                int c = 0;
                foreach (var t in tasks)
                    if (t.id != TaskId.CallEmergencyMeeting && t.isComplete) c++;
                return c;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (tasks.Count == 0) ResetAllTasks();
        }

        public void ResetAllTasks()
        {
            collectedParts.Clear();
            tasks = new List<GameTaskEntry>
            {
                new GameTaskEntry { id = TaskId.CollectPCParts,          number = 1,  titleAr = "جمع قطع البي سي الثمانية", roomAr = "المستودع",          descriptionAr = "Case, Motherboard, CPU, RAM, NVMe, GPU, PSU, AIO Cooler", isSabotageable = true },
                new GameTaskEntry { id = TaskId.BuildPC,                 number = 2,  titleAr = "تركيب الجهاز (PC Build)",  roomAr = "الورشة",            descriptionAr = "ركّب القطع بالترتيب الصحيح على طاولة التجميع",            isSabotageable = true },
                new GameTaskEntry { id = TaskId.CollectSetupPeripherals, number = 3,  titleAr = "جمع ملحقات السيت أب",      roomAr = "الكافتيريا وغرفة النوم", descriptionAr = "الشاشة + الكيبورد الأبيض/البرتقالي + الماوس",             isSabotageable = true },
                new GameTaskEntry { id = TaskId.AssembleSetup,           number = 4,  titleAr = "تجميع السيت أب بالكامل",   roomAr = "غرفة السيت أب",     descriptionAr = "ضع الشاشة والكيبورد والماوس بجانب كيس الـ PC",            isSabotageable = false },
                new GameTaskEntry { id = TaskId.InstallOS,               number = 5,  titleAr = "تثبيت النظام (OS Install)",roomAr = "غرفة السيت أب",     descriptionAr = "تشغيل شريط التثبيت 0% → 100%",                            isSabotageable = true },
                new GameTaskEntry { id = TaskId.InstallDrivers,          number = 6,  titleAr = "تثبيت التعريفات (Drivers)",roomAr = "غرفة السيت أب",     descriptionAr = "تثبيت تعريفات كرت الشاشة والنظام بعد OS",                 isSabotageable = true },
                new GameTaskEntry { id = TaskId.DownloadFiles,           number = 7,  titleAr = "تحميل ملفات النظام",       roomAr = "غرفة التحكم",       descriptionAr = "تحميل الملفات بشريط تقدّم حي",                            isSabotageable = true },
                new GameTaskEntry { id = TaskId.UploadFiles,             number = 8,  titleAr = "إرسال / رفع الملفات",      roomAr = "غرفة السيرفرات",    descriptionAr = "رفع الملفات المحمّلة للسيرفر الرئيسي",                    isSabotageable = true },
                new GameTaskEntry { id = TaskId.RestoreBreaker,          number = 9,  titleAr = "تفعيل قاطع الكهرباء",      roomAr = "غرفة السيرفرات",    descriptionAr = "إعادة تشغيل الكهرباء بعد فصلها من المخرب",                isSabotageable = true },
                new GameTaskEntry { id = TaskId.RefuelGenerator,         number = 10, titleAr = "تعبئة وقود المولّد",       roomAr = "الرصيف الخشبي",     descriptionAr = "ضمان الطاقة الاحتياطية بجوار القارب والرافعة",             isSabotageable = true },
                new GameTaskEntry { id = TaskId.CheckHelipadSignal,      number = 11, titleAr = "التحقق من إشارة المهبط",   roomAr = "مهبط الهليكوبتر",   descriptionAr = "فحص وتنشيط إشارة الإرسال على المهبط (H)",                 isSabotageable = false },
                new GameTaskEntry { id = TaskId.CallEmergencyMeeting,    number = 12, titleAr = "ضغط زر الاجتماع",          roomAr = "الطاولة الدائرية",  descriptionAr = "بدء اجتماع طارئ ومناقشة بالمايك والتصويت",                isSabotageable = false }
            };

            // Power starts on, so the breaker only becomes an open task once someone trips it.
            GameTaskEntry breaker = GetTask(TaskId.RestoreBreaker);
            breaker.progress = 1f;
            breaker.isComplete = true;

            OnTasksChanged?.Invoke();
        }

        public static bool IsBuildPart(PCPartType type) => Array.IndexOf(BuildParts, type) >= 0;

        /// <summary>Counts each part type once, so picking the same part up again adds nothing.</summary>
        public void RegisterCollectedPart(PCPartType type)
        {
            if (!collectedParts.Add(type)) return;
            if (IsBuildPart(type)) SetProgress(TaskId.CollectPCParts, CollectedFraction(BuildParts));
            else if (Array.IndexOf(Peripherals, type) >= 0) SetProgress(TaskId.CollectSetupPeripherals, CollectedFraction(Peripherals));
        }

        private float CollectedFraction(PCPartType[] needed)
        {
            int have = 0;
            foreach (var type in needed) if (collectedParts.Contains(type)) have++;
            return (float)have / needed.Length;
        }

        /// <summary>Returns the unfinished task that must be done before this one, or null.</summary>
        public GameTaskEntry GetMissingPrerequisite(TaskId id)
        {
            TaskId needed;
            switch (id)
            {
                case TaskId.AssembleSetup:  needed = TaskId.CollectSetupPeripherals; break;
                case TaskId.InstallDrivers: needed = TaskId.InstallOS; break;
                case TaskId.UploadFiles:    needed = TaskId.DownloadFiles; break;
                default: return null;
            }
            GameTaskEntry t = GetTask(needed);
            return t != null && !t.isComplete ? t : null;
        }

        public GameTaskEntry GetTask(TaskId id)
        {
            return tasks.Find(t => t.id == id);
        }

        public void SetProgress(TaskId id, float progress01)
        {
            GameTaskEntry t = GetTask(id);
            if (t == null) return;
            t.progress = Mathf.Clamp01(progress01);
            if (t.progress >= 1f) t.isComplete = true;
            OnTasksChanged?.Invoke();

            if (CoreCompletedCount >= CoreTotalCount && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerTechWinByTasks();
            }
        }

        public void CompleteTask(TaskId id)
        {
            SetProgress(id, 1f);
        }

        /// <summary>Progress in whole percent, where 100 means complete.</summary>
        public byte PercentAt(int index)
        {
            GameTaskEntry t = tasks[index];
            return t.isComplete ? (byte)100 : (byte)Mathf.Clamp(Mathf.FloorToInt(t.progress * 100f), 0, 99);
        }

        /// <summary>Shows progress decided by the host, without checking for a win.</summary>
        public void ShowPercent(int index, byte percent)
        {
            if (PercentAt(index) == percent) return;
            tasks[index].progress = percent / 100f;
            tasks[index].isComplete = percent == 100;
            OnTasksChanged?.Invoke();
        }

        public void SabotageTask(TaskId id)
        {
            GameTaskEntry t = GetTask(id);
            if (t == null || !t.isSabotageable) return;
            t.isComplete = false;
            t.progress = 0f;
            OnTasksChanged?.Invoke();
        }
    }
}
