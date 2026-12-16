// Copyright 2026 Google LLC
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

using System;
using System.Collections.Generic;
using UnityEngine;
using GoogleMobileAds.Api;

namespace GoogleMobileAds.Snippets
{
    public class MultiPlatformMediationSnippets
    {
        // [START get_days_since_install]
        /// <summary>
        /// Returns the number of days since the application was first installed.
        /// </summary>
        public int? GetDaysSinceInstall()
        {
            try
            {
                string installTimestampStr = PlayerPrefs.GetString(
                    "INSTALL_DATE_KEY", null);
                if (string.IsNullOrEmpty(installTimestampStr))
                {
                    return null;
                }
                long installTimestamp = long.Parse(installTimestampStr);
                if (installTimestamp == 0)
                {
                    return null;
                }
                var installDate = DateTimeOffset
                    .FromUnixTimeMilliseconds(installTimestamp).UtcDateTime;
                return (int)(DateTime.UtcNow - installDate).TotalDays;
            }
            catch (Exception)
            {
                return null;
            }
        }
        // [END get_days_since_install]

        // [START on_ad_paid]
        /// <summary>
        /// Set the OnAdPaid event handler.
        /// </summary>
        public void SetOnPaidEventListener(InterstitialAd interstitialAd)
        {
            interstitialAd.OnAdPaid += (AdValue adValue) =>
            {
                ResponseInfo responseInfo = interstitialAd.GetResponseInfo();
                if (responseInfo == null)
                {
                    return;
                }
                string responseId = responseInfo.GetResponseId();
                if (string.IsNullOrEmpty(responseId))
                {
                    return;
                }

                // Convert the impression value from micros to standard decimal USD
                // (e.g., 7500 / 1000000m = 0.0075).
                string valueDecimal = (adValue.Value / 1000000m).ToString(
                    System.Globalization.CultureInfo.InvariantCulture);
                string precision =
                    MultiPlatformUtils.GetAdValuePrecisionTypeName(adValue);

                // Arguments supply query parameters for the impression request:
                // - publisherId: Your AdMob publisher ID.
                // - responseIds: List of response IDs for loaded ads.
                // - valueDecimal: The impression value in USD.
                // - precision: The precision type of the impression value.
                // - isAdMobWinner: Whether AdMob won the multi-platform mediation auction.
                // - auctionContext: The integration type based on your mediation setup.
                // - uaChannel: The user acquisition channel.
                // - daysSinceInstall: Full days since the user installed the app.
                MultiPlatformUtils.RecordImpressionEvent(
                    // TODO: Replace with your own publisher ID.
                    "PUBLISHER_ID",
                    new List<string> { responseId },
                    valueDecimal,
                    precision,
                    isAdMobWinner: true,
                    // TODO: Replace with your own auction context.
                    MultiPlatformUtils.AuctionContext.Parallel,
                    MultiPlatformUtils.UserAcquisitionChannel.FromNetwork("ATTRIBUTION_NETWORK"),
                    GetDaysSinceInstall());
            };
        }
        // [END on_ad_paid]
    }
}
