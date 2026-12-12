using System;
using System.Collections.Generic;
using System.Text;

namespace IdleGacha.Core
{
    /// <summary>닉네임이 안 되는 이유. None 이면 써도 되는 이름이에요.</summary>
    public enum NicknameProblem
    {
        None,
        Empty,            // 아무것도 안 씀
        TooShort,
        TooLong,
        HasSpace,         // 띄어쓰기, 보이지 않는 글자
        BadCharacter,     // 특수문자, 이모지, 다른 나라 글자
        IncompleteHangul, // ㅋㅋ, ㅅㅂ 처럼 자음·모음만
        OnlyNumbers,
        Repeated,         // 같은 글자 4번 이상 (aaaa, 가가가가)
        Impersonation,    // 운영자, GM 사칭
        Profanity,        // 욕설
        Hate,             // 혐오, 비하, 차별
        Sexual,           // 성적인 말, 성희롱
        Political,        // 정치
        Taken,            // 이미 누가 씀 (중복)
        ServiceError,     // 서버 연결 실패 등
    }

    /// <summary>닉네임 검사 결과.</summary>
    public struct NicknameCheck
    {
        public NicknameProblem problem;
        /// <summary>정리된 이름 (앞뒤 띄어쓰기 제거, 전각 문자 → 보통 문자). 저장은 이걸로 해요.</summary>
        public string name;

        public bool Ok => problem == NicknameProblem.None;

        public string Message => NicknameFilter.MessageFor(problem);

        public static NicknameCheck Fail(NicknameProblem p, string name = null) => new NicknameCheck { problem = p, name = name };
        public static NicknameCheck Pass(string name) => new NicknameCheck { problem = NicknameProblem.None, name = name };
    }

    /// <summary>
    /// 닉네임 필터. 길이·글자 규칙과 금지어(욕설·혐오·성적·정치·사칭)를 검사해요.
    ///
    /// 금지어 목록은 코드가 아니라 글자 파일(Resources/Nickname/nickname_rules.txt)에 있어서
    /// 파일만 고치면 늘리거나 뺄 수 있어요. 형식은 그 파일 맨 위 설명을 보세요.
    ///
    /// 피해 가기 꼼수도 막아요:
    ///  · 띄어쓰기·특수문자·숫자 끼워 넣기 (시 발, 시.발, 시1발)
    ///  · 된소리·비슷한 모음 (씨발, 씨빨, 싀발 → 시발 / 섹스 ↔ 쎅스)
    ///  · 자음·모음만 쓰기 (ㅅㅂ) → 완성된 글자만 쓸 수 있게 해서 막아요
    ///  · 한/영 키 안 바꾸고 치기 (tlqkf = 시발, qudtls = 병신)
    ///  · 숫자·기호를 글자처럼 쓰기 (sh1t, @dmin, 6M), 비슷하게 생긴 외국 글자 (Cyrillic а)
    ///  · 전각 문자 (ＧＭ) → 보통 글자로 바꿔서 검사
    ///
    /// UnityEngine 을 쓰지 않아서 유니티 밖에서도 시험해 볼 수 있어요.
    /// </summary>
    public class NicknameFilter
    {
        public const int MinLength = 2;
        /// <summary>한글이 들어간 이름의 최대 글자 수.</summary>
        public const int MaxLength = 8;
        /// <summary>영어·숫자로만 된 이름의 최대 글자 수 (영어는 한글보다 좁아서 조금 더 길게).</summary>
        public const int MaxLatinLength = 12;
        const int MaxRepeat = 3; // 같은 글자가 4번 이어지면 막아요

        enum MatchKind { Contains, Exact, Prefix }

        class Rule
        {
            public string word;      // 정리된 금지어
            public bool hasDigits;   // 숫자가 들어간 금지어 (503 등) 는 숫자를 지우지 않은 이름과만 비교
            public bool stretchable; // 영어 글자 늘이기(fuuuck)도 잡을지
            public MatchKind kind;
            public NicknameProblem category;
        }

        readonly List<Rule> rules = new List<Rule>();
        readonly List<string> allow = new List<string>();
        readonly List<string> taken = new List<string>();

