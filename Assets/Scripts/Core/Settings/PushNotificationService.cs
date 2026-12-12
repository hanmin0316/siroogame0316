using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 푸시 알림 켜기/끄기.
    /// 지금은 "받을지 말지" 만 저장해 둬요 (보낼 서버가 아직 없어서 실제로 오는 알림은 없어요).
    /// 나중에 서버 푸시(Firebase 등)나 기기 알림(예: 방치 보상 가득 참)을 붙일 때 이 인터페이스를 구현하고
    /// GameManager 에서 바꿔 끼우면, 설정 화면은 그대로 써요.
    ///  · Apply(true): 알림 권한을 묻고(안드로이드 13+, iOS) 서버에 이 기기를 등록
    ///  · Apply(false): 서버에서 이 기기를 빼고, 예약해 둔 기기 알림도 지워요
    /// </summary>
    public interface IPushNotificationService
    {
        void Apply(bool enabled);
    }

    public class LocalPushNotificationService : IPushNotificationService
    {
        public void Apply(bool enabled)
        {
            if (Debug.isDebugBuild) Debug.Log("[Push] 푸시 알림 " + (enabled ? "켜짐" : "꺼짐") + " (아직 보낼 서버가 없어서 저장만 해요)");
        }
    }
}
