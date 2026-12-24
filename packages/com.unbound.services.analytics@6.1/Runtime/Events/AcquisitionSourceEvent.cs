// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEngine;

namespace Unity.Services.Analytics
{
    public class AcquisitionSourceEvent : Event
    {
        private const string ParamCampaignId = "acquisitionCampaignId";
        private const string ParamCampaignName = "acquisitionCampaignName";
        private const string ParamCampaignType = "acquisitionCampaignType";
        private const string ParamChannel = "acquisitionChannel";
        private const string ParamCost = "acquisitionCost";
        private const string ParamCostCurrency = "acquisitionCostCurrency";
        private const string ParamCreativeId = "acquisitionCreativeId";
        private const string ParamNetwork = "acquisitionNetwork";
        private const string ParamProvider = "acquisitionProvider";

        public AcquisitionSourceEvent()
            : base("acquisitionSource")
        {
        }

        public string AcquisitionCampaignId
        {
            set => SetParameter(ParamCampaignId, value);
        }

        public string AcquisitionCampaignName
        {
            set => SetParameter(ParamCampaignName, value);
        }

        public string AcquisitionCampaignType
        {
            set => SetParameter(ParamCampaignType, value);
        }

        public string AcquisitionChannel
        {
            set => SetParameter(ParamChannel, value);
        }

        public float AcquisitionCost
        {
            set => SetParameter(ParamCost, value);
        }

        public string AcquisitionCostCurrency
        {
            set => SetParameter(ParamCostCurrency, value);
        }

        public string AcquisitionCreativeId
        {
            set => SetParameter(ParamCreativeId, value);
        }

        public string AcquisitionNetwork
        {
            set => SetParameter(ParamNetwork, value);
        }

        public string AcquisitionProvider
        {
            set => SetParameter(ParamProvider, value);
        }

        public override void Validate()
        {
            base.Validate();

            if (!ParameterHasBeenSet(ParamChannel))
            {
                Debug.LogWarning("Required parameter 'AcquisitionChannel' was not set on AcquisitionSourceEvent.");
            }

            if (!ParameterHasBeenSet(ParamCampaignId))
            {
                Debug.LogWarning("Required parameter 'AcquisitionCampaignId' was not set on AcquisitionSourceEvent.");
            }

            if (!ParameterHasBeenSet(ParamCreativeId))
            {
                Debug.LogWarning("Required parameter 'AcquisitionCreativeId' was not set on AcquisitionSourceEvent.");
            }

            if (!ParameterHasBeenSet(ParamCampaignName))
            {
                Debug.LogWarning("Required parameter 'AcquisitionCampaignName' was not set on AcquisitionSourceEvent.");
            }

            if (!ParameterHasBeenSet(ParamProvider))
            {
                Debug.LogWarning("Required parameter 'AcquisitionProvider' was not set on AcquisitionSourceEvent.");
            }
        }
    }
}