        /// <summary>규칙 파일의 [taken] 칸에 적힌 이름 (이미 있는 이름 시험용, 서버가 없을 때만 써요).</summary>
        public IReadOnlyList<string> TakenNames => taken;

        public int RuleCount => rules.Count;

        /// <summary>규칙 파일 글자로 만들어요.</summary>
        public static NicknameFilter Parse(string text)
        {
            var f = new NicknameFilter();
            var category = NicknameProblem.Profanity;
            string section = "profanity";
            if (text == null) text = "";
            foreach (var rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant();
                    category = CategoryFor(section);
                    continue;
                }
                if (section == "allow")
                {
                    string a = Normalize(line, false);
                    if (a.Length > 0) f.allow.Add(a);
                    continue;
                }
                if (section == "taken")
                {
                    f.taken.Add(line);
                    continue;
                }
                var kind = MatchKind.Contains;
                if (line.StartsWith("=")) { kind = MatchKind.Exact; line = line.Substring(1); }
                else if (line.StartsWith("^")) { kind = MatchKind.Prefix; line = line.Substring(1); }
                string word = Normalize(line, true);
                if (word.Length == 0) continue;
                bool digits = false;
                foreach (char c in word) if (c >= '0' && c <= '9') digits = true;
                f.rules.Add(new Rule
                {
                    word = word, hasDigits = digits, kind = kind, category = category,
                    stretchable = !digits && word.Length >= 4 && IsAllLatin(word) && CollapseLatin(word) == word,
                });
            }
            // 긴 허용어부터 지워야 짧은 허용어가 긴 것의 일부를 먼저 지우지 않아요
            f.allow.Sort((a, b) => b.Length.CompareTo(a.Length));
            return f;
        }

        static NicknameProblem CategoryFor(string section)
        {
            switch (section)
            {
                case "impersonation": return NicknameProblem.Impersonation;
                case "hate": return NicknameProblem.Hate;
                case "sexual": return NicknameProblem.Sexual;
                case "political": return NicknameProblem.Political;
                default: return NicknameProblem.Profanity;
            }
        }

        /// <summary>중복 비교용 열쇠: 대소문자·전각을 무시해요 (Siroo = siroo = ＳＩＲＯＯ).</summary>
        public static string DuplicateKey(string name)
        {
            if (name == null) return "";
            return SafeNormalize(name).Trim().ToLowerInvariant();
        }

        /// <summary>이름 형식과 금지어를 검사해요. (중복은 <see cref="INicknameService"/> 가 봐요)</summary>
        public NicknameCheck Check(string input)
        {
            if (input == null) return NicknameCheck.Fail(NicknameProblem.Empty);
            string name = SafeNormalize(input).Trim();
            if (IsBlank(name)) return NicknameCheck.Fail(NicknameProblem.Empty);

            // 1) 금지어부터: "시.발" 처럼 특수문자를 끼워도 "특수문자 안 돼요" 가 아니라 정확한 이유를 알려 줘요
            var banned = FindBanned(name);
            if (banned != NicknameProblem.None) return NicknameCheck.Fail(banned, name);

            // 2) 글자 규칙
            bool hasSpace = false, hasJamo = false, hasBad = false, allDigits = true, hasHangul = false;
            foreach (char c in name)
            {
                if (IsInvisibleOrSpace(c)) hasSpace = true;
                else if (IsHangulJamo(c)) hasJamo = true;
                else if (!IsAllowedChar(c)) hasBad = true;
                if (!(c >= '0' && c <= '9')) allDigits = false;
                if (IsHangulSyllable(c)) hasHangul = true;
            }
            if (hasSpace) return NicknameCheck.Fail(NicknameProblem.HasSpace, name);
            if (hasJamo) return NicknameCheck.Fail(NicknameProblem.IncompleteHangul, name);
            if (hasBad) return NicknameCheck.Fail(NicknameProblem.BadCharacter, name);

            // 3) 길이 (한글·영어·숫자 모두 한 글자씩)
            if (name.Length < MinLength) return NicknameCheck.Fail(NicknameProblem.TooShort, name);
            if (name.Length > (hasHangul ? MaxLength : MaxLatinLength)) return NicknameCheck.Fail(NicknameProblem.TooLong, name);

            // 4) 이상한 이름
            if (allDigits) return NicknameCheck.Fail(NicknameProblem.OnlyNumbers, name);
            int run = 1;
            string lower = name.ToLowerInvariant();
            for (int i = 1; i < lower.Length; i++)
            {
                run = lower[i] == lower[i - 1] ? run + 1 : 1;
                if (run > MaxRepeat) return NicknameCheck.Fail(NicknameProblem.Repeated, name);
            }

            return NicknameCheck.Pass(name);
        }

