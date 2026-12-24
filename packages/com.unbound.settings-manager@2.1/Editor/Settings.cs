// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.SettingsManagement
{
    /// <summary>
    /// Coordinates reads, writes, deletions, and persistence across an ordered set of <see cref="ISettingsRepository"/> instances.
    /// </summary>
    public sealed class Settings
    {
        readonly ISettingsRepository[] m_SettingsRepositories;

        public event Action beforeSettingsSaved;
        public event Action afterSettingsSaved;

        public Settings(string package, string settingsFileName = "Settings")
        {
            m_SettingsRepositories = new ISettingsRepository[]
            {
                new PackageSettingsRepository(package, settingsFileName),
                new UserSettingsRepository()
            };
        }

        public Settings(IEnumerable<ISettingsRepository> repositories)
        {
            if (repositories == null)
                throw new ArgumentNullException(nameof(repositories));

            if (repositories is ICollection<ISettingsRepository> collection)
            {
                m_SettingsRepositories = new ISettingsRepository[collection.Count];
                collection.CopyTo(m_SettingsRepositories, 0);
            }
            else
            {
                var list = new List<ISettingsRepository>();
                foreach (var repo in repositories)
                    list.Add(repo);
                m_SettingsRepositories = list.ToArray();
            }
        }

        public void Save()
        {
            beforeSettingsSaved?.Invoke();

            for (int i = 0; i < m_SettingsRepositories.Length; i++)
                m_SettingsRepositories[i]?.Save();

            afterSettingsSaved?.Invoke();
        }

        public ISettingsRepository GetRepository(SettingsScope scope)
        {
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (repo != null && repo.scope == scope)
                    return repo;
            }

            return null;
        }

        public ISettingsRepository GetRepository(SettingsScope scope, string name)
        {
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (repo != null &&
                    repo.scope == scope &&
                    string.Equals(repo.name, name, StringComparison.Ordinal))
                {
                    return repo;
                }
            }

            return null;
        }

        static bool MatchesRepository<K>(ISettingsRepository repo, string repositoryName)
            where K : ISettingsRepository
        {
            return repo is K &&
                   (string.IsNullOrEmpty(repositoryName) ||
                    string.Equals(repo.name, repositoryName, StringComparison.Ordinal));
        }

        static void LogMissingRepositoryWarning<K>(string repositoryName)
            where K : ISettingsRepository
        {
            if (string.IsNullOrEmpty(repositoryName))
                Debug.LogWarning($"No repository with type \"{typeof(K)}\" found.");
            else
                Debug.LogWarning($"No repository with type \"{typeof(K)}\" and name \"{repositoryName}\" found.");
        }

        public void Set<T>(string key, T value, SettingsScope scope = SettingsScope.Project)
        {
            Set(key, value, null, scope);
        }

        public void Set<T>(string key, T value, string repositoryName, SettingsScope scope = SettingsScope.Project)
        {
            if (scope == SettingsScope.Project)
                Set<T, PackageSettingsRepository>(key, value, repositoryName);

            Set<T, UserSettingsRepository>(key, value, repositoryName);
        }

        public void Set<T, K>(string key, T value, string repositoryName = null)
            where K : ISettingsRepository
        {
            bool matched = false;
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (MatchesRepository<K>(repo, repositoryName))
                {
                    repo.Set(key, value);
                    matched = true;
                }
            }

            if (!matched)
                LogMissingRepositoryWarning<K>(repositoryName);
        }

        public T Get<T>(string key, SettingsScope scope = SettingsScope.Project, T fallback = default(T))
        {
            return Get(key, null, scope, fallback);
        }

        public T Get<T>(string key, string repositoryName, SettingsScope scope = SettingsScope.Project, T fallback = default(T))
        {
            if (scope == SettingsScope.Project)
                return Get<T, PackageSettingsRepository>(key, fallback, repositoryName);

            return Get<T, UserSettingsRepository>(key, fallback, repositoryName);
        }

        public T Get<T, K>(string key, T fallback = default(T), string repositoryName = null)
            where K : ISettingsRepository
        {
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (MatchesRepository<K>(repo, repositoryName))
                    return repo.Get(key, fallback);
            }

            LogMissingRepositoryWarning<K>(repositoryName);
            return fallback;
        }

        public bool ContainsKey<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            return ContainsKey<T>(key, null, scope);
        }

        public bool ContainsKey<T>(string key, string repositoryName, SettingsScope scope = SettingsScope.Project)
        {
            if (scope == SettingsScope.Project)
                return ContainsKey<T, PackageSettingsRepository>(key, repositoryName);

            return ContainsKey<T, UserSettingsRepository>(key, repositoryName);
        }

        public bool ContainsKey<T, K>(string key, string repositoryName = null)
            where K : ISettingsRepository
        {
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (MatchesRepository<K>(repo, repositoryName))
                    return repo.ContainsKey<T>(key);
            }

            LogMissingRepositoryWarning<K>(repositoryName);
            return false;
        }

        public void DeleteKey<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            DeleteKey<T>(key, null, scope);
        }

        public void DeleteKey<T>(string key, string repositoryName, SettingsScope scope = SettingsScope.Project)
        {
            if (scope == SettingsScope.Project)
                DeleteKey<T, PackageSettingsRepository>(key, repositoryName);

            DeleteKey<T, UserSettingsRepository>(key, repositoryName);
        }

        public void DeleteKey<T, K>(string key, string repositoryName = null)
            where K : ISettingsRepository
        {
            bool matched = false;
            for (int i = 0; i < m_SettingsRepositories.Length; i++)
            {
                var repo = m_SettingsRepositories[i];
                if (MatchesRepository<K>(repo, repositoryName))
                {
                    repo.Remove<T>(key);
                    matched = true;
                }
            }

            if (!matched)
                LogMissingRepositoryWarning<K>(repositoryName);
        }
    }
}
