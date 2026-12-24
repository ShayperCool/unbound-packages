// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

namespace Unity.Services.Analytics
{
    internal enum ConsentWorkflowMode : byte
    {
        None = 0,
        LegacyDirect = 1,
        EndUserConsent = 2,
    }

    internal sealed class ConsentManager : IDisposable
    {
        private readonly Action _onCollectionStarted;
        private readonly Action _onCollectionStopped;
        private ConsentWorkflowMode _workflowMode;
        private bool _isCollecting;
        private bool _disposed;

        public ConsentManager(Action onCollectionStarted, Action onCollectionStopped)
        {
            _onCollectionStarted = onCollectionStarted;
            _onCollectionStopped = onCollectionStopped;
        }

        public bool IsCollecting => _isCollecting;

        public ConsentWorkflowMode WorkflowMode => _workflowMode;

        public void Initialize()
        {
#if ENABLE_UNITY_CONSENT
            EndUserConsent.consentStateChanged -= OnEndUserConsentChanged;
            EndUserConsent.consentStateChanged += OnEndUserConsentChanged;

            ConsentState state = EndUserConsent.GetConsentState();
            if (state.AnalyticsIntent == ConsentStatus.Granted)
            {
                _workflowMode = ConsentWorkflowMode.EndUserConsent;
                _isCollecting = true;
            }
            else if (state.AnalyticsIntent == ConsentStatus.Denied)
            {
                _workflowMode = ConsentWorkflowMode.EndUserConsent;
                _isCollecting = false;
            }
            else
            {
                _workflowMode = ConsentWorkflowMode.None;
                _isCollecting = false;
            }
#else
            _workflowMode = ConsentWorkflowMode.None;
            _isCollecting = false;
#endif
        }

        public void StartLegacyDataCollection()
        {
            if (_workflowMode == ConsentWorkflowMode.EndUserConsent)
            {
                throw new InvalidOperationException(
                    "Cannot call StartDataCollection when analytics consent is managed via EndUserConsent.");
            }

            _workflowMode = ConsentWorkflowMode.LegacyDirect;
            _isCollecting = true;
        }

        public bool StopLegacyDataCollection()
        {
            if (_workflowMode == ConsentWorkflowMode.EndUserConsent)
            {
                throw new InvalidOperationException(
                    "Cannot call StopDataCollection when analytics consent is managed via EndUserConsent.");
            }

            bool wasCollecting = _isCollecting;
            _isCollecting = false;
            return wasCollecting;
        }

        public bool PrepareDataDeletion()
        {
#if ENABLE_UNITY_CONSENT
            if (_workflowMode == ConsentWorkflowMode.EndUserConsent)
            {
                if (_isCollecting || EndUserConsent.GetConsentState().AnalyticsIntent == ConsentStatus.Granted)
                {
                    throw new InvalidOperationException(
                        "Cannot call RequestDataDeletion while EndUserConsent AnalyticsIntent is Granted. " +
                        "Deny AnalyticsIntent via EndUserConsent.SetConsentState before requesting deletion.");
                }

                _isCollecting = false;
                return false;
            }
#endif
            bool wasCollecting = _isCollecting;
            _isCollecting = false;
            return wasCollecting;
        }

#if ENABLE_UNITY_CONSENT
        private void OnEndUserConsentChanged(ConsentState newState)
        {
            if (_workflowMode == ConsentWorkflowMode.LegacyDirect)
            {
                throw new InvalidOperationException(
                    "Cannot manage analytics consent via EndUserConsent after StartDataCollection has been called in this session.");
            }

            // Updating unrelated consent fields (e.g. AdsIntent) while AnalyticsIntent remains
            // Unspecified must not lock the Analytics SDK into EndUserConsent mode.
            if (_workflowMode == ConsentWorkflowMode.None && newState.AnalyticsIntent == ConsentStatus.Unspecified)
            {
                return;
            }

            _workflowMode = ConsentWorkflowMode.EndUserConsent;
            bool shouldCollect = newState.AnalyticsIntent == ConsentStatus.Granted;
            bool wasCollecting = _isCollecting;
            _isCollecting = shouldCollect;

            if (!wasCollecting && shouldCollect)
            {
                _onCollectionStarted?.Invoke();
            }
            else if (wasCollecting && !shouldCollect)
            {
                _onCollectionStopped?.Invoke();
            }
        }
#endif

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _isCollecting = false;
#if ENABLE_UNITY_CONSENT
            EndUserConsent.consentStateChanged -= OnEndUserConsentChanged;
#endif
        }
    }
}
