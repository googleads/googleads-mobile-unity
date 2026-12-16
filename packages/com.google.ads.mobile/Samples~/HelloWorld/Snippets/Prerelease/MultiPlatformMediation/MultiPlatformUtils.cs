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
using UnityEngine.Networking;
using GoogleMobileAds.Api;

namespace GoogleMobileAds.Snippets
{
    // [START multi_platform_utils]
    /// <summary>
    /// Utility class for multi-platform mediation.
    /// </summary>
    public class MultiPlatformUtils
    {
        public class AuctionContext
        {
            public static readonly AuctionContext Parallel =
                new AuctionContext("1");
            public static readonly AuctionContext PostBidFirst =
                new AuctionContext("2");
            public static readonly AuctionContext PostBidSecond =
                new AuctionContext("3");

            public string Value { get; private set; }

            private AuctionContext(string value)
            {
                Value = value;
            }
        }

        public class UserAcquisitionChannel
        {
            public static readonly string Organic = "1";
            public static readonly string GoogleAds = "2";
            public static readonly string AppleSearchAds = "3";
            public static readonly string Applovin = "4";
            public static readonly string Unity = "5";
            public static readonly string Meta = "6";
            public static readonly string Mintegral = "7";
            public static readonly string Moloco = "8";
            public static readonly string Liftoff = "9";
            public static readonly string Pangle = "10";

            // [START map_ua_channel]
            public static string FromNetwork(string network)
            {
                string lowercaseNetwork = network.ToLower();
                if (lowercaseNetwork.Contains("google")
                    || lowercaseNetwork.Contains("adwords"))
                {
                    return GoogleAds;
                }
                else if (lowercaseNetwork.Contains("meta")
                         || lowercaseNetwork.Contains("facebook"))
                {
                    return Meta;
                }
                else if (lowercaseNetwork.Contains("applovin"))
                {
                    return Applovin;
                }
                else if (lowercaseNetwork.Contains("organic"))
                {
                    return Organic;
                }
                else if (lowercaseNetwork.Contains("apple"))
                {
                    return AppleSearchAds;
                }
                else if (lowercaseNetwork.Contains("unity"))
                {
                    return Unity;
                }
                else if (lowercaseNetwork.Contains("mintegral"))
                {
                    return Mintegral;
                }
                else if (lowercaseNetwork.Contains("moloco"))
                {
                    return Moloco;
                }
                else if (lowercaseNetwork.Contains("liftoff"))
                {
                    return Liftoff;
                }
                else if (lowercaseNetwork.Contains("pangle"))
                {
                    return Pangle;
                }

                // If network does not match predefined values, return as is.
                return network;
            }
            // [END map_ua_channel]
        }

        /// <summary>
        /// Returns the string representation of an AdValue.PrecisionType.
        /// </summary>
        public static string GetAdValuePrecisionTypeName(AdValue adValue)
        {
            switch (adValue.Precision)
            {
                case AdValue.PrecisionType.Estimated:
                    return "ESTIMATED";
                case AdValue.PrecisionType.PublisherProvided:
                    return "PUBLISHER_PROVIDED";
                case AdValue.PrecisionType.Precise:
                    return "PRECISE";
                case AdValue.PrecisionType.Unknown:
                default:
                    return "UNKNOWN";
            }
        }

        /// <summary>
        /// Records an impression event with the given parameters.
        /// </summary>
        public static void RecordImpressionEvent(string publisherId,
                                                 List<string> responseIds,
                                                 string adValue,
                                                 string precision,
                                                 bool isAdMobWinner,
                                                 AuctionContext auctionContext,
                                                 string uaChannel,
                                                 int? daysSinceInstall)
        {
            string responseIdParamKey = responseIds.Count > 1 ? "mpmrids" : "response_id";
            string responseIdParamValue = string.Join(",", responseIds);
            string safePublisherId = UnityWebRequest.EscapeURL(publisherId);
            string safeResponseIds = UnityWebRequest.EscapeURL(responseIdParamValue);
            string safeAdValue = UnityWebRequest.EscapeURL(adValue);
            string safePrecision = UnityWebRequest.EscapeURL(precision);
            string isAdMobWinnerParamValue = isAdMobWinner ? "1" : "0";
            string uaChannelParamKey = IsPredefined(uaChannel) ? "uact" : "uacct";
            string safeUaChannel = UnityWebRequest.EscapeURL(uaChannel);

            string url = "https://pagead2.googlesyndication.com/pagead/gen_204/"
                + $"?id=ampm&type=impression&{responseIdParamKey}={safeResponseIds}"
                + $"&wp={safePublisherId}&piv={safeAdValue}&pip={safePrecision}"
                + $"&iaw={isAdMobWinnerParamValue}"
                + $"&mmac={auctionContext.Value}&{uaChannelParamKey}={safeUaChannel}";
            if (daysSinceInstall.HasValue)
            {
                url += $"&mmdsi={daysSinceInstall.Value}";
            }

            SendRequest(url);
        }

        private static bool IsPredefined(string uaChannel)
        {
            var predefinedChannels = new HashSet<string>
            {
                UserAcquisitionChannel.Organic,
                UserAcquisitionChannel.GoogleAds,
                UserAcquisitionChannel.AppleSearchAds,
                UserAcquisitionChannel.Applovin,
                UserAcquisitionChannel.Unity,
                UserAcquisitionChannel.Meta,
                UserAcquisitionChannel.Mintegral,
                UserAcquisitionChannel.Moloco,
                UserAcquisitionChannel.Liftoff,
                UserAcquisitionChannel.Pangle,
            };
            return predefinedChannels.Contains(uaChannel);
        }

        private static void SendRequest(string url)
        {
            UnityWebRequest uwr = UnityWebRequest.Get(url);
            var op = uwr.SendWebRequest();
            op.completed += (operation) =>
            {
                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log("DataRequest Response Code: " + uwr.responseCode);
                }
                else
                {
                    Debug.LogError("Error sending request: " + uwr.error);
                }
                uwr.Dispose();
            };
        }
    }
    // [END multi_platform_utils]
}
