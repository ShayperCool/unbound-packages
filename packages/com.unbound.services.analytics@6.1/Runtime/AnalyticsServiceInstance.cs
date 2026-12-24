// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Unity.Services.Analytics.Data;
using Unity.Services.Analytics.Internal;
using Unity.Services.Core.Configuration.Internal;
using Unity.Services.Core.Device.Internal;

namespace Unity.Services.Analytics
{
    internal sealed class AnalyticsServiceInstance : IAnalyticsService, IDisposable
    {
        private const string PrivacyPolicyUrl = "https://unity.com/legal/game-player-and-app-user-privacy-policy";
        private const string CustomEndpointOptionKey = "com.unbound.services.analytics.endpoint";

        private readonly IdentityManager _identityManager;
        private readonly SessionManager _sessionManager;
        private readonly ConsentManager _consentManager;
        private readonly BufferX _buffer;
        private readonly DiskCache _diskCache;
        private readonly Dispatcher _dispatcher;
        private readonly AnalyticsForgetter _forgetter;
        private readonly CommonDataWrapper _commonData;
        private AnalyticsContainer _container;
        private bool _disposed;

        public AnalyticsServiceInstance(
            IProjectConfiguration projectConfiguration,
            IInstallationId installationId,
            IExternalUserId externalUserId)
        {
            var persistence = new PlayerPrefsPersistence();
            string customEndpoint = projectConfiguration?.GetString(CustomEndpointOptionKey, null);

            _identityManager = new IdentityManager(projectConfiguration, installationId, externalUserId, persistence);
            _sessionManager = new SessionManager();
            _buffer = new BufferX();
            _diskCache = new DiskCache();
            _dispatcher = new Dispatcher(_buffer, _diskCache, new WebRequestHelper(), customEndpoint);
            _forgetter = new AnalyticsForgetter(persistence, new WebRequestHelper(), customEndpoint);
            _commonData = new CommonDataWrapper();
            _consentManager = new ConsentManager(OnConsentCollectionStarted, OnConsentCollectionStopped);
            _consentManager.Initialize();
            _container = AnalyticsContainer.CreateContainer(this);
        }

        public string PrivacyUrl => PrivacyPolicyUrl;

        public string SessionID => _sessionManager.SessionId;

        internal bool IsCollecting => _consentManager.IsCollecting;

        internal IdentityManager Identity => _identityManager;

        internal IBufferDebug BufferDebug => _buffer;

        internal CommonDataWrapper CommonData => _commonData;

        public string GetAnalyticsUserID()
        {
            return _identityManager.GetAnalyticsUserId();
        }

        public void StartDataCollection()
        {
            _consentManager.StartLegacyDataCollection();
            if (_forgetter.DeletionInProgress)
            {
                _forgetter.ResetStatus();
            }
        }

        public void StopDataCollection()
        {
            bool wasCollecting = _consentManager.StopLegacyDataCollection();
            if (wasCollecting)
            {
                _dispatcher.Flush();
            }
        }

        public void RequestDataDeletion()
        {
            _consentManager.PrepareDataDeletion();
            _buffer.ClearBuffer();
            _diskCache.Clear();
            _forgetter.AttemptToForget(_identityManager.GetAnalyticsUserId(), _sessionManager.SessionId);
        }

        public void RecordEvent(string eventName)
        {
            if (!_consentManager.IsCollecting)
            {
                return;
            }

            if (eventName == null)
            {
                throw new NullReferenceException("Event name cannot be null.");
            }

            _buffer.PushParameterlessEvent(
                eventName,
                _sessionManager.SessionId,
                _identityManager.GetAnalyticsUserId(),
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        public void RecordEvent(Event e)
        {
            if (!_consentManager.IsCollecting)
            {
                return;
            }

            if (e == null)
            {
                throw new NullReferenceException("Event cannot be null.");
            }

            e.Validate();
            _buffer.PushEvent(
                e,
                _sessionManager.SessionId,
                _identityManager.GetAnalyticsUserId(),
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            e.Reset();
        }

        public void Flush()
        {
            if (!_consentManager.IsCollecting)
            {
                return;
            }

            _dispatcher.Flush();
        }

        public long ConvertCurrencyToMinorUnits(string currencyCode, double value)
        {
            return TransactionCurrencyConverter.Convert(currencyCode, value);
        }

        internal void RecordCoreStandardEvent(
            string eventName,
            IDictionary<string, object> eventParameters,
            int eventVersion,
            string packageName)
        {
            if (!_consentManager.IsCollecting || eventName == null)
            {
                return;
            }

            _buffer.PushStandardEvent(
                eventName,
                eventParameters,
                eventVersion,
                packageName,
                _sessionManager.SessionId,
                _identityManager.GetAnalyticsUserId(),
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        internal void StartNewSession()
        {
            _sessionManager.StartNewSession();
        }

        internal void Shutdown()
        {
            _dispatcher.PersistForShutdown();
            Dispose();
        }

        private void OnConsentCollectionStarted()
        {
            if (_forgetter.DeletionInProgress)
            {
                _forgetter.ResetStatus();
            }
        }

        private void OnConsentCollectionStopped()
        {
            _dispatcher.Flush();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _consentManager.Dispose();
            _dispatcher.Dispose();
            _forgetter.Dispose();
            _buffer.ClearBuffer();

            AnalyticsContainer container = _container;
            _container = null;
            if (container != null)
            {
                UnityEngine.Object.Destroy(container.gameObject);
            }
        }
    }
}
