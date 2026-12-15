#if UNITY_IOS
// Copyright (C) 2025 Google LLC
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

#if GMA_PREVIEW_FEATURES

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    public class RewardedAdPreloaderClient : IRewardedAdPreloaderClient
    {
        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;

        private IntPtr _rewardedAdPreloaderPtr;
        private readonly IntPtr _rewardedAdPreloaderClientPtr;

        // This property should be used when setting the _rewardedAdPreloaderPtr.
        private IntPtr RewardedAdPreloaderPtr
        {
            get
            {
                return _rewardedAdPreloaderPtr;
            }

            set
            {
                Externs.GADURelease(_rewardedAdPreloaderPtr);
                _rewardedAdPreloaderPtr = value;
            }
        }

        internal delegate void GADUAdAvailableForPreloadIdCallback(IntPtr rewardedAdPreloaderClient,
                                                                   string preloadId,
                                                                   IntPtr responseInfoClient);

        internal delegate void GADUAdFailedToPreloadForPreloadIdCallback(
                IntPtr rewardedAdPreloaderClient,
                string preloadId,
                IntPtr adErrorReference);

        internal delegate void GADUAdsExhaustedForPreloadIdCallback(
                IntPtr rewardedAdPreloaderClient, string preloadId);

        private Action<string, IAdErrorClient> _onAdFailedToPreload;
        private Action<string, IResponseInfoClient> _onAdPreloaded;
        private Action<string> _onAdsExhausted;

        public RewardedAdPreloaderClient()
        {
            _rewardedAdPreloaderClientPtr = (IntPtr)GCHandle.Alloc(this);
            RewardedAdPreloaderPtr = Externs.GADUCreateRewardedAdPreloader(
                    _rewardedAdPreloaderClientPtr,
                    AdAvailableForPreloadIdCallback,
                    AdFailedToPreloadForPreloadIdCallback,
                    AdsExhaustedForPreloadIdCallback);
        }

        public bool Preload(string preloadId, PreloadConfiguration preloadConfiguration,
            Action<string, IResponseInfoClient> onAdPreloaded,
            Action<string, IAdErrorClient> onAdFailedToPreload,
            Action<string> onAdsExhausted)
        {
            _onAdFailedToPreload = onAdFailedToPreload;
            _onAdPreloaded = onAdPreloaded;
            _onAdsExhausted = onAdsExhausted;

            var preloadConfigRef = Externs.GADUCreatePreloadConfigurationV2();
            var preloadConfigurationClient =
                new PreloadConfigurationV2Client(preloadConfigRef)
                {
                    AdUnitId = preloadConfiguration.AdUnitId,
                    BufferSize = preloadConfiguration.BufferSize
                };
            if (preloadConfiguration.Request != null)
            {
                preloadConfigurationClient.Request = preloadConfiguration.Request;
            }
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return false;
            }
            return Externs.GADURewardedAdPreloaderPreload(RewardedAdPreloaderPtr, preloadId,
                                                          preloadConfigRef);
        }

        public bool IsAdAvailable(string preloadId)
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return false;
            }
            return Externs.GADURewardedAdPreloaderIsAdAvailable(RewardedAdPreloaderPtr, preloadId);
        }

        public IRewardedAdClient DequeueAd(string preloadId)
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return null;
            }
            var rewardedAdClient = new RewardedAdClient();
            var rewardedAdClientPtr = (IntPtr)GCHandle.Alloc(rewardedAdClient);
            var rewardedAd = Externs.GADURewardedAdPreloaderDequeueAd(RewardedAdPreloaderPtr,
                                                                           preloadId,
                                                                           rewardedAdClientPtr);
            if (rewardedAd == IntPtr.Zero) return null;
            rewardedAdClient.CreateRewardedAdWithReference(rewardedAdClientPtr, rewardedAd);
            return rewardedAdClient;
        }

        public IResponseInfoClient PeekAdResponseInfo(string preloadId)
        {
            var responseInfoPtr = RewardedAdPreloaderPtr == IntPtr.Zero
                    ? IntPtr.Zero
                    : Externs.GADURewardedAdPreloaderPeekAdResponseInfo(
                            RewardedAdPreloaderPtr, preloadId);
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPeeked,
                Format = Insight.AdFormat.Rewarded,
                PreloadId = preloadId,
                Success = responseInfoPtr != IntPtr.Zero,
            });
            if (responseInfoPtr == IntPtr.Zero)
            {
                return null;
            }
            return new ResponseInfoClient(responseInfoPtr);
        }

        public int GetNumAdsAvailable(string preloadId)
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return 0;
            }
            return Externs.GADURewardedAdPreloaderGetNumAdsAvailable(RewardedAdPreloaderPtr,
                                                                     preloadId);
        }

        public PreloadConfiguration GetConfiguration(string preloadId)
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return null;
            }
            var config = Externs.GADURewardedAdPreloaderGetConfiguration(RewardedAdPreloaderPtr,
                                                                         preloadId);
            if (config == IntPtr.Zero)
            {
                return null;
            }
            var preloadConfigClient = new PreloadConfigurationV2Client(config);
            return new PreloadConfiguration
            {
                AdUnitId = preloadConfigClient.AdUnitId,
#pragma warning disable 0612
                Format = AdFormat.REWARDED,
#pragma warning restore 0612
                BufferSize = preloadConfigClient.BufferSize
            };
        }

        public Dictionary<string, PreloadConfiguration> GetConfigurations()
        {
            var configurations = new Dictionary<string, PreloadConfiguration>();
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return configurations;
            }
            var configurationsPtr = Externs.GADURewardedAdPreloaderGetConfigurations(
                    RewardedAdPreloaderPtr);
            // Marshall the Dictionary from configurationsPtr
            var marshalledConfigurations =
                    Utils.PtrNsDictionaryToDictionary(configurationsPtr);
            foreach(var entry in marshalledConfigurations)
            {
                var preloadConfigClient = new PreloadConfigurationV2Client(entry.Value);
                configurations[entry.Key] = new PreloadConfiguration
                {
                    AdUnitId = preloadConfigClient.AdUnitId,
#pragma warning disable 0612
                    Format = AdFormat.REWARDED,
#pragma warning restore 0612
                    BufferSize = preloadConfigClient.BufferSize
                };
            }
            return configurations;
        }

        public void Destroy(string preloadId)
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return;
            }
            Externs.GADURewardedAdPreloaderDestroy(RewardedAdPreloaderPtr, preloadId);
        }

        public void DestroyAll()
        {
            if (RewardedAdPreloaderPtr == IntPtr.Zero)
            {
                return;
            }
            Externs.GADURewardedAdPreloaderDestroyAll(RewardedAdPreloaderPtr);
        }

        ~RewardedAdPreloaderClient()
        {
            RewardedAdPreloaderPtr = IntPtr.Zero;
            if (_rewardedAdPreloaderClientPtr == IntPtr.Zero)
            {
                return;
            }
            ((GCHandle)_rewardedAdPreloaderClientPtr).Free();
        }

        #region App open ad preloader callback methods

        [MonoPInvokeCallback(typeof(GADUAdAvailableForPreloadIdCallback))]
        private static void AdAvailableForPreloadIdCallback(IntPtr rewardedAdPreloaderClient, 
                                                            string preloadId,
                                                            IntPtr responseInfoClient)
        {
            var client = IntPtrToRewardedAdPreloaderClient(rewardedAdPreloaderClient);
            if (client._onAdPreloaded != null)
            {
                client._onAdPreloaded(preloadId,
                        new ResponseInfoClient(responseInfoClient));
            }
        }

        [MonoPInvokeCallback(typeof(GADUAdFailedToPreloadForPreloadIdCallback))]
        private static void AdFailedToPreloadForPreloadIdCallback(IntPtr rewardedAdPreloaderClient,
                                                                  string preloadId,
                                                                  IntPtr adErrorReference)
        {
            var client = IntPtrToRewardedAdPreloaderClient(rewardedAdPreloaderClient);
            if (client._onAdFailedToPreload != null)
            {
                client._onAdFailedToPreload(preloadId, new AdErrorClient(adErrorReference));
            }
        }

        [MonoPInvokeCallback(typeof(GADUAdsExhaustedForPreloadIdCallback))]
        private static void AdsExhaustedForPreloadIdCallback(IntPtr rewardedAdPreloaderClient,
                                                             string preloadId)
        {
            var client = IntPtrToRewardedAdPreloaderClient(rewardedAdPreloaderClient);
            if (client._onAdsExhausted != null)
            {
                client._onAdsExhausted(preloadId);
            }
        }

        #endregion

        private static RewardedAdPreloaderClient IntPtrToRewardedAdPreloaderClient(
                IntPtr rewardedAdPreloaderClient)
        {
            var handle = (GCHandle)rewardedAdPreloaderClient;
            return handle.Target as RewardedAdPreloaderClient;
        }

    }
}

#endif  // GMA_PREVIEW_FEATURES
#endif  // UNITY_IOS
