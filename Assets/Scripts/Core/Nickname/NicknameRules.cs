using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 닉네임 금지어 파일(Assets/Resources/Nickname/nickname_rules.txt)을 읽어요.
    /// 파일이 없거나 비어 있으면 아주 기본적인 사칭 금지어만 써요.
    /// </summary>
    public static class NicknameRules
    {
        public const string ResourcePath = "Nickname/nickname_rules";

        const string Fallback = "[impersonation]\n운영\n관리자\n=gm\n^gm\nadmin\n[profanity]\n시발\n병신\nfuck\n[sexual]\n섹스\nsex\n";

        public static NicknameFilter Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrEmpty(asset.text))
            {
                Debug.LogWarning("닉네임 금지어 파일을 찾지 못해 기본 목록만 써요: Resources/" + ResourcePath + ".txt");
                return NicknameFilter.Parse(Fallback);
            }
            return NicknameFilter.Parse(asset.text);
        }
    }
}
