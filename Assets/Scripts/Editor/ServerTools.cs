using System.Globalization;
using System.IO;
using System.Text;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEditor;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// 게임 서버(Unity Gaming Services) 관련 에디터 메뉴.
    ///   · 소환표를 서버 스크립트에 넣기: 게임 설정의 소환 확률·아이템을 Assets/CloudCode/gacha-summon.js 에 그대로 적어요.
    ///     확률이나 아이템을 바꿨으면 이 메뉴를 누르고, 그 파일을 다시 Deploy 해야 서버도 같은 확률로 뽑아요.
    ///   · 이 기기 서버 계정 잊기: 다음 실행 때 새 익명 계정으로 시작해요 (테스트용).
    /// </summary>
    public static class ServerTools
    {
        const string Menu = "IdleGacha/서버/";
        const string ScriptPath = "Assets/CloudCode/gacha-summon.js";
        const string StartMarker = "// <<GACHA_TABLES";
        const string EndMarker = "// GACHA_TABLES>>";

        [MenuItem(Menu + "소환표를 서버 스크립트에 넣기", false, 0)]
        static void ExportGachaTables()
        {
            var config = GameConfig.LoadOrDefault();
            string json = TablesJson(config.gachaEquipment, config.gachaSkill);

            string full = Path.GetFullPath(ScriptPath);
            if (!File.Exists(full))
            {
                EditorUtility.DisplayDialog("서버 소환표", ScriptPath + " 파일이 없어요.", "확인");
                return;
            }
            string text = File.ReadAllText(full, Encoding.UTF8);
            int start = text.IndexOf(StartMarker, System.StringComparison.Ordinal);
            int end = text.IndexOf(EndMarker, System.StringComparison.Ordinal);
            if (start < 0 || end < start)
            {
                EditorUtility.DisplayDialog("서버 소환표", "파일에서 소환표 자리(GACHA_TABLES 표시)를 찾지 못했어요.", "확인");
                return;
            }
            int lineEnd = text.IndexOf('\n', start);
            string replaced = text.Substring(0, lineEnd + 1)
                              + "const GACHA_TABLES = " + json + ";\n"
                              + text.Substring(end);
            if (replaced == text)
            {
                EditorUtility.DisplayDialog("서버 소환표", "이미 게임과 같아요. 바꿀 게 없어요.", "확인");
                return;
            }
            File.WriteAllText(full, replaced, new UTF8Encoding(false));
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("서버 소환표",
                "소환표를 " + ScriptPath + " 에 넣었어요.\n\nWindow > Deployment 에서 gacha-summon 을 다시 Deploy 해 주세요.", "확인");
        }

        [MenuItem(Menu + "이 기기 서버 계정 잊기 (테스트)", false, 20)]
        static void ForgetSession()
        {
            PlayerPrefs.DeleteKey("idlegacha_ugs_session_token");
            PlayerPrefs.Save();
            Debug.Log("[UGS] 이 기기의 서버 계정을 잊었어요. 다음 실행 때 새 계정으로 시작해요.");
        }

        static string TablesJson(params GachaTable[] tables)
        {
            var sb = new StringBuilder("{");
            bool first = true;
            foreach (var t in tables)
            {
                if (t == null) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(Escape(t.id)).Append("\":{");
                sb.Append("\"singleCost\":").Append(t.singleCost);
                sb.Append(",\"tenCost\":").Append(t.tenCost);
                sb.Append(",\"mythPity\":").Append(t.rules.mythPity);
                sb.Append(",\"tenPullGuaranteeHigh\":").Append(t.rules.tenPullGuaranteeHigh ? "true" : "false");
                sb.Append(",\"levels\":[");
                for (int i = 0; i < t.rules.levels.Count; i++)
                {
                    var l = t.rules.levels[i];
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"pullsToReach\":").Append(l.pullsToReach).Append(",\"rates\":[");
                    for (int g = 0; g < GachaRules.GradeCount; g++)
                    {
                        if (g > 0) sb.Append(',');
                        float r = l.rates != null && g < l.rates.Length ? l.rates[g] : 0f;
                        sb.Append(r.ToString("R", CultureInfo.InvariantCulture));
                    }
                    sb.Append("]}");
                }
                sb.Append("],\"items\":[");
                for (int g = 0; g < GachaRules.GradeCount; g++)
                {
                    if (g > 0) sb.Append(',');
                    sb.Append('[');
                    var pool = t.ItemsOf((GachaGrade)g);
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append('"').Append(Escape(pool[i].id)).Append('"');
                    }
                    sb.Append(']');
                }
                sb.Append("]}");
            }
            return sb.Append('}').ToString();
        }

        static string Escape(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
