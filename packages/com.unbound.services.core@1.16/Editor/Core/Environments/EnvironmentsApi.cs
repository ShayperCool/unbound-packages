using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Unity.Services.Core.Editor.Environments
{
    public interface IEnvironmentsApi : INotifyPropertyChanged
    {
        Guid? ActiveEnvironmentId { get; }
        string ActiveEnvironmentName { get; }
        IReadOnlyCollection<EnvironmentInfo> Environments { get; }

        Task RefreshAsync();
        void SetActiveEnvironment(Guid environmentGuid);
        void SetActiveEnvironment(string environmentName);
        void SetActiveEnvironment(EnvironmentInfo environmentInfo);
        Task<ValidationResult> ValidateEnvironmentAsync();
    }

    public static class EnvironmentsApi
    {
        private static readonly IEnvironmentsApi s_Instance = new LocalEnvironmentsApi();

        public static IEnvironmentsApi Instance => s_Instance;
    }

    internal sealed class LocalEnvironmentsApi : IEnvironmentsApi
    {
        private static readonly EnvironmentInfo[] s_DefaultEnvironments = new[]
        {
            new EnvironmentInfo("production", Guid.Empty, true)
        };

        private string _activeEnvironmentName = "production";
        private Guid? _activeEnvironmentId;
        private readonly List<EnvironmentInfo> _environments = new List<EnvironmentInfo>(s_DefaultEnvironments);

        public event PropertyChangedEventHandler PropertyChanged;

        public Guid? ActiveEnvironmentId => _activeEnvironmentId;
        public string ActiveEnvironmentName => _activeEnvironmentName;
        public IReadOnlyCollection<EnvironmentInfo> Environments => _environments;

        public Task RefreshAsync() => Task.CompletedTask;

        public void SetActiveEnvironment(Guid environmentGuid)
        {
            for (int i = 0; i < _environments.Count; i++)
            {
                if (_environments[i].Id == environmentGuid)
                {
                    SetActiveEnvironment(_environments[i]);
                    return;
                }
            }
            throw new EnvironmentNotFoundException($"Environment with id '{environmentGuid}' was not found.");
        }

        public void SetActiveEnvironment(string environmentName)
        {
            if (string.IsNullOrEmpty(environmentName))
            {
                throw new ArgumentException("Environment name cannot be null or empty.", nameof(environmentName));
            }

            for (int i = 0; i < _environments.Count; i++)
            {
                if (string.Equals(_environments[i].Name, environmentName, StringComparison.Ordinal))
                {
                    SetActiveEnvironment(_environments[i]);
                    return;
                }
            }

            _activeEnvironmentName = environmentName;
            _activeEnvironmentId = null;
            OnPropertyChanged(nameof(ActiveEnvironmentName));
            OnPropertyChanged(nameof(ActiveEnvironmentId));
        }

        public void SetActiveEnvironment(EnvironmentInfo environmentInfo)
        {
            _activeEnvironmentName = environmentInfo.Name;
            _activeEnvironmentId = environmentInfo.Id;
            OnPropertyChanged(nameof(ActiveEnvironmentName));
            OnPropertyChanged(nameof(ActiveEnvironmentId));
        }

        public Task<ValidationResult> ValidateEnvironmentAsync()
        {
            return Task.FromResult(new ValidationResult());
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