        public static string MessageFor(NicknameProblem p)
        {
            switch (p)
            {
                case NicknameProblem.None: return "사용할 수 있는 닉네임이에요!";
                case NicknameProblem.Empty: return "닉네임을 입력해 주세요.";
                case NicknameProblem.TooShort: return "닉네임은 " + MinLength + "글자 이상이어야 해요.";
                case NicknameProblem.TooLong: return "한글은 " + MaxLength + "글자, 영어·숫자는 " + MaxLatinLength + "글자까지 쓸 수 있어요.";
                case NicknameProblem.HasSpace: return "띄어쓰기나 보이지 않는 글자는 쓸 수 없어요.";
                case NicknameProblem.BadCharacter: return "한글, 영어, 숫자만 쓸 수 있어요. (특수문자·이모지 X)";
                case NicknameProblem.IncompleteHangul: return "ㅋㅋ 처럼 자음·모음만 따로 쓸 수 없어요.";
                case NicknameProblem.OnlyNumbers: return "숫자만으로는 닉네임을 만들 수 없어요.";
                case NicknameProblem.Repeated: return "같은 글자를 4번 넘게 이어 쓸 수 없어요.";
                case NicknameProblem.Impersonation: return "운영자·GM 으로 오해할 수 있는 이름은 쓸 수 없어요.";
                case NicknameProblem.Profanity: return "욕설이나 나쁜 말이 들어 있어요.";
                case NicknameProblem.Hate: return "남을 비하하거나 차별하는 말이 들어 있어요.";
                case NicknameProblem.Sexual: return "성적인 말이 들어 있어요.";
                case NicknameProblem.Political: return "정치와 관련된 말이 들어 있어요.";
                case NicknameProblem.Taken: return "이미 다른 사람이 쓰고 있는 닉네임이에요.";
                case NicknameProblem.ServiceError: return "확인하지 못했어요. 잠시 뒤 다시 눌러 주세요.";
                default: return "쓸 수 없는 닉네임이에요.";
            }
        }

        // ---------- 금지어 찾기 ----------

        NicknameProblem FindBanned(string name)
        {
            // 같은 이름을 여러 모양으로 바꿔서 모두 검사해요
            string withDigits = RemoveAllowed(Normalize(name, true)); // 숫자 그대로 (503 같은 금지어용)
            string letters = Normalize(name, false);                   // 숫자·기호 지움 (시1발 → 시발)
            string leet = Leet(name);                                  // 숫자·기호를 글자로 (sh1t → shit, p0rn → porn)
            var views = new List<string>
            {
                RemoveAllowed(letters),
                RemoveAllowed(leet),
                RemoveAllowed(leet.Replace("rn", "m").Replace("vv", "w")), // 붙여 쓰면 비슷해 보이는 글자 (GRN → gm)
            };
            if (HasLatin(name)) views.Add(RemoveAllowed(Keyboard(name))); // 한/영 안 바꾸고 친 것 (tlqkf → 시발)
            // 영어 글자 늘이기 (fuuuck → fuck). 겹글자가 없는 4글자 이상 영어 금지어에만 써요 (boob → bob 같은 오해 방지)
            string stretched = RemoveAllowed(CollapseLatin(leet));

            // 사칭 → 성적 → 혐오 → 욕설 → 정치 순서로 더 정확한 이유를 먼저 알려 줘요
            NicknameProblem best = NicknameProblem.None;
            int bestOrder = int.MaxValue;
            foreach (var r in rules)
            {
                int order = Order(r.category);
                if (order >= bestOrder) continue;
                bool hit;
                if (r.hasDigits) hit = Matches(withDigits, r);
                else
                {
                    hit = false;
                    foreach (var v in views) if (Matches(v, r)) { hit = true; break; }
                    if (!hit && r.stretchable) hit = Matches(stretched, r);
                }
                if (hit) { best = r.category; bestOrder = order; }
            }
            return best;
        }

