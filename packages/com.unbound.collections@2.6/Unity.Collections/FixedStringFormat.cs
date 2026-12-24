using System;

namespace Unity.Collections
{
    public static class FixedString
    {
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, int arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, int arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, int arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, int arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, float arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, float arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, float arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, float arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, string arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, string arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, string arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, int arg0, string arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, int arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, int arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, int arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, int arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, float arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, float arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, float arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, float arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, string arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, string arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, string arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, float arg0, string arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            dest.AppendFormat(in formatString, in a0);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, int arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, int arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, int arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, int arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, float arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, float arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, float arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, float arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, string arg1)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, string arg1, int arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, string arg1, float arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format(FixedString128Bytes formatString, string arg0, string arg1, string arg2)
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, int arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, float arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, int arg0, string arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, int arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, float arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, float arg0, string arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, int arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, float arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, int arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, int arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, int arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, float arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, float arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, float arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, string arg2, int arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, string arg2, float arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format(FixedString512Bytes formatString, string arg0, string arg1, string arg2, string arg3)
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, int arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, float arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, string arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, T1 arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, T1 arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, T1 arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, int arg0, T1 arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, int arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, float arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, string arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, T1 arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, T1 arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, T1 arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, float arg0, T1 arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, int arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, float arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, string arg1, T1 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, T1 arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, T1 arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, T1 arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, string arg0, T1 arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            dest.AppendFormat(in formatString, in arg0);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, int arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, int arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, int arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, int arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, float arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, float arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, float arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, float arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, string arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, string arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, string arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1>(FixedString128Bytes formatString, T1 arg0, string arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, int arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, float arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, string arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, int arg0, T1 arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, int arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, float arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, string arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, float arg0, T1 arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, int arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, float arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, int arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, float arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, string arg2, T1 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, T1 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, T1 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, string arg1, T1 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, string arg0, T1 arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, int arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, float arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1>(FixedString512Bytes formatString, T1 arg0, string arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in a3);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, int arg0, T1 arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, float arg0, T1 arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, string arg0, T1 arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, int arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, float arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, string arg1, T2 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, T2 arg1) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            dest.AppendFormat(in formatString, in arg0, in arg1);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, T2 arg1, int arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, T2 arg1, float arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2>(FixedString128Bytes formatString, T1 arg0, T2 arg1, string arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, int arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, float arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, string arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, int arg0, T1 arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, int arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, float arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, string arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, float arg0, T1 arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, int arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, float arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, string arg1, T1 arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in a0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in a0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, string arg0, T1 arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, int arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, float arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, int arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, float arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, string arg2, T2 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in a1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, T2 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, T2 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, string arg1, T2 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, int arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, int arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, int arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, float arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, float arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, float arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, string arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, string arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2>(FixedString512Bytes formatString, T1 arg0, T2 arg1, string arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in a3);
            return dest;
        }
        public static FixedString128Bytes Format<T1, T2, T3>(FixedString128Bytes formatString, T1 arg0, T2 arg1, T3 arg2) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString128Bytes);
            dest.AppendFormat(in formatString, in arg0, in arg1, in arg2);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, int arg0, T1 arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, float arg0, T1 arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.Append(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, string arg0, T1 arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a0 = default(FixedString128Bytes); a0.CopyFromTruncated(arg0);
            dest.AppendFormat(in formatString, in a0, in arg1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, int arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, float arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.Append(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, string arg1, T2 arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a1 = default(FixedString128Bytes); a1.CopyFromTruncated(arg1);
            dest.AppendFormat(in formatString, in arg0, in a1, in arg2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, int arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, float arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.Append(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, string arg2, T3 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a2 = default(FixedString128Bytes); a2.CopyFromTruncated(arg2);
            dest.AppendFormat(in formatString, in arg0, in arg1, in a2, in arg3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, T3 arg2, int arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, T3 arg2, float arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a3 = default(FixedString128Bytes); a3.Append(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3>(FixedString512Bytes formatString, T1 arg0, T2 arg1, T3 arg2, string arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            var a3 = default(FixedString128Bytes); a3.CopyFromTruncated(arg3);
            dest.AppendFormat(in formatString, in arg0, in arg1, in arg2, in a3);
            return dest;
        }
        public static FixedString512Bytes Format<T1, T2, T3, T4>(FixedString512Bytes formatString, T1 arg0, T2 arg1, T3 arg2, T4 arg3) where T1 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T2 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T3 : unmanaged, INativeList<System.Byte>, IUTF8Bytes where T4 : unmanaged, INativeList<System.Byte>, IUTF8Bytes
        {
            var dest = default(FixedString512Bytes);
            dest.AppendFormat(in formatString, in arg0, in arg1, in arg2, in arg3);
            return dest;
        }
    }
}
