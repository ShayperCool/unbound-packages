using System;
using Newtonsoft.Json;

namespace Unity.Services.Core.Editor.Environments
{
    public struct EnvironmentInfo
    {
        [JsonProperty("id")]
        public readonly Guid Id;

        [JsonProperty("name")]
        public readonly string Name;

        [JsonProperty("isDefault")]
        public readonly bool IsDefault;

        public EnvironmentInfo(string name, Guid id, bool isDefault)
        {
            Name = name;
            Id = id;
            IsDefault = isDefault;
        }
    }

    public class EnvironmentNotFoundException : Exception
    {
        public EnvironmentNotFoundException(string message)
            : base(message)
        {
        }
    }

    public sealed class ValidationResult
    {
        public bool Failed { get; }
        public string ErrorMessage { get; }

        public ValidationResult()
        {
            Failed = false;
            ErrorMessage = null;
        }

        public ValidationResult(string errorMessage)
        {
            Failed = !string.IsNullOrEmpty(errorMessage);
            ErrorMessage = errorMessage;
        }
    }
}
