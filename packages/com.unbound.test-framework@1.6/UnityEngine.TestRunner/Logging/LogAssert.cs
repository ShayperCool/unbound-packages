// MIT License - Copyright (c) 2026 Unbound Contributors

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using UnityEngine.TestTools.Logging;

namespace UnityEngine.TestTools
{
    public static class LogAssert
    {
        public static bool ignoreFailingMessages
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => LogScope.IgnoreFailingMessagesStatic;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => LogScope.IgnoreFailingMessagesStatic = value;
        }

        public static void Expect(LogType type, string message)
        {
            var scope = LogScope.Current;
            if (scope == null)
                return;

            scope.AddExpected(new LogMatch
            {
                LogType = type,
                Message = message
            });
        }

        public static void Expect(LogType type, Regex message)
        {
            var scope = LogScope.Current;
            if (scope == null)
                return;

            scope.AddExpected(new LogMatch
            {
                LogType = type,
                MessageRegex = message
            });
        }

        public static void Expect(string message)
        {
            Expect(LogType.Log, message);
        }

        public static void Expect(Regex message)
        {
            Expect(LogType.Log, message);
        }

        public static void NoUnexpectedReceived()
        {
            var scope = LogScope.Current;
            if (scope != null)
            {
                scope.NoUnexpectedReceived();
            }
        }
    }
}
