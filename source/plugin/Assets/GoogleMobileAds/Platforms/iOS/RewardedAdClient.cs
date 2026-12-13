#if UNITY_IOS
// Copyright 2015-2021 Google LLC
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
    public class RewardedAdClient : IRewardedAdClient, IDisposable
    {
        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;
        private const Insight.AdFormat RewardedFormat = Insight.AdFormat.Rewarded;

        private IntPtr rewardedAdClientPtr;
        private IntPtr rewardedAdPtr;
        private string _adUnitId;

#region rewarded ad callback types

        internal delegate void GADURewardedAdLoadedCallback(IntPtr rewardedAdClient);

        internal delegate void GADURewardedAdFailedToLoadCallback(IntPtr rewardedAdClient, IntPtr error);

        internal delegate void GADURewardedAdUserEarnedRewardCallback(
            IntPtr rewardedAdClient, string rewardType, double rewardAmount);

        internal delegate void GADURewardedAdPaidEventCallback(
            IntPtr rewardedAdClient, int precision, long value, string currencyCode);

#endregion

#region full screen content callback types

        internal delegate void GADURewardedAdFailedToPresentFullScreenContentCallback(IntPtr rewardedAdClient, IntPtr error);

        internal delegate void GADURewardedAdWillPresentFullScreenContentCallback(IntPtr rewardedAdClient);

        internal delegate void GADURewardedAdDidDismissFullScreenContentCallback(IntPtr rewardedAdClient);

        internal delegate void GADURewardedAdDidRecordImpressionCallback(IntPtr rewardedAdClient);

        internal delegate void GADURewardedAdDidRecordClickCallback(IntPtr rewardedAdClient);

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

        public long PlacementId {
            get
            {
                if (this.RewardedAdPtr == IntPtr.Zero)
                {
                    return 0;
                }
                return Externs.GADUGetRewardedAdPlacementID(this.RewardedAdPtr);
            }

            set
            {
                if (this.RewardedAdPtr == IntPtr.Zero)
                {
                    Debug.LogError("PlacementId can be set once the Rewarded ad is loaded.");
                    return;
                }
                Externs.GADUSetRewardedAdPlacementID(this.RewardedAdPtr, value);
            }
        }

        // This property should be used when setting the rewardedAdPtr.
        private IntPtr RewardedAdPtr
        {
            get
            {
                return this.rewardedAdPtr;
            }

            set
            {
                IntPtr oldPtr = Interlocked.Exchange(ref this.rewardedAdPtr, value);
                if (oldPtr != IntPtr.Zero)
                {
                    Externs.GADURelease(oldPtr);
                }
            }
        }

        internal void CreateRewardedAdWithReference(IntPtr rewardedAdClientRef,
                                                    IntPtr rewardedAdRef)
        {
            rewardedAdClientPtr = rewardedAdClientRef;
            RewardedAdPtr = rewardedAdRef;

            Externs.GADUSetRewardedAdCallbacks(
                RewardedAdPtr,
                RewardedAdLoadedCallback,
                RewardedAdFailedToLoadCallback,
                AdWillPresentFullScreenContentCallback,
                AdFailedToPresentFullScreenContentCallback,
                AdDidDismissFullScreenContentCallback,
                AdDidRecordImpressionCallback,
                AdDidRecordClickCallback,
                RewardedAdUserDidEarnRewardCallback,
                RewardedAdPaidEventCallback);
        }

#region IRewardedAdClient implementation

        public void CreateRewardedAd()
        {
            this.rewardedAdClientPtr = (IntPtr)GCHandle.Alloc(this);
            this.RewardedAdPtr = Externs.GADUCreateRewardedAd(this.rewardedAdClientPtr);

            Externs.GADUSetRewardedAdCallbacks(
                this.RewardedAdPtr,
                RewardedAdLoadedCallback,
                RewardedAdFailedToLoadCallback,
                AdWillPresentFullScreenContentCallback,
                AdFailedToPresentFullScreenContentCallback,
                AdDidDismissFullScreenContentCallback,
                AdDidRecordImpressionCallback,
                AdDidRecordClickCallback,
                RewardedAdUserDidEarnRewardCallback,
                RewardedAdPaidEventCallback);
        }

#if GMA_PREVIEW_FEATURES

        // Verify if a rewarded ad is preloaded and available to show.
        public bool IsAdAvailable(string adUnitId)
        {
            return Externs.GADURewardedIsPreloadedAdAvailable(adUnitId);
        }

        // Returns the next pre-loaded rewarded ad and null if no ad is available.
        public IRewardedAdClient PollAd(string adUnitId)
        {
            this._adUnitId = adUnitId;
            Externs.GADURewardedPreloadedAdWithAdUnitID(this.RewardedAdPtr, adUnitId);
            return this;
        }

#endif

        public void LoadAd(string adUnitID, AdRequest request) {
            this._adUnitId = adUnitID;
            IntPtr requestPtr = Utils.BuildAdManagerAdRequest(request);
            Externs.GADULoadRewardedAd(this.RewardedAdPtr, adUnitID, requestPtr);
            Externs.GADURelease(requestPtr);
        }

        // Show the rewarded ad on the screen.
        public void Show()
        {
            Externs.GADUShowRewardedAd(this.RewardedAdPtr);
        }

        // Returns the ad unit ID.
        public string GetAdUnitID()
        {
            return Externs.GADUGetRewardedAdUnitID(this.RewardedAdPtr);
        }

        // Sets the server side verification options
        public void SetServerSideVerificationOptions(ServerSideVerificationOptions serverSideVerificationOptions)
        {
            IntPtr optionsPtr = Utils.BuildServerSideVerificationOptions(serverSideVerificationOptions);
            Externs.GADURewardedAdSetServerSideVerificationOptions(this.RewardedAdPtr, optionsPtr);
            Externs.GADURelease(optionsPtr);
        }

        // Returns the reward item for the loaded rewarded ad.
        public Reward GetRewardItem()
        {
            string type = Externs.GADURewardedAdGetRewardType(this.RewardedAdPtr);
            double amount = Externs.GADURewardedAdGetRewardAmount(this.RewardedAdPtr); ;
            return new Reward()
            {
                Type = type,
                Amount = amount
            };
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            return new ResponseInfoClient(ResponseInfoClientType.AdLoaded, this.RewardedAdPtr);
        }

        // Destroys the rewarded ad.
        public void DestroyRewardedAd()
        {
            this.RewardedAdPtr = IntPtr.Zero;
        }

        public void Dispose()
        {
            this.DestroyRewardedAd();
            IntPtr clientPtr = Interlocked.Exchange(ref this.rewardedAdClientPtr, IntPtr.Zero);
            if (clientPtr != IntPtr.Zero)
            {
                ((GCHandle)clientPtr).Free();
            }
            GC.SuppressFinalize(this);
        }

        ~RewardedAdClient()
        {
            this.Dispose();
        }

#endregion

#region rewarded ad callback methods

        [MonoPInvokeCallback(typeof(GADURewardedAdLoadedCallback))]
        private static void RewardedAdLoadedCallback(IntPtr rewardedAdClient)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = RewardedFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdLoaded != null)
            {
                client.OnAdLoaded();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedAdFailedToLoadCallback))]
        private static void RewardedAdFailedToLoadCallback(
            IntPtr rewardedAdClient, IntPtr error)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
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
                    Format = RewardedFormat,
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

        [MonoPInvokeCallback(typeof(GADURewardedAdUserEarnedRewardCallback))]
        private static void RewardedAdUserDidEarnRewardCallback(
            IntPtr rewardedAdClient, string rewardType, double rewardAmount)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(
                rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.UserEarnedReward,
                Format = RewardedFormat,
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

        [MonoPInvokeCallback(typeof(GADURewardedAdPaidEventCallback))]
        private static void RewardedAdPaidEventCallback(
            IntPtr rewardedAdClient, int precision, long value, string currencyCode)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPaid,
                Format = RewardedFormat,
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

        [MonoPInvokeCallback(typeof(GADURewardedAdFailedToPresentFullScreenContentCallback))]
        private static void AdFailedToPresentFullScreenContentCallback(IntPtr rewardedAdClient, IntPtr error)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = RewardedFormat,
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

        [MonoPInvokeCallback(typeof(GADURewardedAdWillPresentFullScreenContentCallback))]
        private static void AdWillPresentFullScreenContentCallback(IntPtr rewardedAdClient)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = RewardedFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidPresentFullScreenContent != null)
            {
                client.OnAdDidPresentFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedAdDidDismissFullScreenContentCallback))]
        private static void AdDidDismissFullScreenContentCallback(IntPtr rewardedAdClient)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdDismissedFullScreenContent,
                Format = RewardedFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidDismissFullScreenContent != null)
            {
                client.OnAdDidDismissFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedAdDidRecordImpressionCallback))]
        private static void AdDidRecordImpressionCallback(IntPtr rewardedAdClient)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShown,
                Format = RewardedFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidRecordImpression != null)
            {
                client.OnAdDidRecordImpression();
            }
        }

        [MonoPInvokeCallback(typeof(GADURewardedAdDidRecordClickCallback))]
        private static void AdDidRecordClickCallback(IntPtr rewardedAdClient)
        {
            RewardedAdClient client = IntPtrToRewardedAdClient(rewardedAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdClicked,
                Format = RewardedFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdClicked != null)
            {
                client.OnAdClicked();
            }
        }

        private static RewardedAdClient IntPtrToRewardedAdClient(
            IntPtr rewardedAdClient)
        {
            GCHandle handle = (GCHandle)rewardedAdClient;
            return handle.Target as RewardedAdClient;
        }

#endregion
    }
}
#endif
