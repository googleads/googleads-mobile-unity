#if UNITY_IOS
// Copyright (C) 2021 Google LLC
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
using System.Runtime.InteropServices;
using System.Threading;

using UnityEngine;

using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    public class AppOpenAdClient : IAppOpenAdClient, IDisposable
    {
        public long PlacementId {
            get
            {
                if (this.AppOpenAdPtr == IntPtr.Zero)
                {
                    return 0;
                }
                return Externs.GADUGetAppOpenAdPlacementID(this.AppOpenAdPtr);
            }

            set
            {
                if (this.AppOpenAdPtr == IntPtr.Zero)
                {
                    Debug.LogError("Call CreateAppOpenAd before setting PlacementId.");
                    return;
                }
                Externs.GADUSetAppOpenAdPlacementID(this.AppOpenAdPtr, value);
            }
        }

        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;
        private const Insight.AdFormat AppOpenFormat = Insight.AdFormat.AppOpen;

        private IntPtr appOpenAdPtr;
        private IntPtr appOpenAdClientPtr;
        private string _adUnitId;

        #region app open callback types

        internal delegate void GADUAppOpenAdLoadedCallback(
            IntPtr appOpenAdClient);

        internal delegate void GADUAppOpenAdFailToLoadCallback(
            IntPtr appOpenAdClient, IntPtr error);

        internal delegate void GADUAppOpenAdPaidEventCallback(
            IntPtr appOpenAdClient, int precision, long value, string currencyCode);

        #endregion

        #region full screen content callback types

        internal delegate void GADUAppOpenAdFailedToPresentFullScreenContentCallback(
            IntPtr appOpenAdClient, IntPtr error);

        internal delegate void GADUAppOpenAdWillPresentFullScreenContentCallback(IntPtr appOpenAdClient);

        internal delegate void GADUAppOpenAdDidDismissFullScreenContentCallback(IntPtr appOpenAdClient);

        internal delegate void GADUAppOpenAdDidRecordImpressionCallback(IntPtr appOpenAdClient);

        internal delegate void GADUAppOpenAdDidRecordClickCallback(IntPtr appOpenAdClient);
        #endregion

        public event Action OnAdLoaded;

        public event Action<LoadAdErrorClientEventArgs> OnAdFailedToLoad;

        public event Action<AdValue> OnPaidEvent;

        public event Action<AdErrorClientEventArgs> OnAdFailedToPresentFullScreenContent;

        public event Action OnAdDidPresentFullScreenContent;

        public event Action OnAdDidRecordImpression;

        public event Action OnAdClicked;

        public event Action OnAdDidDismissFullScreenContent;

        // This property should be used when setting the appOpenAdPtr.
        private IntPtr AppOpenAdPtr
        {
            get
            {
                return this.appOpenAdPtr;
            }

            set
            {
                IntPtr oldPtr = Interlocked.Exchange(ref this.appOpenAdPtr, value);
                if (oldPtr != IntPtr.Zero)
                {
                    Externs.GADURelease(oldPtr);
                }
            }
        }

        internal void CreateAppOpenAdWithReference(IntPtr appOpenAdClientRef, IntPtr appOpenAdRef)
        {
            appOpenAdClientPtr = appOpenAdClientRef;
            AppOpenAdPtr = appOpenAdRef;

            Externs.GADUSetAppOpenAdCallbacks(
                AppOpenAdPtr,
                AppOpenAdLoadedCallback,
                AppOpenAdFailedToLoadCallback,
                AppOpenAdPaidEventCallback,
                AdFailedToPresentFullScreenContentCallback,
                AdWillPresentFullScreenContentCallback,
                AdDidDismissFullScreenContentCallback,
                AdDidRecordImpressionCallback,
                AdDidRecordClickCallback);
        }

        #region IAppOpenAdClient implementation

        public void CreateAppOpenAd()
        {
            this.appOpenAdClientPtr = (IntPtr)GCHandle.Alloc(this);
            this.AppOpenAdPtr = Externs.GADUCreateAppOpenAd(this.appOpenAdClientPtr);

            Externs.GADUSetAppOpenAdCallbacks(
                    this.AppOpenAdPtr,
                    AppOpenAdLoadedCallback,
                    AppOpenAdFailedToLoadCallback,
                    AppOpenAdPaidEventCallback,
                    AdFailedToPresentFullScreenContentCallback,
                    AdWillPresentFullScreenContentCallback,
                    AdDidDismissFullScreenContentCallback,
                    AdDidRecordImpressionCallback,
                    AdDidRecordClickCallback);
        }

#if GMA_PREVIEW_FEATURES

        // Verify if an ad is preloaded and available to show.
        public bool IsAdAvailable(string adUnitId)
        {
            return Externs.GADUAppOpenIsPreloadedAdAvailable(adUnitId);
        }

        // Returns the next pre-loaded app open ad and null if no ad is available.
        public IAppOpenAdClient PollAd(string adUnitId)
        {
            this._adUnitId = adUnitId;
            Externs.GADUAppOpenPreloadedAdWithAdUnitID(this.AppOpenAdPtr, adUnitId);
            return this;
        }

#endif

        // Load an ad.
        public void LoadAd(string adUnitID, AdRequest request)
        {
            _adUnitId = adUnitID;
            IntPtr requestPtr = Utils.BuildAdManagerAdRequest(request);
            Externs.GADULoadAppOpenAdWithAdUnitID(this.AppOpenAdPtr, adUnitID,  requestPtr);
            Externs.GADURelease(requestPtr);
        }

        // Show the app open ad on the screen.
        public void Show()
        {
            Externs.GADUShowAppOpenAd(this.AppOpenAdPtr);
        }

        // Returns the ad unit ID.
        public string GetAdUnitID()
        {
            return Externs.GADUGetAppOpenAdUnitID(this.AppOpenAdPtr);
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            return new ResponseInfoClient(ResponseInfoClientType.AdLoaded, this.AppOpenAdPtr);
        }

        // Destroys the app open ad.
        public void DestroyAppOpenAd()
        {
            this.AppOpenAdPtr = IntPtr.Zero;
        }

        public void Dispose()
        {
            this.DestroyAppOpenAd();
            IntPtr clientPtr = Interlocked.Exchange(ref this.appOpenAdClientPtr, IntPtr.Zero);
            if (clientPtr != IntPtr.Zero)
            {
                ((GCHandle)clientPtr).Free();
            }
            GC.SuppressFinalize(this);
        }

        ~AppOpenAdClient()
        {
            this.Dispose();
        }

        #endregion

        #region App open ad callback methods

        [MonoPInvokeCallback(typeof(GADUAppOpenAdLoadedCallback))]
        private static void AppOpenAdLoadedCallback(IntPtr appOpenAdClient)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdLoaded != null)
            {
                client.OnAdLoaded();
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdFailToLoadCallback))]
        private static void AppOpenAdFailedToLoadCallback(
            IntPtr appOpenAdClient, IntPtr error)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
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
                    Format = AppOpenFormat,
                    AdUnitId = client._adUnitId,
                    Success = false,
                });
                if (client.OnAdFailedToLoad != null)
                {
                    LoadAdErrorClientEventArgs args = new LoadAdErrorClientEventArgs()
                    {
                        LoadAdErrorClient = loadAdErrorClient,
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

        [MonoPInvokeCallback(typeof(GADUAppOpenAdPaidEventCallback))]
        private static void AppOpenAdPaidEventCallback(
            IntPtr appOpenAdClient, int precision, long value, string currencyCode)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPaid,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnPaidEvent != null)
            {
                AdValue adValue = new AdValue()
                {
                    Precision = (AdValue.PrecisionType) precision,
                    Value = value,
                    CurrencyCode = currencyCode
                };
                client.OnPaidEvent(adValue);
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdFailedToPresentFullScreenContentCallback))]
        private static void AdFailedToPresentFullScreenContentCallback(
            IntPtr appOpenAdClient, IntPtr error)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
                Success = false,
            });
            if (client.OnAdFailedToPresentFullScreenContent != null)
            {
                AdErrorClientEventArgs args = new AdErrorClientEventArgs()
                {
                    AdErrorClient = new AdErrorClient(error),
                };
                client.OnAdFailedToPresentFullScreenContent(args);
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdWillPresentFullScreenContentCallback))]
        private static void AdWillPresentFullScreenContentCallback(IntPtr appOpenAdClient)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidPresentFullScreenContent != null)
            {
                client.OnAdDidPresentFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdDidDismissFullScreenContentCallback))]
        private static void AdDidDismissFullScreenContentCallback(IntPtr appOpenAdClient)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdDismissedFullScreenContent,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidDismissFullScreenContent != null)
            {
                client.OnAdDidDismissFullScreenContent();
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdDidRecordImpressionCallback))]
        private static void AdDidRecordImpressionCallback(IntPtr appOpenAdClient)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShown,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdDidRecordImpression != null)
            {
                client.OnAdDidRecordImpression();
            }
        }

        [MonoPInvokeCallback(typeof(GADUAppOpenAdDidRecordClickCallback))]
        private static void AdDidRecordClickCallback(IntPtr appOpenAdClient)
        {
            AppOpenAdClient client = IntPtrToAppOpenAdClient(appOpenAdClient);
            client._insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdClicked,
                Format = AppOpenFormat,
                AdUnitId = client._adUnitId,
            });
            if (client.OnAdClicked != null)
            {
                client.OnAdClicked();
            }
        }

        private static AppOpenAdClient IntPtrToAppOpenAdClient(IntPtr appOpenAdClient)
        {
            GCHandle handle = (GCHandle)appOpenAdClient;
            return handle.Target as AppOpenAdClient;
        }

        #endregion
    }
}
#endif
