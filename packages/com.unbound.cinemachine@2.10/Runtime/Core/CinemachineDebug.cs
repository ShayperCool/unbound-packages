// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Cinemachine.Utility
{
    public class CinemachineDebug
    {
        public delegate void OnGUIDelegate();
        public static OnGUIDelegate OnGUIHandlers;

        private static HashSet<UnityEngine.Object> mClients;
        private static readonly List<StringBuilder> mAvailableStringBuilders = new List<StringBuilder>();

        public static void ReleaseScreenPos(UnityEngine.Object client)
        {
            if (mClients != null && mClients.Contains(client))
                mClients.Remove(client);
        }

        public static Rect GetScreenPos(UnityEngine.Object client, string text, GUIStyle style)
        {
            if (mClients == null)
                mClients = new HashSet<UnityEngine.Object>();
            if (!mClients.Contains(client))
                mClients.Add(client);

            Vector2 pos = Vector2.zero;
            Vector2 size = style != null ? style.CalcSize(new GUIContent(text)) : new Vector2(200f, 20f);
            if (mClients != null)
            {
                int idx = 0;
                foreach (var c in mClients)
                {
                    if (c == client)
                        break;
                    idx++;
                }
                pos.y = idx * size.y;
            }
            return new Rect(pos, size);
        }

        public static StringBuilder SBFromPool()
        {
            if (mAvailableStringBuilders.Count == 0)
                return new StringBuilder();
            int last = mAvailableStringBuilders.Count - 1;
            StringBuilder sb = mAvailableStringBuilders[last];
            mAvailableStringBuilders.RemoveAt(last);
            sb.Length = 0;
            return sb;
        }

        public static void ReturnToPool(StringBuilder sb)
        {
            if (sb != null)
            {
                sb.Length = 0;
                mAvailableStringBuilders.Add(sb);
            }
        }
    }
}
