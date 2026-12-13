#if UNITY_IOS
// Copyright 2023 Google LLC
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
using GoogleMobileAds.Api.AdManager;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    public class AdManagerInterstitialClient : IAdManagerInterstitialClient, IDisposable
    {
#region interstitial ad callback types

        internal delegate void GADUInterstitialAdLoadedCallback(IntPtr interstitialClient);

        internal delegate void GADUInterstitialAdFailedToLoadCallback(IntPtr interstitialClient,
                                                                      IntPtr error);

        internal delegate void GADUInterstitialPaidEventCallback(
                IntPtr interstitialClient, int precision, long value, string currencyCode);

#endregion

#region AdManager interstitial ad callback types

        internal delegate void GAMUInterstitialAppEventCallback(IntPtr interstitialClient,
                string name, string info);

#endregion

#region full screen content callback types

        internal delegate void GADUInterstitialAdFailedToPresentFullScreenContentCallback(
                IntPtr interstitialClient, IntPtr error);

        internal delegate void GADUInterstitialAdWillPresentFullScreenContentCallback(
                IntPtr interstitialClient);

        internal delegate void GADUInterstitialAdDidDismissFullScreenContentCallback(
                IntPtr interstitialClient);

        internal delegate void GADUInterstitialAdDidRecordImpressionCallback(
                IntPtr interstitialClient);

        internal delegate void GADUInterstitialAdDidRecordClickCallback(IntPtr interstitialClient);

#endregion

        public event Action OnAdLoaded;

        public event Action<LoadAdErrorClientEventArgs> OnAdFailedToLoad;

        public event Action<AdValue> OnPaidEvent;

        public event Action<AppEvent> OnAppEvent;

        public event Action<AdErrorClientEventArgs> OnAdFailedToPresentFullScreenContent;

        public event Action OnAdDidPresentFullScreenContent;

        public event Action OnAdDidDismissFullScreenContent;

        public event Action OnAdDidRecordImpression;

        public event Action OnAdClicked;

        // Placement ID is not supported for AdManagerInterstitialAd.
        public long PlacementId { get; set; }

        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;

        private const Insight.AdFormat InterstitialFormat = Insight.AdFormat.Interstitial;

        private string _adUnitId;

        private IntPtr _interstitialClientPtr;

        private IntPtr _interstitialPtr;

        // This property should be used when setting the _interstitialPtr.
        private IntPtr InterstitialPtr
        {
            get
            {
                return this._interstitialPtr;
            }

            set
            {
                IntPtr oldPtr = Interlocked.Exchange(ref this._interstitialPtr, value);
                if (oldPtr != IntPtr.Zero)
                {
                    Externs.GADURelease(oldPtr);
                }
            }
        }

#region IAdManagerInterstitialClient implementation

        public void CreateInterstitialAd()
        {
            this._interstitialClientPtr = (IntPtr)GCHandle.Alloc(this);
            this.InterstitialPtr = Externs.GAMUCreateInterstitial(this._interstitialClientPtr);

            Externs.GAMUSetInterstitialCallbacks(
                this.InterstitialPtr,
                InterstitialLoadedCallback,
                InterstitialFailedToLoadCallback,
                AdWillPresentFullScreenContentCallback,
                AdFailedToPresentFullScreenContentCallback,
                AdDidDismissFullScreenContentCallback,
                AdDidRecordImpressionCallback,
                AdDidRecordClickCallback,
                InterstitialPaidEventCallback,
                InterstitialAppEventCallback);
        }

#if GMA_PREVIEW_FEATURES

        // Verify if an ad is preloaded and available to show.
        public bool IsAdAvailable(string adUnitId)
        {
            return Externs.GAMUInterstitialIsPreloadedAdAvailable(adUnitId);
        }

        // Returns the next pre-loaded interstitial ad and null if no ad is available.
        public IInterstitialClient PollAd(string adUnitId)
        {
            return PollAdManagerAd(adUnitId);
        }

#endif

        // Returns the next pre-loaded ad manager interstitial ad and null if no ad is available.
        public IAdManagerInterstitialClient PollAdManagerAd(string adUnitId)
        {
            this._adUnitId = adUnitId;
            Externs.GAMUInterstitialPreloadedAdWithAdUnitID(this.InterstitialPtr, adUnitId);
            return this;
        }

        public void LoadAd(string adUnitID, AdRequest request) {
            this._adUnitId = adUnitID;
            IntPtr requestPtr = Utils.BuildAdManagerAdRequest(request);
            Externs.GAMULoadInterstitialAd(this.InterstitialPtr, adUnitID, requestPtr);
            Externs.GADURelease(requestPtr);
        }

        // Show the interstitial ad on the screen.
        public void Show()
        {
            Externs.GADUShowInterstitial(this.InterstitialPtr);
        }

        // Returns the ad unit ID.
        public string GetAdUnitID()
        {
            return Externs.GAMUGetInterstitialAdUnitID(this.InterstitialPtr);
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            return new ResponseInfoClient(ResponseInfoClientType.AdLoaded, this.InterstitialPtr);
        }

        // Destroys the interstitial ad.
        public void DestroyInterstitial()
        {
            this.InterstitialPtr = IntPtr.Zero;
        }

        public void Dispose()
        {
            this.DestroyInterstitial();
            IntPtr clientPtr = Interlocked.Exchange(ref this._interstitialClientPtr, IntPtr.Zero);
            if (clientPtr != IntPtr.Zero)
            {
                ((GCHandle)clientPtr).Free();
            }
            GC.SuppressFinalize(this);
        }

        ~AdManagerInterstitialClient()
        {
            this.Dispose();
        }

#endregion

#region interstitial ad callback methods

        [MonoPInvokeCallback(typeof(GADUInterstitialAdLoadedCallback))]
        private static void InterstitialLoadedCallback(IntPtr interstitialClient)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = InterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdLoaded != null)
            {
                client.OnAdLoaded();
            }
        }

        [MonoPInvokeCallback(typeof(GADUInterstitialAdFailedToLoadCallback))]
        private static void InterstitialFailedToLoadCallback(
            IntPtr interstitialClient, IntPtr error)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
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
                    Format = InterstitialFormat,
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

        [MonoPInvokeCallback(typeof(GADUInterstitialPaidEventCallback))]
        private static void InterstitialPaidEventCallback(
            IntPtr interstitialClient, int precision, long value, string currencyCode)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPaid,
                Format = InterstitialFormat,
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

        [MonoPInvokeCallback(typeof(GAMUInterstitialAppEventCallback))]
        private static void InterstitialAppEventCallback(
            IntPtr interstitialClient, string name, string info)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            if (client.OnAppEvent != null)
            {
                client.OnAppEvent(new AppEvent()
                {
                    Name = name,
                    Data = info
                });
            }
        }

        [MonoPInvokeCallback(typeof(GADUInterstitialAdFailedToPresentFullScreenContentCallback))]
        private static void AdFailedToPresentFullScreenContentCallback(IntPtr interstitialClient, IntPtr error)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = InterstitialFormat,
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

        [MonoPInvokeCallback(typeof(GADUInterstitialAdWillPresentFullScreenContentCallback))]
        private static void AdWillPresentFullScreenContentCallback(IntPtr interstitialClient)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = InterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidPresentFullScreenContent != null)
            {
                client.OnAdDidPresentFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADUInterstitialAdDidDismissFullScreenContentCallback))]
        private static void AdDidDismissFullScreenContentCallback(IntPtr interstitialClient)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdDismissedFullScreenContent,
                Format = InterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidDismissFullScreenContent != null)
            {
                client.OnAdDidDismissFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADUInterstitialAdDidRecordImpressionCallback))]
        private static void AdDidRecordImpressionCallback(IntPtr interstitialClient)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShown,
                Format = InterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidRecordImpression != null)
            {
                client.OnAdDidRecordImpression();
            }
        }

        [MonoPInvokeCallback(typeof(GADUInterstitialAdDidRecordClickCallback))]
        private static void AdDidRecordClickCallback(IntPtr interstitialClient)
        {
            AdManagerInterstitialClient client = IntPtrToInterstitialClient(interstitialClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdClicked,
                Format = InterstitialFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdClicked != null)
            {
                client.OnAdClicked();
            }
        }

        private static AdManagerInterstitialClient IntPtrToInterstitialClient(
            IntPtr interstitialClient)
        {
            GCHandle handle = (GCHandle)interstitialClient;
            return handle.Target as AdManagerInterstitialClient;
        }

#endregion
    }
}
#endif
