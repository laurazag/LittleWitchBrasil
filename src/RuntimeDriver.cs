using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace LittleWitchBrasil.Runtime
{
    public sealed class RuntimeDriver : MonoBehaviour
    {
        private float nextScan;
        private bool checkedData;
        private void Update()
        {
            if (Plugin.Instance == null) return;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--lwb-test-background") >= 0) Application.runInBackground = true;
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 1f;
            if (!LocalizationSettings.InitializationOperation.IsDone) return;
            Plugin.Instance.RefreshSelectors();
            if (!checkedData && Array.IndexOf(Environment.GetCommandLineArgs(), "--lwb-selftest") >= 0)
            {
                checkedData = true;
                StartCoroutine(Plugin.Instance.RunChecks());
            }
        }
    }
}
