using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 간판 글자: 한글을 자모로 나눠 막대로 만든 로우폴리 글자 (글꼴 없이). 앞면은 -Z 쪽.
    /// 겹모음(ㅘ ㅝ 등)과 겹받침은 안 됨: 간판에 쓰는 낱말만
    /// </summary>
    internal static class LowPolyHangul
    {
        private const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        private const string Vowels = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        private const string Finals = " ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
        private const string Doubles = "ㄲㄸㅃㅆㅉ", Singles = "ㄱㄷㅂㅅㅈ";

        // 한 칸(0~1, 위가 1) 안의 획. 획은 ";"로, 점은 " "로, 좌표는 ","로 나눔
        private static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
        {
            { 'ㄱ', "0,1 1,1 1,0" }, { 'ㄴ', "0,1 0,0 1,0" }, { 'ㄷ', "1,1 0,1 0,0 1,0" }, { 'ㄹ', "0,1 1,1 1,.5 0,.5 0,0 1,0" },
            { 'ㅁ', "0,0 0,1 1,1 1,0 0,0" }, { 'ㅂ', "0,1 0,0 1,0 1,1;0,.5 1,.5" }, { 'ㅅ', ".5,1 0,0;.5,.8 1,0" },
            { 'ㅇ', ".3,0 0,.3 0,.7 .3,1 .7,1 1,.7 1,.3 .7,0 .3,0" }, { 'ㅈ', "0,1 1,1;.5,1 0,0;.5,.8 1,0" },
            { 'ㅊ', ".25,1.05 .75,1.05;0,.75 1,.75;.5,.75 0,0;.5,.6 1,0" }, { 'ㅋ', "0,1 1,1 1,0;0,.5 1,.5" },
            { 'ㅌ', "1,1 0,1 0,0 1,0;0,.5 1,.5" }, { 'ㅍ', "0,1 1,1;0,0 1,0;.3,1 .3,0;.7,1 .7,0" },
            { 'ㅎ', ".3,1.05 .7,1.05;0,.8 1,.8;.3,0 .05,.2 .05,.4 .3,.6 .7,.6 .95,.4 .95,.2 .7,0 .3,0" },
            { 'ㅏ', ".3,0 .3,1;.3,.5 1,.5" }, { 'ㅑ', ".3,0 .3,1;.3,.68 1,.68;.3,.34 1,.34" }, { 'ㅓ', ".8,0 .8,1;.1,.5 .8,.5" },
            { 'ㅕ', ".8,0 .8,1;.1,.68 .8,.68;.1,.34 .8,.34" }, { 'ㅐ', ".1,0 .1,1;.9,0 .9,1;.1,.5 .9,.5" }, { 'ㅔ', ".45,0 .45,1;1,0 1,1;0,.5 .45,.5" },
            { 'ㅖ', ".45,0 .45,1;1,0 1,1;0,.68 .45,.68;0,.34 .45,.34" }, { 'ㅣ', ".6,0 .6,1" }, { 'ㅗ', "0,0 1,0;.5,0 .5,1" }, { 'ㅛ', "0,0 1,0;.32,0 .32,1;.68,0 .68,1" }, { 'ㅜ', "0,1 1,1;.5,1 .5,0" },
            { 'ㅠ', "0,1 1,1;.32,1 .32,0;.68,1 .68,0" }, { 'ㅡ', "0,.5 1,.5" },
        };

        /// <summary>낱말. center = 가운데, size = 글자 한 칸 높이, vertical = 위에서 아래로 쓰기</summary>
        public static void Word(LowPolyMesh m, string word, Vector3 center, float size, float depth = 0.05f, bool vertical = false)
        {
            float step = size * (vertical ? 1.22f : 1.24f);
            for (int i = 0; i < word.Length; i++)
            {
                float d = (i - (word.Length - 1) * 0.5f) * step;
                Syllable(m, word[i], center + (vertical ? Vector3.down : Vector3.right) * d, size, depth);
            }
        }

        private static void Syllable(LowPolyMesh m, char c, Vector3 center, float size, float depth)
        {
            int code = c - 0xAC00;
            if (code < 0 || code > 11171) throw new ArgumentException($"한글이 아님: {c}");
            char first = Initials[code / 588], vowel = Vowels[code % 588 / 28], last = Finals[code % 28];
            void Put(char jamo, float x0, float y0, float x1, float y1) => Jamo(m, jamo, Rect.MinMaxRect(x0, y0, x1, y1), center, size, depth);
            bool below = "ㅗㅛㅜㅠㅡ".IndexOf(vowel) >= 0, closed = last != ' ';
            if (below)
            {
                Put(first, 0.14f, closed ? 0.68f : 0.5f, 0.86f, 1f);
                if (closed) Put(vowel, 0f, 0.38f, 1f, 0.54f); else Put(vowel, 0f, 0.04f, 1f, 0.34f);
                if (closed) Put(last, 0.16f, 0f, 0.84f, 0.24f);
            }
            else
            {
                Put(first, 0f, closed ? 0.56f : 0.16f, 0.56f, closed ? 0.98f : 0.86f);
                Put(vowel, 0.68f, closed ? 0.48f : 0f, 1f, 1f);
                if (closed) Put(last, 0.2f, 0f, 0.96f, 0.33f);
            }
        }

        private static void Jamo(LowPolyMesh m, char jamo, Rect r, Vector3 center, float size, float depth)
        {
            int twin = Doubles.IndexOf(jamo);
            if (twin >= 0)
            {
                float w = r.width * 0.4f;
                Jamo(m, Singles[twin], new Rect(r.x, r.y, w, r.height), center, size, depth);
                Jamo(m, Singles[twin], new Rect(r.xMax - w, r.y, w, r.height), center, size, depth);
                return;
            }
            if (!Strokes.TryGetValue(jamo, out string all)) throw new ArgumentException($"간판 글자에 없는 자모: {jamo}");
            float thick = size * 0.1f;
            foreach (string stroke in all.Split(';'))
            {
                string[] points = stroke.Split(' ');
                for (int i = 0; i + 1 < points.Length; i++)
                {
                    Vector3 a = At(points[i]), b = At(points[i + 1]), end = (b - a).normalized * thick * 0.5f;
                    m.Bar(a - end, b + end, thick, depth, Vector3.forward);
                }
            }
            Vector3 At(string p)
            {
                string[] xy = p.Split(',');
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                float x = r.x + float.Parse(xy[0], inv) * r.width, y = r.y + float.Parse(xy[1], inv) * r.height;
                return center + new Vector3(x - 0.5f, y - 0.5f, 0f) * size;
            }
        }
    }
}
