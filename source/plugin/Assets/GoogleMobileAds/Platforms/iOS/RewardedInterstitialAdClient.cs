#if UNITY_IOS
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

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    public class RewardedInterstitialAdClient : IRewardedInterstitialAdClient, IDisposable
    {
        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;
        private const Insight.AdFormat RewardedInterstitialFormat =
            Insight.AdFormat.RewardedInterstitial;

        private IntPtr rewardedInterstitialAdClientPtr;
        private IntPtr rewardedInterstitialAdPtr;
        private string _adUnitId;

#region rewarded interstitial ad callback types

        internal delegate void GADURewardedInterstitialAdLoadedCallback(IntPtr rewardedInterstitialAdClient);

        internal delegate void GADURewardedInterstitialAdFailedToLoadCallback(IntPtr rewardedInterstitialAdClient, IntPtr error);

        internal delegate void GADURewardedInterstitialAdUserEarnedRewardCallback(
            IntPtr rewardedInterstitialAdClient, string rewardType, double rewardAmount);

        internal delegate void GADURewardedInterstitialAdPaidEventCallback(
            IntPtr rewardedInterstitialAdClient, int precision, long value, string currencyCode);

#endregion

#region full screen content callback types

        internal delegate void GADURewardedInterstitialAdFailedToPresentFullScreenContentCallback(IntPtr rewardedInterstitialAdClient, IntPtr error);

        internal delegate void GADURewardedInterstitialAdWillPresentFullScreenContentCallback(IntPtr rewardedInterstitialAdClient);

        internal delegate void GADURewardedInterstitialAdDidDismissFullScreenContentCallback(IntPtr rewardedInterstitialAdClient);

        internal delegate void GADURewardedInterstitialAdDidRecordImpressionCallback(IntPtr rewardedInterstitialAdClient);

        internal delegate void GADURewardedInterstitialAdDidRecordClickCallback(IntPtr rewardedInterstitialAdClient);

#endregion

        public event Action OnAdLoaded;

        public event Action<LoadAdErrorClientEventArgs> OnAdFailedToLoad;

        public event Action<Reward> OnUserEarnedReward;

        public event Action<AdValue> OnPaidEvent;

        public event Action<AdErrorClientEventArgs> OnAdFailedToPresentFullScreenContent;

        public event Action OnAdDidPresentFullScreenContent;

        public event Action OnAdDidDismissFullScreenContent;

        public event Action OnAdDidRecordImpression;

        public event Action OnAdClicked;

        // This property should be used when setting the rewardedInterstitialAdPtr.
        private IntPtr RewardedInterstitialAdPtr
        {
            get
            {
                return this.rewardedInterstitialAdPtr;
            }

            set
            {
                IntPtr oldPtr = Interlocked.Exchange(ref this.rewardedInterstitialAdPtr, value);
                if (oldPtr != IntPtr.Zero)
                {
                    Externs.GADURelease(oldPtr);
                }
            }
        }

#region IRewardedInterstitialAdClient implementation

        public long PlacementId
        {
            get
            {
                if (this.RewardedInterstitialAdPtr == IntPtr.Zero)
                {
                    return 0;
                }
                return Externs.GADUGetRewardedInterstitialAdPlacementId(
                        this.RewardedInterstitialAdPtr);
            }

            set
            {
                if (this.RewardedInterstitialAdPtr == IntPtr.Zero)
                {
                    Debug.LogError("Call CreateRewardedInterstitialAd before setting PlacementId.");
                    return;
                }
                Externs.GADUSetRewardedInterstitialAdPlacementId(this.RewardedInterstitialAdPtr,
                                                                 value);
            }
        }

        public void CreateRewardedInterstitialAd()
        {
            this.rewardedInterstitialAdClientPtr = (IntPtr)GCHandle.Alloc(this);
            this.RewardedInterstitialAdPtr = Externs.GADUCreateRewardedInterstitialAd(this.rewardedInterstitialAdClientPtr);

            Externs.GADUSetRewardedInterstitialAdCallbacks(
                this.RewardedInterstitialAdPtr,
                RewardedInterstitialAdLoadedCallback,
                RewardedInterstitialAdFailedToLoadCallback,
                RewardedInterstitialAdUserDidEarnRewardCallback,
                RewardedInterstitialAdPaidEventCallback,
                AdFailedToPresentFullScreenContentCallback,
                AdWillPresentFullScreenContentCallback,
                AdDidDismissFullScreenContentCallback,
                AdDidRecordImpressionCallback,
                AdDidRecordClickCallback);
        }

        public void LoadAd(string adUnitID, AdRequest request) {
            _adUnitId = adUnitID;
            IntPtr requestPtr = Utils.BuildAdManagerAdRequest(request);
            Externs.GADULoadRewardedInterstitialAd(this.RewardedInterstitialAdPtr, adUnitID, requestPtr);
            Externs.GADURelease(requestPtr);
        }

        // Show the rewarded interstitial ad on the screen.
        public void Show()
        {
            Externs.GADUShowRewardedInterstitialAd(this.RewardedInterstitialAdPtr);
        }

        // Returns the ad unit ID.
        public string GetAdUnitID()
        {
            return Externs.GADUGetRewardedInterstitialAdUnitID(this.RewardedInterstitialAdPtr);
        }

        // Sets the server side verification options
        public void SetServerSideVerificationOptions(ServerSideVerificationOptions serverSideVerificationOptions)
        {
            IntPtr optionsPtr = Utils.BuildServerSideVerificationOptions(serverSideVerificationOptions);
            Externs.GADURewardedInterstitialAdSetServerSideVerificationOptions(this.RewardedInterstitialAdPtr, optionsPtr);
            Externs.GADURelease(optionsPtr);
        }

        // Returns the reward item for the loaded rewarded interstitial ad.
        public Reward GetRewardItem()
        {
            string type = Externs.GADURewardedInterstitialAdGetRewardType(this.RewardedInterstitialAdPtr);
            double amount = Externs.GADURewardedInterstitialAdGetRewardAmount(this.RewardedInterstitialAdPtr); ;
            return new Reward()
            {
                Type = type,
                Amount = amount
            };
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            return new ResponseInfoClient(ResponseInfoClientType.AdLoaded, this.RewardedInterstitialAdPtr);
        }

        // Destroys the rewarded interstitial ad.
        public void DestroyRewardedInterstitialAd()
        {
            this.RewardedInterstitialAdPtr = IntPtr.Zero;
        }

        public void Dispose()
        {
            this.DestroyRewardedInterstitialAd();
            IntPtr clientPtr = Interlocked.Exchange(
                ref this.rewardedInterstitialAdClientPtr, IntPtr.Zero);
            if (clientPtr != IntPtr.Zero)
            {
                ((GCHandle)clientPtr).Free();
            }
            GC.SuppressFinalize(this);
        }

        ~RewardedInterstitialAdClient()
        {
            this.Dispose();
        }

#endregion

#region rewarded interstitial ad callback methods

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdLoadedCallback))]
        private static void RewardedInterstitialAdLoadedCallback(IntPtr rewardedInterstitialAdClient)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdLoaded != null)
            {
                client.OnAdLoaded();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdFailedToLoadCallback))]
        private static void RewardedInterstitialAdFailedToLoadCallback(
            IntPtr rewardedInterstitialAdClient, IntPtr error)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            if (client == null)
            {
                Externs.GADURelease(error);
                return;
            }
            LoadAdErrorClient loadAdErrorClient = new LoadAdErrorClient(error);
            try
            {
                client._insightsEmitter.Emit(new Insight()
                {
                    Name = Insight.CuiName.AdLoaded,
                    Format = RewardedInterstitialFormat,
                    AdUnitId = client._adUnitId,
                    Success = false,
                });
                if (client.OnAdFailedToLoad != null)
                {
                    LoadAdErrorClientEventArgs args = new LoadAdErrorClientEventArgs()
                    {
                        LoadAdErrorClient = loadAdErrorClient
                    };
                    client.OnAdFailedToLoad(args);
                }
                else
                {
                    loadAdErrorClient.Dispose();
                }
            }
            finally
            {
                client.Dispose();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdUserEarnedRewardCallback))]
        private static void RewardedInterstitialAdUserDidEarnRewardCallback(
            IntPtr rewardedInterstitialAdClient, string rewardType, double rewardAmount)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(
                rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.UserEarnedReward,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnUserEarnedReward != null)
            {
                Reward args = new Reward()
                {
                    Type = rewardType,
                    Amount = rewardAmount
                };
                client.OnUserEarnedReward(args);
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdPaidEventCallback))]
        private static void RewardedInterstitialAdPaidEventCallback(
            IntPtr rewardedInterstitialAdClient, int precision, long value, string currencyCode)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPaid,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnPaidEvent != null)
            {
                AdValue adValue = new AdValue()
                {
                    Precision = (AdValue.PrecisionType)precision,
                    Value = value,
                    CurrencyCode = currencyCode
                };
                client.OnPaidEvent(adValue);
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdFailedToPresentFullScreenContentCallback))]
        private static void AdFailedToPresentFullScreenContentCallback(IntPtr rewardedInterstitialAdClient, IntPtr error)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
                Success = false,
            });
            if (client.OnAdFailedToPresentFullScreenContent != null)
            {
                AdErrorClientEventArgs args = new AdErrorClientEventArgs()
                {
                    AdErrorClient = new AdErrorClient(error)
                };
                client.OnAdFailedToPresentFullScreenContent(args);
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdWillPresentFullScreenContentCallback))]
        private static void AdWillPresentFullScreenContentCallback(IntPtr rewardedInterstitialAdClient)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidPresentFullScreenContent != null)
            {
                client.OnAdDidPresentFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdDidDismissFullScreenContentCallback))]
        private static void AdDidDismissFullScreenContentCallback(IntPtr rewardedInterstitialAdClient)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdDismissedFullScreenContent,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidDismissFullScreenContent != null)
            {
                client.OnAdDidDismissFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdDidRecordImpressionCallback))]
        private static void AdDidRecordImpressionCallback(IntPtr rewardedInterstitialAdClient)
        {
            RewardedInterstitialAdClient client = IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShown,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidRecordImpression != null)
            {
                client.OnAdDidRecordImpression();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedInterstitialAdDidRecordClickCallback))]
        private static void AdDidRecordClickCallback(IntPtr rewardedInterstitialAdClient)
        {
            RewardedInterstitialAdClient client =
                IntPtrToRewardedInterstitialAdClient(rewardedInterstitialAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdClicked,
                Format = RewardedInterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdClicked != null)
            {
                client.OnAdClicked();
            }
        }

        private static RewardedInterstitialAdClient IntPtrToRewardedInterstitialAdClient(
            IntPtr rewardedInterstitialAdClient)
        {
            GCHandle handle = (GCHandle)rewardedInterstitialAdClient;
            return handle.Target as RewardedInterstitialAdClient;
        }

#endregion
    }
}
#endif
