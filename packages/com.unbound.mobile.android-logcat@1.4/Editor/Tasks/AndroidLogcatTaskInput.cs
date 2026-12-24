// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

namespace Unity.Android.Logcat
{
    internal interface IAndroidLogcatTaskInput
    {
    }

    internal class AndroidLogcatTaskInput<T> : IAndroidLogcatTaskInput
    {
        public T data;
    }

    internal class AndroidLogcatTaskInput<T1, T2> : IAndroidLogcatTaskInput
    {
        public T1 data1;
        public T2 data2;
    }

    internal class AndroidLogcatTaskInput<T1, T2, T3> : IAndroidLogcatTaskInput
    {
        public T1 data1;
        public T2 data2;
        public T3 data3;
    }
}
