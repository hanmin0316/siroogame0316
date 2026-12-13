using System.Collections.Generic;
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
    ///   · 소환표·경제표를 서버 스크립트에 넣기: 게임 설정의 소환 확률·아이템을 gacha-summon.js 에,
    ///     다이아 관련 숫자(퀘스트·출석·주말 던전·레이드 보상, 다이아 상점, 의상 가격)를 wallet.js 에 그대로 적어요.
    ///     이 숫자를 바꿨으면 이 메뉴를 누르고, 바뀐 파일을 다시 Deploy 해야 서버도 같은 숫자를 써요.
    ///   · 이 기기 서버 계정 잊기: 다음 실행 때 새 익명 계정으로 시작해요 (테스트용).
    /// </summary>
    public static class ServerTools
    {
        const string Menu = "IdleGacha/서버/";
        const string GachaScript = "Assets/CloudCode/gacha-summon.js";
        const string WalletScript = "Assets/CloudCode/wallet.js";

        [MenuItem(Menu + "소환표·경제표를 서버 스크립트에 넣기", false, 0)]
        static void ExportTables()
        {
            var config = GameConfig.LoadOrDefault();
            var changed = new List<string>();
            string problem =
                ReplaceBlock(GachaScript, "GACHA_TABLES", TablesJson(config.gachaEquipment, config.gachaSkill), changed) ??
                ReplaceBlock(WalletScript, "ECONOMY", EconomyJson(config), changed);
            if (problem != null)
            {
                EditorUtility.DisplayDialog("서버 스크립트", problem, "확인");
                return;
            }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("서버 스크립트", changed.Count == 0
                ? "이미 게임과 같아요. 바꿀 게 없어요."
                : "게임 설정을 서버 스크립트에 넣었어요: " + string.Join(", ", changed) +
                  "\n\nWindow > Deployment 에서 이 파일들을 다시 Deploy 해 주세요.", "확인");
        }

        /// <summary>파일의 // &lt;&lt;이름 ... // 이름&gt;&gt; 사이를 const 이름 = json; 으로 바꿔요. 문제가 있으면 이유를 돌려줘요.</summary>
        static string ReplaceBlock(string path, string name, string json, List<string> changed)
        {
            string full = Path.GetFullPath(path);
            if (!File.Exists(full)) return path + " 파일이 없어요.";
            string text = File.ReadAllText(full, Encoding.UTF8);
            string startMarker = "// <<" + name, endMarker = "// " + name + ">>";
            int start = text.IndexOf(startMarker, System.StringComparison.Ordinal);
            int end = text.IndexOf(endMarker, System.StringComparison.Ordinal);
            if (start < 0 || end < start) return path + " 에서 " + name + " 자리를 찾지 못했어요.";
            int lineEnd = text.IndexOf('\n', start);
            string replaced = text.Substring(0, lineEnd + 1) + "const " + name + " = " + json + ";\n" + text.Substring(end);
            if (replaced == text) return null;
            File.WriteAllText(full, replaced, new UTF8Encoding(false));
            changed.Add(Path.GetFileName(path));
            return null;
        }

        /// <summary>서버 다이아 지갑이 쓰는 표: 기간별 최대 받기, 레이드 순위 보상, 다이아 상점, 결제 패키지, 의상 가격.</summary>
        static string EconomyJson(GameConfig config)
        {
            var inv = CultureInfo.InvariantCulture;
            long Diamonds(List<QuestReward> rewards)
            {
                long sum = 0;
                if (rewards != null)
                    foreach (var r in rewards)
                        if (r != null && r.type == QuestRewardType.Diamond) sum += (long)r.amount;
                return sum;
            }

            long daily = 0, weekly = 0, monthly = 0, attendanceMax = 0;
            if (config.quests != null)
            {
                foreach (var q in config.quests.quests)
                {
                    if (q == null) continue;
                    long d = Diamonds(q.rewards);
                    if (q.period == QuestPeriod.Weekly) weekly += d;
                    else if (q.period == QuestPeriod.Monthly) monthly += d;
                    else daily += d;
                }
                foreach (var day in config.quests.attendance)
                    if (day != null) attendanceMax = System.Math.Max(attendanceMax, Diamonds(day.rewards));
            }

            long weekendCap = config.weekendDungeons != null ? config.weekendDungeons.WeeklyDiamondCap : 0;
            long raidTierWeekly = 0;
            var sb = new StringBuilder("{");
            if (config.raid != null)
            {
                long maxTier = 0;
                foreach (var t in config.raid.tiers) if (t != null) maxTier = System.Math.Max(maxTier, t.diamonds);
                raidTierWeekly = maxTier * config.raid.entriesPerWeek;
            }
            sb.Append("\"quest\":{\"daily\":").Append(daily).Append(",\"weekly\":").Append(weekly).Append(",\"monthly\":").Append(monthly).Append('}');
            sb.Append(",\"attendanceMaxPerDay\":").Append(attendanceMax);
            sb.Append(",\"weekendWeeklyCap\":").Append(weekendCap);
            sb.Append(",\"raidTierWeekly\":").Append(raidTierWeekly);

            sb.Append(",\"raidRank\":[");
            if (config.raid != null)
            {
                bool first = true;
                foreach (var r in config.raid.rankRewards)
                {
                    if (r == null) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"maxRank\":").Append(r.maxRank).Append(",\"diamonds\":").Append(r.diamonds).Append(",\"material\":").Append(r.material).Append('}');
                }
            }
            sb.Append(']');

            sb.Append(",\"shop\":{");
            bool firstShop = true;
            var iap = new StringBuilder();
            if (config.shop != null)
            {
                foreach (var p in config.shop.products)
                {
                    if (p == null) continue;
                    if (p.currency == ShopCurrency.Diamond)
                    {
                        if (!firstShop) sb.Append(',');
                        firstShop = false;
                        sb.Append('"').Append(Escape(p.id)).Append("\":{\"price\":").Append(((long)System.Math.Ceiling(p.price)).ToString(inv))
                          .Append(",\"dailyLimit\":").Append(p.dailyLimit).Append('}');
                    }
                    else if (p.currency == ShopCurrency.RealMoney && p.rewardType == ShopRewardType.Diamond)
                    {
                        if (iap.Length > 0) iap.Append(',');
                        iap.Append('"').Append(Escape(p.id)).Append("\":").Append(((long)p.rewardAmount).ToString(inv));
                    }
                }
            }
            sb.Append('}');
            sb.Append(",\"iap\":{").Append(iap).Append('}');

            sb.Append(",\"looks\":{");
            bool firstLook = true;
            if (config.equipment != null)
            {
                foreach (var o in config.equipment.looks)
                {
                    if (o == null || o.diamondPrice <= 0) continue;
                    if (!firstLook) sb.Append(',');
                    firstLook = false;
                    sb.Append('"').Append(Escape(o.id)).Append("\":").Append(o.diamondPrice);
                }
            }
            sb.Append("}}");
            return sb.ToString();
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
