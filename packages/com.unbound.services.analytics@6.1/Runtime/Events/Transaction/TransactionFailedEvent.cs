// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Services.Analytics
{
    public class TransactionFailedEvent : TransactionEvent
    {
        private const string ParamFailureReason = "failureReason";

        public TransactionFailedEvent()
            : base("transactionFailed")
        {
        }

        public string FailureReason
        {
            set => SetParameter(ParamFailureReason, value);
        }

        public override void Validate()
        {
            base.Validate();

            if (!ParameterHasBeenSet(ParamFailureReason))
            {
                Debug.LogWarning("Required parameter 'FailureReason' was not set on TransactionFailedEvent.");
            }
        }
    }
}
