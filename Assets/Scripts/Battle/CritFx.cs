using System.Collections;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 치명타 화면 연출: 아주 잠깐 멈춤(히트스톱) + 화면 흔들림.
    /// 여러 번 겹쳐도 한 번만 멈추고, 흔들림은 더 센 쪽으로 이어져요.
    /// </summary>
    public class CritFx : MonoBehaviour
    {
        const float StopSeconds = 0.06f;  // 멈추는 시간 (실제 시간)
        const float StopScale = 0.05f;    // 멈출 때 게임 속도
        const float ShakeSeconds = 0.25f;
        const float ShakeStrength = 0.18f; // 월드 칸
        float strength = ShakeStrength;

        static CritFx instance;
        float shakeTime;
        bool stopping;
        Vector3 cameraBase;
        Transform cam;

        public static void Play()
        {
            if (instance == null)
            {
                var go = new GameObject("CritFx");
                instance = go.AddComponent<CritFx>();
            }
            instance.Trigger();
        }

        /// <summary>멈춤 없이 화면만 흔들어요 (스킬 이펙트). worldStrength: 흔들리는 폭 (월드 칸).</summary>
        public static void Shake(float worldStrength)
        {
            if (worldStrength <= 0f) return;
            if (instance == null) instance = new GameObject("CritFx").AddComponent<CritFx>();
            instance.StartShake(Mathf.Min(worldStrength, 0.45f));
        }

        void StartShake(float s)
        {
            var main = Camera.main;
            if (main != null && cam != main.transform)
            {
                cam = main.transform;
                cameraBase = cam.position;
            }
            if (shakeTime <= 0f && cam != null) cameraBase = cam.position;
            strength = shakeTime > 0f ? Mathf.Max(strength, s) : s;
            shakeTime = ShakeSeconds;
        }

        void Trigger()
        {
            var main = Camera.main;
            if (main != null && cam != main.transform)
            {
                cam = main.transform;
                cameraBase = cam.position;
            }
            if (shakeTime <= 0f && cam != null) cameraBase = cam.position;
            shakeTime = ShakeSeconds;
            strength = Mathf.Max(ShakeStrength, shakeTime > 0f ? strength : 0f);
            if (!stopping) StartCoroutine(HitStop());
        }

        IEnumerator HitStop()
        {
            stopping = true;
            float before = Time.timeScale;
            // 이미 멈춰 있거나(일시정지) 다른 속도면 건드리지 않아요
            if (before >= 0.99f)
            {
                Time.timeScale = StopScale;
                yield return new WaitForSecondsRealtime(StopSeconds);
                Time.timeScale = RestoreScale(before);
            }
            stopping = false;
        }

        /// <summary>멈춘 사이 배속 버튼을 눌렀을 수도 있어서, 게임의 지금 배속으로 되돌려요.</summary>
        static float RestoreScale(float fallback)
        {
            var game = IdleGacha.Core.GameManager.Instance;
            return game != null && game.Save != null ? game.BattleTimeScale : fallback;
        }

        void LateUpdate()
        {
            if (cam == null || shakeTime <= 0f) return;
            shakeTime -= Time.unscaledDeltaTime;
            if (shakeTime <= 0f)
            {
                cam.position = cameraBase;
                return;
            }
            float k = shakeTime / ShakeSeconds;
            Vector2 r = Random.insideUnitCircle * strength * k;
            cam.position = cameraBase + new Vector3(r.x, r.y, 0f);
        }

        void OnDisable()
        {
            if (cam != null && shakeTime > 0f) cam.position = cameraBase;
            if (stopping) Time.timeScale = RestoreScale(1f);
        }
    }
}
