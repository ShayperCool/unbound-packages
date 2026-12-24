// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Notifications.Android
{
    internal static class AndroidNotificationExtensions
    {
        private static readonly DateTime s_UnixEpochUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long ToUnixMilliseconds(this DateTime dateTime)
        {
            DateTime utc = dateTime.Kind == DateTimeKind.Utc
                ? dateTime
                : dateTime.ToUniversalTime();
            return (long)(utc - s_UnixEpochUtc).TotalMilliseconds;
        }

        public static DateTime FromUnixMilliseconds(long milliseconds)
        {
            return s_UnixEpochUtc.AddMilliseconds(milliseconds).ToLocalTime();
        }

        public static int ToAndroidArgb(this Color color)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt(color.a * 255f), 0, 255);
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255);
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        public static Color FromAndroidArgb(int argb)
        {
            float a = ((argb >> 24) & 0xFF) / 255f;
            float r = ((argb >> 16) & 0xFF) / 255f;
            float g = ((argb >> 8) & 0xFF) / 255f;
            float b = (argb & 0xFF) / 255f;
            return new Color(r, g, b, a);
        }
    }
}
