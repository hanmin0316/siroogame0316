using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace IdleGacha.Battle
{
    /// <summary>
    /// 스킬 이펙트용 그리기 도구. 웹 캔버스(2D)와 같은 방식으로 선·원·타원·곡선·그라데이션을 그려요.
    /// 보내 준 "RPG 64종 스킬 이펙트 쇼케이스"의 그리기 코드를 거의 그대로 옮길 수 있게 이름과 동작을 맞췄어요.
    ///   좌표는 캔버스처럼 픽셀(px), 아래가 +y. 화면에는 FxSystem.PxPerUnit 픽셀 = 월드 1칸으로 그려요.
    ///   'lighter' 는 빛처럼 더해지는 그리기(가산), 그 외는 보통 그리기예요.
    /// 매 프레임 그린 것을 메시 두 개(가산, 보통)에 모아서 한 번에 보여 줘요.
    /// </summary>
    public class FxCtx
    {
        // ---------- 그리기 상태 ----------
        struct State
        {
            public float a, b, c, d, e, f; // 변환 행렬 (캔버스와 같은 순서)
            public float alpha;
            public bool additive;
            public FxPaint stroke, fill;
            public float lineWidth;
        }

        State s;
        readonly Stack<State> stack = new Stack<State>();

        public float globalAlpha { get => s.alpha; set => s.alpha = Mathf.Clamp01(value); }
        public string globalCompositeOperation { get => s.additive ? "lighter" : "source-over"; set => s.additive = value == "lighter"; }
        public FxPaint strokeStyle { get => s.stroke; set => s.stroke = value; }
        public FxPaint fillStyle { get => s.fill; set => s.fill = value; }
        public float lineWidth { get => s.lineWidth; set => s.lineWidth = Mathf.Max(0f, value); }
        public string lineCap { get; set; } = "butt";

        // ---------- 경로 ----------
        class SubPath
        {
            public readonly List<Vector2> dev = new List<Vector2>();   // 변환 뒤 (화면 px)
            public readonly List<Vector2> local = new List<Vector2>(); // 변환 전 (그라데이션 계산용)
            public bool closed;
        }

        readonly List<SubPath> path = new List<SubPath>();
        SubPath current;

        // ---------- 출력 ----------
        public readonly FxMeshBuffer additiveOut = new FxMeshBuffer();
        public readonly FxMeshBuffer normalOut = new FxMeshBuffer();

        public void BeginFrame()
        {
            additiveOut.Clear();
            normalOut.Clear();
            stack.Clear();
            ResetState();
            path.Clear();
            current = null;
        }

        void ResetState()
        {
            s = new State { a = 1, d = 1, alpha = 1, stroke = FxPaint.Black, fill = FxPaint.Black, lineWidth = 1 };
        }

        public void save() => stack.Push(s);
        public void restore() { if (stack.Count > 0) s = stack.Pop(); }

        public void translate(float x, float y)
        {
            s.e += s.a * x + s.c * y;
            s.f += s.b * x + s.d * y;
        }

        public void rotate(float angle)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            float a = s.a * cos + s.c * sin, b = s.b * cos + s.d * sin;
            float c = s.a * -sin + s.c * cos, d = s.b * -sin + s.d * cos;
            s.a = a; s.b = b; s.c = c; s.d = d;
        }

        public void scale(float x, float y)
        {
            s.a *= x; s.b *= x;
            s.c *= y; s.d *= y;
        }

        Vector2 T(float x, float y) => new Vector2(s.a * x + s.c * y + s.e, s.b * x + s.d * y + s.f);

        float ScaleFactor => Mathf.Sqrt(Mathf.Abs(s.a * s.d - s.b * s.c));

        public void beginPath()
        {
            path.Clear();
            current = null;
        }

        public void moveTo(float x, float y)
        {
            current = new SubPath();
            path.Add(current);
            Add(x, y);
        }

        public void lineTo(float x, float y)
        {
            if (current == null) { moveTo(x, y); return; }
            Add(x, y);
        }

        void Add(float x, float y)
        {
            current.local.Add(new Vector2(x, y));
            current.dev.Add(T(x, y));
        }

        public void closePath()
        {
            if (current == null || current.local.Count == 0) return;
            current.closed = true;
            var first = current.local[0];
            current = null;
            // 캔버스처럼 다음 그리기는 처음 점에서 이어져요
            var next = new SubPath();
            path.Add(next);
            next.local.Add(first);
            next.dev.Add(T(first.x, first.y));
            current = next;
        }

        public void arc(float x, float y, float r, float start, float end, bool counterClockwise = false)
            => ellipse(x, y, r, r, 0f, start, end, counterClockwise);

        public void ellipse(float x, float y, float rx, float ry, float rotation, float start, float end, bool counterClockwise = false)
        {
            rx = Mathf.Abs(rx); ry = Mathf.Abs(ry);
            float sweep = end - start;
            const float Tau = Mathf.PI * 2f;
            if (!counterClockwise)
            {
                if (sweep >= Tau) sweep = Tau;
                else if (sweep < 0f) sweep = sweep % Tau + Tau;
            }
            else
            {
                if (sweep <= -Tau) sweep = -Tau;
                else if (sweep > 0f) sweep = sweep % Tau - Tau;
            }
            float px = Mathf.Max(rx, ry) * ScaleFactor;
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) * px / 7f), 6, 96);
            float cr = Mathf.Cos(rotation), sr = Mathf.Sin(rotation);
            for (int i = 0; i <= n; i++)
            {
                float t = start + sweep * i / n;
                float ex = Mathf.Cos(t) * rx, ey = Mathf.Sin(t) * ry;
                float lx = x + ex * cr - ey * sr, ly = y + ex * sr + ey * cr;
                // 캔버스처럼 이전 점이 있으면 선으로 이어요
                if (i == 0 && current == null) moveTo(lx, ly);
                else lineTo(lx, ly);
            }
        }

        public void quadraticCurveTo(float cpx, float cpy, float x, float y)
        {
            if (current == null || current.local.Count == 0) { moveTo(cpx, cpy); }
            var p0 = current.local[current.local.Count - 1];
            const int n = 14;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                lineTo(u * u * p0.x + 2f * u * t * cpx + t * t * x, u * u * p0.y + 2f * u * t * cpy + t * t * y);
            }
        }

        public void rect(float x, float y, float w, float h)
        {
            moveTo(x, y); lineTo(x + w, y); lineTo(x + w, y + h); lineTo(x, y + h); closePath();
        }

        public void fillRect(float x, float y, float w, float h)
        {
            var saved = new List<SubPath>(path);
            var savedCurrent = current;
            path.Clear(); current = null;
            rect(x, y, w, h);
            fill();
            path.Clear(); path.AddRange(saved); current = savedCurrent;
        }

        public void strokeRect(float x, float y, float w, float h)
        {
            var saved = new List<SubPath>(path);
            var savedCurrent = current;
            path.Clear(); current = null;
            rect(x, y, w, h);
            stroke();
            path.Clear(); path.AddRange(saved); current = savedCurrent;
        }

        // ---------- 채우기 ----------

        public FxGradient createLinearGradient(float x0, float y0, float x1, float y1) => FxGradient.Linear(x0, y0, x1, y1);
        public FxGradient createRadialGradient(float x0, float y0, float r0, float x1, float y1, float r1) => FxGradient.Radial(x0, y0, r0, x1, y1, r1);

        FxMeshBuffer Out => s.additive ? additiveOut : normalOut;

        Color32 ColorAt(FxPaint paint, Vector2 local)
        {
            var c = paint.At(local);
            c.a *= s.alpha;
            return c;
        }

        public void fill()
        {
            var paint = s.fill;
            if (paint == null) return;
            foreach (var sp in path)
            {
                int n = sp.dev.Count;
                if (n >= 2 && sp.dev[n - 1] == sp.dev[0]) n--; // 닫는 점 중복
                if (n < 3) continue;
                if (paint.IsGradient && !paint.gradient.radial && IsConvex(sp.dev, n)) FillLinearBands(sp, n, paint);
                else if (paint.IsGradient && IsConvex(sp.dev, n)) FillFanRings(sp, n, paint, 6);
                else if (IsConvex(sp.dev, n)) FillFanRings(sp, n, paint, 1);
                else FillEarClip(sp, n, paint);
            }
        }

        static bool IsConvex(List<Vector2> pts, int n)
        {
            int sign = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % n], c = pts[(i + 2) % n];
                float cross = (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);
                if (Mathf.Abs(cross) < 1e-4f) continue;
                int sg = cross > 0 ? 1 : -1;
                if (sign == 0) sign = sg;
                else if (sg != sign) return false;
            }
            return true;
        }

        /// <summary>가운데에서 부채꼴로 채우기. rings 가 크면 그라데이션이 고르게 보여요.</summary>
        void FillFanRings(SubPath sp, int n, FxPaint paint, int rings)
        {
            Vector2 cd = Vector2.zero, cl = Vector2.zero;
            for (int i = 0; i < n; i++) { cd += sp.dev[i]; cl += sp.local[i]; }
            cd /= n; cl /= n;
            // 원형 그라데이션은 그라데이션 가운데를 부채 중심으로 (원·도넛 모양이 정확해져요)
            if (paint.gradient != null && paint.gradient.radial)
            {
                var g = new Vector2(paint.gradient.x1, paint.gradient.y1);
                if ((g - cl).sqrMagnitude < 4f * 4f + 1f) { cl = g; cd = T(g.x, g.y); }
            }
            var o = Out;
            int baseIndex = o.verts.Count;
            o.Add(cd, ColorAt(paint, cl));
            for (int r = 1; r <= rings; r++)
            {
                float t = r / (float)rings;
                for (int i = 0; i < n; i++)
                {
                    var pd = Vector2.Lerp(cd, sp.dev[i], t);
                    var pl = Vector2.Lerp(cl, sp.local[i], t);
                    o.Add(pd, ColorAt(paint, pl));
                }
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                o.Tri(baseIndex, baseIndex + 1 + i, baseIndex + 1 + j);
            }
            for (int r = 1; r < rings; r++)
            {
                int inner = baseIndex + 1 + (r - 1) * n, outer = baseIndex + 1 + r * n;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    o.Tri(inner + i, outer + i, outer + j);
                    o.Tri(inner + i, outer + j, inner + j);
                }
            }
        }

        /// <summary>
        /// 선형 그라데이션: 색이 바뀌는 지점마다 모양을 띠로 잘라서 채워요 (띠 안에서는 색이 곧게 변해서 정확해요).
        /// </summary>
        void FillLinearBands(SubPath sp, int n, FxPaint paint)
        {
            var g = paint.gradient;
            Vector2 origin = new Vector2(g.x0, g.y0), axis = new Vector2(g.x1 - g.x0, g.y1 - g.y0);
            float len2 = axis.sqrMagnitude;
            if (len2 < 1e-6f) { FillFanRings(sp, n, paint, 1); return; }
            var poly = new List<Vector2>(n);
            for (int i = 0; i < n; i++) poly.Add(sp.local[i]);
            var cuts = new List<float> { float.NegativeInfinity };
            foreach (float st in g.Stops) cuts.Add(st);
            cuts.Add(float.PositiveInfinity);
            float Tof(Vector2 q) => Vector2.Dot(q - origin, axis) / len2;
            var o = Out;
            for (int k = 0; k + 1 < cuts.Count; k++)
            {
                if (cuts[k + 1] <= cuts[k]) continue;
                var band = ClipT(ClipT(poly, Tof, cuts[k], true), Tof, cuts[k + 1], false);
                if (band.Count < 3) continue;
                int baseIndex = o.verts.Count;
                foreach (var q in band) o.Add(T(q.x, q.y), ColorAt(paint, q));
                for (int i = 1; i + 1 < band.Count; i++) o.Tri(baseIndex, baseIndex + i, baseIndex + i + 1);
            }
        }

        /// <summary>볼록 다각형을 t >= limit (keepAbove) 또는 t <= limit 쪽만 남기고 잘라요.</summary>
        static List<Vector2> ClipT(List<Vector2> poly, Func<Vector2, float> tof, float limit, bool keepAbove)
        {
            if (float.IsInfinity(limit) || poly.Count == 0) return poly;
            var outList = new List<Vector2>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float ta = tof(a) - limit, tb = tof(b) - limit;
                if (!keepAbove) { ta = -ta; tb = -tb; }
                bool ina = ta >= 0f, inb = tb >= 0f;
                if (ina) outList.Add(a);
                if (ina != inb) outList.Add(Vector2.Lerp(a, b, ta / (ta - tb)));
            }
            return outList;
        }

        /// <summary>오목한 모양 채우기 (귀 자르기).</summary>
        void FillEarClip(SubPath sp, int n, FxPaint paint)
        {
            var o = Out;
            int baseIndex = o.verts.Count;
            for (int i = 0; i < n; i++) o.Add(sp.dev[i], ColorAt(paint, sp.local[i]));
            var idx = new List<int>(n);
            for (int i = 0; i < n; i++) idx.Add(i);
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = sp.dev[i]; var b = sp.dev[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            float orient = area >= 0 ? 1f : -1f;
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool clipped = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int i0 = idx[(k + idx.Count - 1) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                    Vector2 a = sp.dev[i0], b = sp.dev[i1], c = sp.dev[i2];
                    float cross = ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * orient;
                    if (cross <= 0f) continue;
                    bool inside = false;
                    foreach (int m in idx)
                    {
                        if (m == i0 || m == i1 || m == i2) continue;
                        if (InTri(sp.dev[m], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    o.Tri(baseIndex + i0, baseIndex + i1, baseIndex + i2);
                    idx.RemoveAt(k);
                    clipped = true;
                    break;
                }
                if (!clipped) break; // 꼬인 모양: 남은 건 부채꼴로
            }
            for (int k = 1; k + 1 < idx.Count; k++) o.Tri(baseIndex + idx[0], baseIndex + idx[k], baseIndex + idx[k + 1]);
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        // ---------- 선 ----------

        public void stroke()
        {
            var paint = s.stroke;
            if (paint == null) return;
            float half = s.lineWidth * ScaleFactor * 0.5f;
            if (half <= 0.05f) return;
            foreach (var sp in path)
            {
                int n = sp.dev.Count;
                bool closed = sp.closed;
                if (closed && n >= 2 && sp.dev[n - 1] == sp.dev[0]) n--;
                if (n < 2) continue;
                StrokeStrip(sp, n, closed, paint, half);
            }
        }

        void StrokeStrip(SubPath sp, int n, bool closed, FxPaint paint, float half)
        {
            var o = Out;
            int baseIndex = o.verts.Count;
            int count = closed ? n + 1 : n;
            for (int k = 0; k < count; k++)
            {
                int i = k % n;
                Vector2 p = sp.dev[i];
                Vector2 prev = closed || i > 0 ? sp.dev[(i - 1 + n) % n] : p;
                Vector2 next = closed || i < n - 1 ? sp.dev[(i + 1) % n] : p;
                Vector2 d0 = (p - prev), d1 = (next - p);
                if (d0.sqrMagnitude < 1e-6f) d0 = d1;
                if (d1.sqrMagnitude < 1e-6f) d1 = d0;
                d0.Normalize(); d1.Normalize();
                Vector2 n0 = new Vector2(-d0.y, d0.x), n1 = new Vector2(-d1.y, d1.x);
                Vector2 m = n0 + n1;
                float len = half;
                if (m.sqrMagnitude < 1e-6f) m = n1;
                else
                {
                    m.Normalize();
                    float dot = Vector2.Dot(m, n1);
                    len = half / Mathf.Max(0.5f, dot); // 뾰족한 꺾임은 최대 2배까지
                }
                var col = ColorAt(paint, sp.local[i]);
                o.Add(p + m * len, col);
                o.Add(p - m * len, col);
            }
            for (int k = 0; k + 1 < count; k++)
            {
                int a = baseIndex + k * 2;
                o.Tri(a, a + 1, a + 2);
                o.Tri(a + 1, a + 3, a + 2);
            }
        }
    }

    /// <summary>색 또는 그라데이션 (캔버스의 strokeStyle·fillStyle 값).</summary>
    public class FxPaint
    {
        public Color color;
        public FxGradient gradient;
        public bool IsGradient => gradient != null;

        public static readonly FxPaint Black = new FxPaint { color = Color.black };

        public Color At(Vector2 local) => gradient != null ? gradient.At(local) : color;

        public static implicit operator FxPaint(Color c) => new FxPaint { color = c };
        public static implicit operator FxPaint(FxGradient g) => new FxPaint { gradient = g };
        public static implicit operator FxPaint(string css) => new FxPaint { color = FxColor.Parse(css) };
    }

    /// <summary>선형·원형 그라데이션 (캔버스 createLinearGradient / createRadialGradient).</summary>
    public class FxGradient
    {
        public bool radial;
        public float x0, y0, r0, x1, y1, r1;
        readonly List<float> stops = new List<float>();
        readonly List<Color> colors = new List<Color>();

        public static FxGradient Linear(float x0, float y0, float x1, float y1) => new FxGradient { x0 = x0, y0 = y0, x1 = x1, y1 = y1 };
        public static FxGradient Radial(float x0, float y0, float r0, float x1, float y1, float r1)
            => new FxGradient { radial = true, x0 = x0, y0 = y0, r0 = r0, x1 = x1, y1 = y1, r1 = r1 };

        public void addColorStop(float offset, Color c)
        {
            int i = 0;
            while (i < stops.Count && stops[i] <= offset) i++;
            stops.Insert(i, Mathf.Clamp01(offset));
            colors.Insert(i, c);
        }

        public void addColorStop(float offset, string css) => addColorStop(offset, FxColor.Parse(css));

        /// <summary>색이 바뀌는 지점들 (0~1).</summary>
        public IEnumerable<float> Stops => stops;

        public Color At(Vector2 p)
        {
            if (stops.Count == 0) return Color.clear;
            float t;
            if (radial)
            {
                float d = Vector2.Distance(p, new Vector2(x1, y1));
                t = Mathf.Abs(r1 - r0) < 1e-4f ? (d <= r1 ? 0f : 1f) : (d - r0) / (r1 - r0);
            }
            else
            {
                Vector2 axis = new Vector2(x1 - x0, y1 - y0);
                float len2 = axis.sqrMagnitude;
                t = len2 < 1e-6f ? 0f : Vector2.Dot(p - new Vector2(x0, y0), axis) / len2;
            }
            t = Mathf.Clamp01(t);
            if (t <= stops[0]) return colors[0];
            for (int i = 1; i < stops.Count; i++)
            {
                if (t <= stops[i])
                {
                    float k = (t - stops[i - 1]) / Mathf.Max(1e-5f, stops[i] - stops[i - 1]);
                    return Color.Lerp(colors[i - 1], colors[i], k);
                }
            }
            return colors[colors.Count - 1];
        }
    }

    /// <summary>CSS 색 글자('#fde047', 'rgba(1,2,3,0.5)')와 숫자 색.</summary>
    public static class FxColor
    {
        static readonly Dictionary<string, Color> cache = new Dictionary<string, Color>();

        /// <summary>rgba(r, g, b, a) 와 같아요 (r·g·b 0~255, a 0~1).</summary>
        public static Color Rgba(float r, float g, float b, float a) => new Color(r / 255f, g / 255f, b / 255f, Mathf.Clamp01(a));

        public static Color Parse(string css)
        {
            if (string.IsNullOrEmpty(css)) return Color.black;
            if (cache.TryGetValue(css, out var cached)) return cached;
            Color c = Color.black;
            string sv = css.Trim();
            if (sv.StartsWith("#"))
            {
                string h = sv.Substring(1);
                if (h.Length == 3) h = new string(new[] { h[0], h[0], h[1], h[1], h[2], h[2] });
                if (h.Length >= 6 && uint.TryParse(h.Substring(0, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint v))
                    c = new Color(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f, (v & 0xFF) / 255f, 1f);
            }
            else if (sv.StartsWith("rgb"))
            {
                int open = sv.IndexOf('('), close = sv.LastIndexOf(')');
                if (open > 0 && close > open)
                {
                    var parts = sv.Substring(open + 1, close - open - 1).Split(',');
                    float P(int i, float def) => i < parts.Length && float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : def;
                    c = new Color(P(0, 0) / 255f, P(1, 0) / 255f, P(2, 0) / 255f, Mathf.Clamp01(P(3, 1)));
                }
            }
            if (cache.Count < 512) cache[css] = c;
            return c;
        }
    }

    /// <summary>한 프레임 동안 모은 삼각형들.</summary>
    public class FxMeshBuffer
    {
        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Color32> colors = new List<Color32>();
        public readonly List<int> tris = new List<int>();

        public void Clear() { verts.Clear(); colors.Clear(); tris.Clear(); }

        /// <summary>캔버스 px → 월드 좌표 (y 뒤집기).</summary>
        public void Add(Vector2 px, Color32 c)
        {
            verts.Add(new Vector3(px.x / FxSystem.PxPerUnit, -px.y / FxSystem.PxPerUnit, 0f));
            colors.Add(c);
        }

        public void Tri(int a, int b, int c) { tris.Add(a); tris.Add(b); tris.Add(c); }

        public void Apply(Mesh mesh)
        {
            mesh.Clear();
            if (verts.Count == 0) return;
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }
    }
}
