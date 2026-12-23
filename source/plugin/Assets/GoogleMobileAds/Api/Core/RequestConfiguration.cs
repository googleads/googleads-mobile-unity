// Copyright (C) 2020 Google LLC
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Collections.Generic;
using System;

namespace GoogleMobileAds.Api
{
    /// <summary>
    /// Global configuration used for every <see cref="AdRequest"/>.
    /// </summary>
    [Serializable]
    public class RequestConfiguration
    {
        /// <summary>
        /// A maximum ad content rating. AdMob ads returned for these requests have
        /// a content rating at or below the level set.
        /// </summary>
        public MaxAdContentRating MaxAdContentRating;

        /// <summary>
        /// Indicates the publisher specified that the ad request should receive age-restricted treatment.
        /// </summary>
        public AgeRestrictedTreatment? AgeRestrictedTreatment;

        /// <summary>
        /// This property lets you specify the personalization treatment that applies to subsequent
        /// ad requests.
        /// </summary>
        public PublisherPrivacyPersonalizationState? PublisherPrivacyPersonalizationState;

        /// <summary>
        /// The test device IDs corresponding to test device that will always request
        /// test ads. Returns an empty list if test device IDs were not previously set.
        /// </summary>
        public List<string> TestDeviceIds = new List<string>();

        /// <summary>
        /// Controls whether the Google Mobile Ads SDK publisher first-party ID, formerly known as
        /// the same app key, is enabled. The value set persists across app sessions once
        /// MobileAds.SetRequestConfiguration() is called.
        /// </summary>
        public bool? PublisherFirstPartyIdEnabled;

        public RequestConfiguration() {}

        /// <summary>
        /// Creates a <see cref="RequestConfiguration"/> from a given <see cref="RequestConfiguration"/>.
        /// </summary>
        /// <param name="requestConfiguration">The <see cref="RequestConfiguration"/> parameter to copy.</param>
        public RequestConfiguration(RequestConfiguration requestConfiguration)
        {
            MaxAdContentRating = requestConfiguration.MaxAdContentRating;
            AgeRestrictedTreatment = requestConfiguration.AgeRestrictedTreatment;
            PublisherPrivacyPersonalizationState =
                requestConfiguration.PublisherPrivacyPersonalizationState;
            TestDeviceIds = requestConfiguration.TestDeviceIds;
            PublisherFirstPartyIdEnabled = requestConfiguration.PublisherFirstPartyIdEnabled;
        }
    }
}
