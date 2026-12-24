// MIT License - Copyright (c) 2026 Unbound Contributors

using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace UnityEngine.TestTools.TestRunner
{
    internal class UnhandledLogMessageException : ResultStateException
    {
        public override ResultState ResultState => ResultState.Failure;

        public UnhandledLogMessageException(LogType logType, string message)
            : base(BuildMessage(logType, message))
        {
        }

        public UnhandledLogMessageException(string message)
            : base(message)
        {
        }

        internal static string BuildMessage(LogType logType, string message)
        {
            return $"Unhandled log message: '[{logType}] {message}'. Use UnityEngine.TestTools.LogAssert.Expect";
        }
    }
}