        /// <summary>같은 영어 글자가 이어지면 하나로 (fuuuck → fuck). 한글은 그대로.</summary>
        static string CollapseLatin(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (i > 0 && c == s[i - 1] && c >= 'a' && c <= 'z') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        static int Order(NicknameProblem p)
        {
            switch (p)
            {
                case NicknameProblem.Impersonation: return 0;
                case NicknameProblem.Sexual: return 1;
                case NicknameProblem.Hate: return 2;
                case NicknameProblem.Profanity: return 3;
                case NicknameProblem.Political: return 4;
                default: return 5;
            }
        }

        static bool Matches(string text, Rule r)
        {
            if (string.IsNullOrEmpty(text)) return false;
            switch (r.kind)
            {
                case MatchKind.Exact: return text == r.word;
                case MatchKind.Prefix: return text.StartsWith(r.word, StringComparison.Ordinal);
                default: return text.IndexOf(r.word, StringComparison.Ordinal) >= 0;
            }
        }

        /// <summary>괜찮은 말(시바견 등)을 지워서 금지어로 잘못 걸리지 않게 해요. 지운 자리는 | 로 막아서 앞뒤가 붙지 않아요.</summary>
        string RemoveAllowed(string text)
        {
            if (string.IsNullOrEmpty(text) || allow.Count == 0) return text;
            foreach (var a in allow)
                if (text.IndexOf(a, StringComparison.Ordinal) >= 0) text = text.Replace(a, "|");
            return text;
        }

        // ---------- 정리 (모양 바꾸기) ----------

        static string SafeNormalize(string s)
        {
            try { return s.Normalize(NormalizationForm.FormKC); }
            catch (ArgumentException) { return s; } // 깨진 글자가 섞이면 그대로
        }

        /// <summary>
        /// 비교용으로 정리: 전각→보통, 소문자, 비슷한 외국 글자→영어, 된소리·비슷한 모음 합치기, 한글·영어(·숫자)만 남김.
        /// 금지어 목록도 같은 방법으로 정리해서 비교해요.
        /// </summary>
        static string Normalize(string s, bool keepDigits)
        {
            s = SafeNormalize(s).ToLowerInvariant();
            var sb = new StringBuilder(s.Length);
            foreach (char raw in s)
            {
                char c = Confusable(raw);
                if (IsHangulSyllable(c)) sb.Append(FoldSyllable(c));
                else if (c >= 'a' && c <= 'z') sb.Append(c);
                else if (keepDigits && c >= '0' && c <= '9') sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>숫자·기호를 비슷한 영어 글자로 (sh1t → shit, @dmin → admin, 6m → gm).</summary>
        static string Leet(string s)
        {
            s = SafeNormalize(s).ToLowerInvariant();
            var sb = new StringBuilder(s.Length);
            foreach (char raw in s)
            {
                char c = Confusable(raw);
                if (IsHangulSyllable(c)) { sb.Append(FoldSyllable(c)); continue; }
                if (c >= 'a' && c <= 'z') { sb.Append(c); continue; }
                switch (c)
                {
                    case '0': sb.Append('o'); break;
                    case '1': case '!': case '|': sb.Append('i'); break;
                    case '3': sb.Append('e'); break;
                    case '4': case '@': sb.Append('a'); break;
                    case '5': case '$': sb.Append('s'); break;
                    case '6': case '9': sb.Append('g'); break;
                    case '7': case '+': sb.Append('t'); break;
                    case '8': sb.Append('b'); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>생김새가 같은 외국 글자를 영어로 (키릴 а → a 등). 소문자로 바꾼 뒤에 써요.</summary>
        static char Confusable(char c)
        {
            switch (c)
            {
                // 키릴
                case 'а': return 'a';
                case 'в': return 'b';
                case 'с': return 'c';
                case 'е': case 'ё': return 'e';
                case 'н': return 'h';
                case 'і': case 'ї': return 'i';
                case 'ј': return 'j';
                case 'к': return 'k';
                case 'м': return 'm';
                case 'о': return 'o';
                case 'р': return 'p';
                case 'ѕ': return 's';
                case 'т': return 't';
                case 'у': return 'y';
                case 'х': return 'x';
                // 그리스
                case 'α': return 'a';
                case 'β': return 'b';
                case 'ε': return 'e';
                case 'ι': return 'i';
                case 'κ': return 'k';
                case 'ν': return 'v';
                case 'ο': return 'o';
                case 'ρ': return 'p';
                case 'τ': return 't';
                case 'υ': return 'u';
                case 'χ': return 'x';
                default: return c;
            }
        }

        static bool IsAllLatin(string s)
        {
            foreach (char c in s) if (c < 'a' || c > 'z') return false;
            return true;
        }

        static bool HasLatin(string s)
        {
            foreach (char c in s) if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) return true;
            return false;
        }

        // ---------- 한글 ----------

        const int SBase = 0xAC00, SCount = 11172, VCount = 21, TCount = 28, NCount = VCount * TCount;

        static bool IsHangulSyllable(char c) => c >= SBase && c < SBase + SCount;

        static bool IsHangulJamo(char c) =>
            (c >= 0x3131 && c <= 0x318E && c != 0x3164) || // 호환 자모 (ㅋ, ㅏ)
            (c >= 0x1100 && c <= 0x11FF && c != 0x115F && c != 0x1160) || // 조합용 자모
            (c >= 0xA960 && c <= 0xA97F) || (c >= 0xD7B0 && c <= 0xD7FF);

        static bool IsAllowedChar(char c) =>
            IsHangulSyllable(c) || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');

        static bool IsInvisibleOrSpace(char c) =>
            char.IsWhiteSpace(c) || c == '​' || c == '‌' || c == '‍' || c == '⁠' || c == '﻿' ||
            c == 'ㅤ' || c == 'ᅟ' || c == 'ᅠ' || c == 'ﾠ' || c == '­' ||
            char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format;

        static bool IsBlank(string s)
        {
            foreach (char c in s) if (!IsInvisibleOrSpace(c)) return false;
            return true;
        }

        // 초성: ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ → 된소리를 예사소리로 (씨 → 시, 빨 → 발)
        static readonly int[] FoldCho = { 0, 0, 2, 3, 3, 5, 6, 7, 7, 9, 9, 11, 12, 12, 14, 15, 16, 17, 18 };
        // 중성: ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ → ㅔ→ㅐ, ㅖ→ㅒ, ㅙ·ㅞ→ㅚ, ㅢ→ㅣ (싀발 → 시발, 쌔끼 → 새끼)
        static readonly int[] FoldJung = { 0, 1, 2, 3, 4, 1, 6, 3, 8, 9, 11, 11, 12, 13, 14, 11, 16, 17, 18, 20, 20 };
        // 종성: ㄲ→ㄱ, ㅆ→ㅅ
        static int FoldJong(int t) => t == 2 ? 1 : t == 20 ? 19 : t;

        static char FoldSyllable(char c)
        {
            int s = c - SBase;
            int l = s / NCount, v = (s % NCount) / TCount, t = s % TCount;
            return (char)(SBase + (FoldCho[l] * VCount + FoldJung[v]) * TCount + FoldJong(t));
        }

        // ---------- 한/영 키 안 바꾸고 친 글자 (두벌식) ----------

        const string Cho = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        const string Jung = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        const string Jong = " ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ"; // 0 = 받침 없음

        static char KeyToJamo(char c)
        {
            switch (c)
            {
                case 'Q': return 'ㅃ';
                case 'W': return 'ㅉ';
                case 'E': return 'ㄸ';
                case 'R': return 'ㄲ';
                case 'T': return 'ㅆ';
                case 'O': return 'ㅒ';
                case 'P': return 'ㅖ';
            }
            const string keys = "qwertyuiopasdfghjklzxcvbnm";
            const string jamo = "ㅂㅈㄷㄱㅅㅛㅕㅑㅐㅔㅁㄴㅇㄹㅎㅗㅓㅏㅣㅋㅌㅊㅍㅠㅜㅡ";
            int i = keys.IndexOf(char.ToLowerInvariant(c));
            return i >= 0 ? jamo[i] : '\0';
        }

        static bool IsVowel(char c) => Jung.IndexOf(c) >= 0;
        static bool IsConsonant(char c) => Cho.IndexOf(c) >= 0;

        static char CombineVowel(char a, char b)
        {
            switch ("" + a + b)
            {
                case "ㅗㅏ": return 'ㅘ';
                case "ㅗㅐ": return 'ㅙ';
                case "ㅗㅣ": return 'ㅚ';
                case "ㅜㅓ": return 'ㅝ';
                case "ㅜㅔ": return 'ㅞ';
                case "ㅜㅣ": return 'ㅟ';
                case "ㅡㅣ": return 'ㅢ';
                default: return '\0';
            }
        }

        static char CombineFinal(char a, char b)
        {
            switch ("" + a + b)
            {
                case "ㄱㅅ": return 'ㄳ';
                case "ㄴㅈ": return 'ㄵ';
                case "ㄴㅎ": return 'ㄶ';
                case "ㄹㄱ": return 'ㄺ';
                case "ㄹㅁ": return 'ㄻ';
                case "ㄹㅂ": return 'ㄼ';
                case "ㄹㅅ": return 'ㄽ';
                case "ㄹㅌ": return 'ㄾ';
                case "ㄹㅍ": return 'ㄿ';
                case "ㄹㅎ": return 'ㅀ';
                case "ㅂㅅ": return 'ㅄ';
                default: return '\0';
            }
        }

        /// <summary>영어 글자를 두벌식 자판의 한글로 바꿔서 글자로 조립해요 (tlqkf → 시발). 한글은 그대로 둬요.</summary>
        static string Keyboard(string s)
        {
            s = SafeNormalize(s);
            var tokens = new List<char>(s.Length);
            foreach (char raw in s)
            {
                char c = Confusable(raw);
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) tokens.Add(KeyToJamo(c));
                else if (IsHangulSyllable(c)) tokens.Add(c);
                // 숫자·기호는 지워요 (tl1qkf → 시발)
            }

            var sb = new StringBuilder();
            int i = 0, n = tokens.Count;
            while (i < n)
            {
                char c = tokens[i];
                if (IsConsonant(c) && i + 1 < n && IsVowel(tokens[i + 1]))
                {
                    int l = Cho.IndexOf(c);
                    char v = tokens[i + 1];
                    i += 2;
                    if (i < n && IsVowel(tokens[i]))
                    {
                        char cv = CombineVowel(v, tokens[i]);
                        if (cv != '\0') { v = cv; i++; }
                    }
                    int t = 0;
                    bool nextIsVowel(int k) => k + 1 < n && IsVowel(tokens[k + 1]);
                    if (i < n && Jong.IndexOf(tokens[i]) > 0 && !nextIsVowel(i))
                    {
                        char f = tokens[i];
                        i++;
                        if (i < n && IsConsonant(tokens[i]) && !nextIsVowel(i))
                        {
                            char cf = CombineFinal(f, tokens[i]);
                            if (cf != '\0') { f = cf; i++; }
                        }
                        t = Jong.IndexOf(f);
                    }
                    char syllable = (char)(SBase + (l * VCount + Jung.IndexOf(v)) * TCount + t);
                    sb.Append(FoldSyllable(syllable));
                }
                else
                {
                    if (IsHangulSyllable(c)) sb.Append(FoldSyllable(c));
                    // 짝 없는 자음·모음은 버려요
                    i++;
                }
            }
            return sb.ToString();
        }
    }
}
