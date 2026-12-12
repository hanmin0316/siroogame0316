using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace IdleGacha.Core
{
    /// <summary>
    /// 인터넷에서 진짜 시각을 받아 와 GameClock 에 넣어요 (폰 시계 조작 방지).
    /// 큰 사이트에 HEAD 요청을 보내 응답의 Date 머리글(서버 시각)을 읽어요. 따로 서버가 없어도 돼요.
    /// 실패하면 30초마다 다시 시도하고, 앱이 백그라운드에서 돌아오면 다시 받아요.
    /// ⚠️ 나중에 게임 서버(Firebase, PlayFab 등)가 생기면 그 서버 시각을 쓰는 게 더 안전해요.
    /// </summary>
    public class TimeSync : MonoBehaviour
    {
        // 순서대로 시도해요. 하나만 되면 충분해요.
        static readonly string[] Hosts =
        {
            "https://www.google.com",
            "https://www.apple.com",
            "https://www.cloudflare.com",
        };

        const float RetrySeconds = 30f;
        const int TimeoutSeconds = 5;

        Coroutine running;

        void Start() => Resync();

        /// <summary>인터넷 시간을 다시 받아요 (앱으로 돌아왔을 때 등).</summary>
        public void Resync()
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(SyncLoop());
        }

        IEnumerator SyncLoop()
        {
            while (!GameClock.IsSynced)
            {
                foreach (var host in Hosts)
                {
                    DateTime? serverUtc = null;
                    double sentAt = Time.realtimeSinceStartupAsDouble;
                    using (var req = UnityWebRequest.Head(host))
                    {
                        req.timeout = TimeoutSeconds;
                        yield return req.SendWebRequest();
                        if (req.result == UnityWebRequest.Result.Success)
                            serverUtc = ParseHttpDate(req.GetResponseHeader("Date"));
                    }

                    if (serverUtc.HasValue)
                    {
                        // 응답이 오는 데 걸린 시간의 절반만큼 보정
                        double half = (Time.realtimeSinceStartupAsDouble - sentAt) / 2.0;
                        GameClock.SetNetworkTime(serverUtc.Value.AddSeconds(half));
                        running = null;
                        yield break;
                    }
                }
                yield return new WaitForSecondsRealtime(RetrySeconds);
            }
            running = null;
        }

        /// <summary>HTTP Date 머리글 (예: "Sat, 12 Dec 2026 11:48:20 GMT") 을 UTC 시각으로.</summary>
        public static DateTime? ParseHttpDate(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            if (DateTime.TryParseExact(value.Trim(), "r", CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var utc))
                return DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return null;
        }
    }
}
