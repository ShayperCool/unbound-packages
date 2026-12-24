// Clean-room Unbound TMP_LinkInfo, TMP_WordInfo, TMP_MeshInfo, TMP_TextInfo (MIT License)
using System;
using UnityEngine;

namespace TMPro
{
    public partial struct TMP_LinkInfo
    {
        public TMP_Text textComponent;
        public int hashCode;
        public int linkIdFirstCharacterIndex;
        public int linkIdLength;
        public int linkTextfirstCharacterIndex;
        public int linkTextLength;
        internal char[] linkID;

        internal void SetLinkID(char[] text, int startIndex, int length)
        {
            if (linkID == null || linkID.Length < length)
                linkID = new char[length];
            for (int i = 0; i < length; i++)
                linkID[i] = text[startIndex + i];
            linkIdLength = length;
            hashCode = 0;
            for (int i = 0; i < length; i++)
                hashCode = ((hashCode << 5) + hashCode) ^ linkID[i];
        }

        public string GetLinkText()
        {
            if (textComponent == null || textComponent.textInfo == null || linkTextLength <= 0)
                return string.Empty;
            var chars = textComponent.textInfo.characterInfo;
            int maxLen = Math.Min(linkTextLength, textComponent.textInfo.characterCount - linkTextfirstCharacterIndex);
            if (maxLen <= 0) return string.Empty;
            char[] buf = new char[maxLen];
            for (int i = 0; i < maxLen; i++)
                buf[i] = chars[linkTextfirstCharacterIndex + i].character;
            return new string(buf);
        }

        public string GetLink() => GetLinkText();

        public string GetLinkID()
        {
            if (linkID == null || linkIdLength <= 0)
                return string.Empty;
            return new string(linkID, 0, linkIdLength);
        }
    }

    public partial struct TMP_WordInfo
    {
        public TMP_Text textComponent;
        public int firstCharacterIndex;
        public int lastCharacterIndex;
        public int characterCount;

        public string GetWord()
        {
            if (textComponent == null || textComponent.textInfo == null || characterCount <= 0)
                return string.Empty;
            var chars = textComponent.textInfo.characterInfo;
            int len = Math.Min(characterCount, textComponent.textInfo.characterCount - firstCharacterIndex);
            if (len <= 0) return string.Empty;
            char[] buf = new char[len];
            for (int i = 0; i < len; i++)
                buf[i] = chars[firstCharacterIndex + i].character;
            return new string(buf);
        }
    }
}
