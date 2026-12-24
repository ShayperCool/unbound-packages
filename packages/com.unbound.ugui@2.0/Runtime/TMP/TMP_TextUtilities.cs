// Clean-room Unbound TMP_TextUtilities (MIT License)
using UnityEngine;

namespace TMPro
{
    public static partial class TMP_TextUtilities
    {
        public static int GetSimpleHashCode(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int hashCode = 0;
            for (int i = 0; i < s.Length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ s[i];
            return hashCode;
        }

        public static uint GetSimpleHashCodeLowercase(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0u;
            uint hashCode = 0u;
            for (int i = 0; i < s.Length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ ToLowerFast(s[i]);
            return hashCode;
        }

        public static uint GetHashCodeCaseInSensitive(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0u;
            uint hashCode = 0u;
            for (int i = 0; i < s.Length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ ToUpperFast(s[i]);
            return hashCode;
        }

        public static int GetHashCode(string s) => GetSimpleHashCode(s);

        public static int GetHashCodeCaseSensitive(string s) => GetSimpleHashCode(s);

        public static char ToLowerFast(char c) => (c >= 'A' && c <= 'Z') ? (char)(c + 32) : c;
        public static char ToUpperFast(char c) => (c >= 'a' && c <= 'z') ? (char)(c - 32) : c;

        public static int HexToInt(char hex)
        {
            if (hex >= '0' && hex <= '9') return hex - '0';
            if (hex >= 'a' && hex <= 'f') return hex - 'a' + 10;
            if (hex >= 'A' && hex <= 'F') return hex - 'A' + 10;
            return 15;
        }

        public static int StringHexToInt(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int value = 0;
            for (int i = 0; i < s.Length; i++)
                value = (value << 4) | (HexToInt(s[i]) & 0xF);
            return value;
        }

        public static float DistanceToLine(Vector3 a, Vector3 b, Vector3 point)
        {
            Vector3 ab = b - a;
            float sqrLen = ab.sqrMagnitude;
            if (sqrLen < 1e-6f) return Vector3.Distance(a, point);
            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / sqrLen);
            return Vector3.Distance(point, a + ab * t);
        }

        private static bool ScreenToLocal(TMP_Text text, Vector3 position, Camera camera, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (text == null || text.rectTransform == null) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(text.rectTransform, position, camera, out localPoint);
        }

        public static int FindIntersectingCharacter(TMP_Text text, Vector3 position, Camera camera, bool visibleOnly)
        {
            if (text == null || text.textInfo == null) return -1;
            if (!ScreenToLocal(text, position, camera, out Vector2 local)) return -1;
            var chars = text.textInfo.characterInfo;
            int count = text.textInfo.characterCount;
            for (int i = 0; i < count; i++)
            {
                if (visibleOnly && !chars[i].isVisible) continue;
                if (local.x >= chars[i].bottomLeft.x && local.x <= chars[i].topRight.x &&
                    local.y >= chars[i].bottomLeft.y && local.y <= chars[i].topRight.y)
                    return i;
            }
            return -1;
        }

        public static int FindNearestCharacter(TMP_Text text, Vector3 position, Camera camera, bool visibleOnly)
        {
            if (text == null || text.textInfo == null || text.textInfo.characterCount == 0) return -1;
            if (!ScreenToLocal(text, position, camera, out Vector2 local)) return -1;
            var chars = text.textInfo.characterInfo;
            int count = text.textInfo.characterCount;
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (visibleOnly && !chars[i].isVisible) continue;
                Vector2 center = (chars[i].bottomLeft + chars[i].topRight) * 0.5f;
                float d = (center - local).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        public static int FindNearestCharacterOnLine(TMP_Text text, Vector3 position, int line, Camera camera, bool visibleOnly)
        {
            if (text == null || text.textInfo == null || line < 0 || line >= text.textInfo.lineCount) return -1;
            if (!ScreenToLocal(text, position, camera, out Vector2 local)) return -1;
            var li = text.textInfo.lineInfo[line];
            var chars = text.textInfo.characterInfo;
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = li.firstCharacterIndex; i <= li.lastCharacterIndex && i < text.textInfo.characterCount; i++)
            {
                if (visibleOnly && !chars[i].isVisible) continue;
                float cx = (chars[i].bottomLeft.x + chars[i].topRight.x) * 0.5f;
                float d = Mathf.Abs(cx - local.x);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        public static int FindIntersectingLine(TMP_Text text, Vector3 position, Camera camera)
        {
            if (text == null || text.textInfo == null) return -1;
            if (!ScreenToLocal(text, position, camera, out Vector2 local)) return -1;
            for (int i = 0; i < text.textInfo.lineCount; i++)
            {
                var li = text.textInfo.lineInfo[i];
                if (local.y <= li.ascender && local.y >= li.descender)
                    return i;
            }
            return -1;
        }

        public static int FindNearestLine(TMP_Text text, Vector3 position, Camera camera)
        {
            if (text == null || text.textInfo == null || text.textInfo.lineCount == 0) return -1;
            if (!ScreenToLocal(text, position, camera, out Vector2 local)) return -1;
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < text.textInfo.lineCount; i++)
            {
                var li = text.textInfo.lineInfo[i];
                float cy = (li.ascender + li.descender) * 0.5f;
                float d = Mathf.Abs(cy - local.y);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        public static int FindIntersectingWord(TMP_Text text, Vector3 position, Camera camera)
        {
            int charIdx = FindIntersectingCharacter(text, position, camera, true);
            if (charIdx < 0) return -1;
            for (int i = 0; i < text.textInfo.wordCount; i++)
            {
                var w = text.textInfo.wordInfo[i];
                if (charIdx >= w.firstCharacterIndex && charIdx <= w.lastCharacterIndex)
                    return i;
            }
            return -1;
        }

        public static int FindNearestWord(TMP_Text text, Vector3 position, Camera camera)
        {
            int charIdx = FindNearestCharacter(text, position, camera, true);
            if (charIdx < 0) return -1;
            for (int i = 0; i < text.textInfo.wordCount; i++)
            {
                var w = text.textInfo.wordInfo[i];
                if (charIdx >= w.firstCharacterIndex && charIdx <= w.lastCharacterIndex)
                    return i;
            }
            return -1;
        }

        public static int FindIntersectingLink(TMP_Text text, Vector3 position, Camera camera)
        {
            int charIdx = FindIntersectingCharacter(text, position, camera, true);
            if (charIdx < 0) return -1;
            for (int i = 0; i < text.textInfo.linkCount; i++)
            {
                var lk = text.textInfo.linkInfo[i];
                if (charIdx >= lk.linkTextfirstCharacterIndex && charIdx < lk.linkTextfirstCharacterIndex + lk.linkTextLength)
                    return i;
            }
            return -1;
        }

        public static int FindNearestLink(TMP_Text text, Vector3 position, Camera camera)
        {
            int charIdx = FindNearestCharacter(text, position, camera, true);
            if (charIdx < 0) return -1;
            for (int i = 0; i < text.textInfo.linkCount; i++)
            {
                var lk = text.textInfo.linkInfo[i];
                if (charIdx >= lk.linkTextfirstCharacterIndex && charIdx < lk.linkTextfirstCharacterIndex + lk.linkTextLength)
                    return i;
            }
            return -1;
        }

        public static int GetCursorIndexFromPosition(TMP_Text textComponent, Vector3 position, Camera camera)
        {
            int idx = FindNearestCharacter(textComponent, position, camera, false);
            return idx < 0 ? 0 : idx;
        }

        public static int GetCursorIndexFromPosition(TMP_Text textComponent, Vector3 position, Camera camera, out CaretPosition cursor)
        {
            cursor = CaretPosition.None;
            int idx = FindNearestCharacter(textComponent, position, camera, false);
            if (idx < 0) return 0;
            cursor = CaretPosition.Left;
            return idx;
        }

        public static bool IsIntersectingRectTransform(RectTransform rectTransform, Vector3 position, Camera camera)
        {
            if (rectTransform == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, position, camera);
        }

        public static bool ScreenPointToWorldPointInRectangle(Transform transform, Vector2 screenPoint, Camera cam, out Vector3 worldPoint)
        {
            if (transform is RectTransform rt)
                return RectTransformUtility.ScreenPointToWorldPointInRectangle(rt, screenPoint, cam, out worldPoint);
            worldPoint = Vector3.zero;
            return false;
        }

        public partial struct LineSegment
        {
            public Vector3 Point1;
            public Vector3 Point2;
            public LineSegment(Vector3 p1, Vector3 p2) { Point1 = p1; Point2 = p2; }
        }

        public static bool IntersectLinePlane(LineSegment line, Vector3 point, Vector3 normal, out Vector3 intersectingPoint)
        {
            Vector3 dir = line.Point2 - line.Point1;
            float denom = Vector3.Dot(dir, normal);
            if (Mathf.Abs(denom) < 1e-6f)
            {
                intersectingPoint = Vector3.zero;
                return false;
            }
            float t = Vector3.Dot(point - line.Point1, normal) / denom;
            intersectingPoint = line.Point1 + dir * t;
            return true;
        }
    }
}
