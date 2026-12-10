using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// Play 버튼을 누르면 자동으로 게임을 시작합니다. 씬에 따로 뭘 배치할 필요가 없어요.
    /// (씬에 GameManager 가 이미 있으면 그걸 씁니다.)
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            var go = new GameObject("[IdleGacha]");
            go.AddComponent<GameManager>();
        }
    }
}
