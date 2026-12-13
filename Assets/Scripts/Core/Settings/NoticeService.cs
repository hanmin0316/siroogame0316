using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>공지 한 개.</summary>
    [Serializable]
    public class Notice
    {
        public string id;
        public string date;  // 보여 줄 날짜 (yyyy-MM-dd)
        public string title;
        public string body;
        public bool important; // 위쪽에 강조해서 보여 줘요
    }

    [Serializable]
    class NoticeList
    {
        public List<Notice> notices = new List<Notice>();
    }

    /// <summary>
    /// 공지사항을 가져오는 곳.
    /// 지금은 서버가 없어서 <see cref="LocalNoticeService"/> 가 게임 안 파일(Resources/Settings/notices.json)에서 읽어요.
    /// 서버가 생기면 서버에서 공지를 받아오는 버전을 하나 더 만들어 GameManager 에서 바꿔 끼우면 돼요.
    /// (done 은 인터넷 응답이 왔을 때 불러도 돼요. 실패하면 null 을 넘겨요.)
    /// </summary>
    public interface INoticeService
    {
        void Fetch(Action<List<Notice>> done);
    }

    public class LocalNoticeService : INoticeService
    {
        public const string ResourcePath = "Settings/notices";

        public void Fetch(Action<List<Notice>> done)
        {
            done?.Invoke(LoadLocal());
        }

        public static List<Notice> LoadLocal()
        {
            var result = new List<Notice>();
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null) return result;
            try
            {
                var list = JsonUtility.FromJson<NoticeList>(asset.text);
                if (list != null && list.notices != null) result.AddRange(list.notices);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Notice] 공지 파일을 읽지 못했어요: " + e.Message);
            }
            return Sorted(result);
        }

        /// <summary>중요한 공지 먼저, 그다음 최신 날짜 먼저.</summary>
        public static List<Notice> Sorted(List<Notice> result)
        {
            result.RemoveAll(n => n == null);
            result.Sort((a, b) =>
            {
                if (a.important != b.important) return a.important ? -1 : 1;
                return string.CompareOrdinal(b.date ?? "", a.date ?? "");
            });
            return result;
        }
    }
}
