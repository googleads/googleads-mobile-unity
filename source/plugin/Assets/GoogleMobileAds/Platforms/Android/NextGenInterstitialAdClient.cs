// Copyright (C) 2015 Google, Inc.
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

using GoogleMobileAds.Api;
using GoogleMobileAds.Api.AdManager;
using GoogleMobileAds.Common;
using UnityEngine;

namespace GoogleMobileAds.Android
{
    public class NextGenInterstitialAdClient : AndroidJavaProxy, IInterstitialClient, IAdManagerInterstitialClient
    {
      private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;
      private const Insight.AdFormat InterstitialFormat = Insight.AdFormat.Interstitial;

      internal AndroidJavaObject androidInterstitialAd;
      private string _adUnitId;

      public NextGenInterstitialAdClient()
          : base(NextGenUtils.UnityInterstitialAdCallbackClassName) {
        AndroidJavaClass playerClass = new AndroidJavaClass(Utils.UnityActivityClassName);
        AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity");
        androidInterstitialAd =
            new AndroidJavaObject(NextGenUtils.UnityInterstitialAdClassName, activity, this);
      }

        public event Action OnAdLoaded;

        public event Action<LoadAdErrorClientEventArgs> OnAdFailedToLoad;

        public event Action<AdErrorClientEventArgs> OnAdFailedToPresentFullScreenContent;

        public event Action OnAdDidPresentFullScreenContent;

        public event Action OnAdDidDismissFullScreenContent;

        public event Action OnAdDidRecordImpression;

        public event Action<AdValue> OnPaidEvent;

        public event Action OnAdClicked;

        public event Action<AppEvent> OnAppEvent;

        #region IGoogleMobileAdsInterstitialClient implementation

        // Creates an interstitial ad.
        public void CreateInterstitialAd()
        {
            // No op.
        }

        // Loads an ad.
        public void LoadAd(string adUnitId, AdRequest request)
        {
          _adUnitId = adUnitId;
          NextGenUtils.CrashIfSdkNotInitialized();
          androidInterstitialAd.Call("load",
                                     NextGenUtils.GetAdRequestJavaObject(request, adUnitId));
        }

        // Presents the interstitial ad on the screen.
        public void Show()
        {
          androidInterstitialAd.Call("show");
        }

        // Destroys the interstitial ad.
        public void DestroyInterstitial()
        {
            // Currently we don't have to do anything on destroy.
        }

        // Returns the ad unit ID.
        public string GetAdUnitID()
        {
            return this.androidInterstitialAd.Call<string>("getAdUnitId");
        }

        public long PlacementId
        {
          get { return androidInterstitialAd.Call<long>("getPlacementId"); }
          set { androidInterstitialAd.Call("setPlacementId", value); }
        }

        // Returns ad request response info
        public IResponseInfoClient GetResponseInfoClient()
        {
          var responseInfoJavaObject =
              androidInterstitialAd.Call<AndroidJavaObject>("getResponseInfo");
          return new NextGenResponseInfoClient(responseInfoJavaObject);
        }

        #endregion

        #if GMA_PREVIEW_FEATURES

        // Ad Preloading v1 will not be supported in NextGen.
        public bool IsAdAvailable(string adUnitId)
        {
            return false;
        }

        public IInterstitialClient PollAd(string adUnitId)
        {
            return null;
        }

#endif

        #region Callbacks from UnityInterstitialAdCallback.

        public void onInterstitialAdLoaded()
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
                ResponseInfoClientProvider = GetResponseInfoClient,
            });

            if (this.OnAdLoaded != null)
            {
                this.OnAdLoaded();
            }
        }

        public void onInterstitialAdFailedToLoad(AndroidJavaObject error)
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdLoaded,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
                Success = false,
                LoadAdErrorClientProvider =
                    () => error != null ? new NextGenLoadAdErrorClient(error) : null,
            });

            if (this.OnAdFailedToLoad != null)
            {
                LoadAdErrorClientEventArgs args = new LoadAdErrorClientEventArgs()
                {
                    LoadAdErrorClient = new NextGenLoadAdErrorClient(error)
                };
                this.OnAdFailedToLoad(args);
            }
        }

        void onAdFailedToShowFullScreenContent(AndroidJavaObject error)
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
                Success = false,
            });

            if (this.OnAdFailedToPresentFullScreenContent != null)
            {
                AdErrorClientEventArgs args = new AdErrorClientEventArgs()
                {
                    AdErrorClient = new NextGenFullScreenContentErrorClient(error),
                };
                this.OnAdFailedToPresentFullScreenContent(args);
            }
        }

        void onAdShowedFullScreenContent()
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShowedFullScreenContent,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
            });

            if (this.OnAdDidPresentFullScreenContent != null)
            {
                this.OnAdDidPresentFullScreenContent();
            }
        }


        void onAdDismissedFullScreenContent()
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdDismissedFullScreenContent,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
            });

            if (this.OnAdDidDismissFullScreenContent != null)
            {
                this.OnAdDidDismissFullScreenContent();
            }
        }

        void onAdImpression()
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdShown,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
            });

            if (this.OnAdDidRecordImpression != null)
            {
                this.OnAdDidRecordImpression();
            }
        }

        internal void onAdClicked()
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdClicked,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
            });

            if (this.OnAdClicked != null)
            {
                this.OnAdClicked();
            }
        }

        void onPaidEvent(int precision, long valueInMicros, string currencyCode)
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = Insight.CuiName.AdPaid,
                Format = InterstitialFormat,
                AdUnitId = _adUnitId,
            });

            if (this.OnPaidEvent != null)
            {
                AdValue adValue = new AdValue()
                {
                    Precision = (AdValue.PrecisionType) precision,
                    Value = valueInMicros,
                    CurrencyCode = currencyCode
                };
                this.OnPaidEvent(adValue);
            }
        }

        public void onAppEvent(string name, string data)
        {
            if (this.OnAppEvent != null)
            {
                this.OnAppEvent(new AppEvent() { Name = name, Data = data });
            }
        }

#if GMA_PREVIEW_FEATURES
        public IAdManagerInterstitialClient PollAdManagerAd(string adUnitId)
        {
            return null;
        }
#endif

        #endregion
    }
}
