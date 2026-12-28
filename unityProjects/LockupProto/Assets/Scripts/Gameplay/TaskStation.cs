using System;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.Online;

namespace PCLockdown.Gameplay
{
    /// <summary>
    /// Interactive station for PC PANIC timed or instant tasks:
    /// Setup assembly, OS install, Drivers, Download, Upload, Fuel Generator, Helipad Signal.
    /// </summary>
    public class TaskStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private TaskId taskId;
        [SerializeField] private string promptLabel = "[E] Interact";
        [SerializeField] private float durationSeconds = 4f;
        [SerializeField] private bool instantComplete = false;
        [SerializeField] private bool requiresPower = false;
        [SerializeField] private GameObject activeIndicator;
        [SerializeField] private GameObject completedIndicator;

        public TaskId TaskId => taskId;
        public float DurationSeconds => durationSeconds;
        public bool InstantComplete => instantComplete;

        public static event Action<TaskStation> OnTimedTaskRequested;

        public void Configure(TaskId id, string prompt, float duration, bool instant, bool needsPower, GameObject activeLed = null, GameObject doneLed = null)
        {
            taskId = id;
            promptLabel = prompt;
            durationSeconds = duration;
            instantComplete = instant;
            requiresPower = needsPower;
            activeIndicator = activeLed;
            completedIndicator = doneLed;
            RefreshVisuals();
        }

        private void Start()
        {
            RefreshVisuals();
            if (TaskManager.Instance != null)
                TaskManager.Instance.OnTasksChanged += RefreshVisuals;
        }

        private void OnDestroy()
        {
            if (TaskManager.Instance != null)
                TaskManager.Instance.OnTasksChanged -= RefreshVisuals;
        }

        public string GetPrompt()
        {
            if (requiresPower && GameManager.Instance != null && !GameManager.Instance.PowerOnline)
                return "الكهرباء مفصولة — أصلح القاطع أولاً";
            var t = TaskManager.Instance?.GetTask(taskId);
            if (t != null && t.isComplete) return $"مكتمل ✓ — {t.titleAr}";
            var missing = TaskManager.Instance?.GetMissingPrerequisite(taskId);
            if (missing != null) return $"أكمل أولاً: {missing.titleAr}";
            return promptLabel;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Playing) return false;
            if (requiresPower && !GameManager.Instance.PowerOnline) return false;
            var t = TaskManager.Instance?.GetTask(taskId);
            if (t != null && t.isComplete) return false;
            if (TaskManager.Instance?.GetMissingPrerequisite(taskId) != null) return false;
            return true;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (instantComplete)
            {
                TaskManager.Instance?.CompleteTask(taskId);
                RefreshVisuals();
                return;
            }
            // Online, the host runs the timer for whoever is at the station
            if (GameManager.Instance.IsOnline) MatchSync.Instance.BeginTimedTask(this, interactor);
            else ShowTimer();
        }

        /// <summary>Opens the progress window on this device.</summary>
        public void ShowTimer()
        {
            OnTimedTaskRequested?.Invoke(this);
        }

        private void RefreshVisuals()
        {
            var t = TaskManager.Instance?.GetTask(taskId);
            bool done = t != null && t.isComplete;
            if (activeIndicator != null) activeIndicator.SetActive(!done);
            if (completedIndicator != null) completedIndicator.SetActive(done);
        }
    }
}
