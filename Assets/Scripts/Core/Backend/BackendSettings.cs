using System;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 게임 서버 설정 (Assets/Resources/Settings/backend.json).
    ///   mode = "local" : 지금처럼 서버 없이 폰 안에서만 해요 (기본값).
    ///   mode = "ugs"   : Unity Gaming Services 서버를 써요. projectId 에 유니티 대시보드의 Project ID 를 넣어야 해요.
    /// projectId 가 비어 있으면 mode 가 ugs 여도 로컬로 돌아가요 (게임이 멈추지 않게).
    /// </summary>
    [Serializable]
    public class BackendSettings
    {
        public const string ResourcePath = "Settings/backend";

        public string mode = "local";
        public string projectId = "";
        public string environment = "production";

        /// <summary>서버를 쓸 준비가 됐는지.</summary>
        public bool UseUgs => string.Equals(mode, "ugs", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(projectId);

        public static BackendSettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null) return new BackendSettings();
            try
            {
                var s = JsonUtility.FromJson<BackendSettings>(asset.text) ?? new BackendSettings();
                s.mode = (s.mode ?? "local").Trim();
                s.projectId = (s.projectId ?? "").Trim();
                s.environment = string.IsNullOrEmpty(s.environment) ? "production" : s.environment.Trim();
                if (string.Equals(s.mode, "ugs", StringComparison.OrdinalIgnoreCase) && s.projectId.Length == 0)
                    Debug.LogWarning("[Backend] mode 가 ugs 인데 projectId 가 비어 있어서 로컬(서버 없음)로 시작해요.");
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Backend] backend.json 을 읽지 못해 로컬(서버 없음)로 시작해요: " + e.Message);
                return new BackendSettings();
            }
        }
    }
}
