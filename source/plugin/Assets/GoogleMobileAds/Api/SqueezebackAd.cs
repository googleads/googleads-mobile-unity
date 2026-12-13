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
using UnityEngine;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.Api
{
    /// <summary>
    /// A Squeezeback ad that scales down the application content to reveal an ad in the
    /// surrounding L-shaped background area without interrupting gameplay.
    /// </summary>
    public class SqueezebackAd
    {
        /// <summary>
        /// Raised when the ad is estimated to have earned money.
        /// </summary>
        public event Action<AdValue> OnAdPaid;

        /// <summary>
        /// Raised when an ad is clicked.
        /// </summary>
        public event Action OnAdClicked;

        /// <summary>
        /// Raised when an impression is recorded for an ad.
        /// </summary>
        public event Action OnAdImpressionRecorded;

        /// <summary>
        /// Raised when the Squeezeback ad is displayed on the screen (after the squeeze animation).
        /// </summary>
        public event Action OnAdShown;

        /// <summary>
        /// Raised when the Squeezeback ad is hidden from the screen (after the unsqueeze animation).
        /// </summary>
        public event Action OnAdHidden;

        /// <summary>
        /// Raised when the Squeezeback ad fails to show on screen.
        /// </summary>
        public event Action<AdError> OnAdFailedToShow;

        /// <summary>
        /// Raised when an ad opened full-screen content.
        /// </summary>
        public event Action OnAdFullScreenContentOpened;

        /// <summary>
        /// Raised when the ad closed full-screen content.
        /// </summary>
        public event Action OnAdFullScreenContentClosed;

        protected internal ISqueezebackAdClient _client;

        protected internal SqueezebackAd() {}

        internal SqueezebackAd(ISqueezebackAdClient client)
        {
            _client = client;
            RegisterAdEvents();
        }

        /// <summary>
        /// Loads a Squeezeback ad.
        /// </summary>
        public static void Load(string adUnitId,
                                AdRequest request,
                                Action<SqueezebackAd, LoadAdError> adLoadCallback)
        {
            if (adLoadCallback == null)
            {
                Debug.LogError("adLoadCallback is null. No ad was loaded.");
                return;
            }

            var client = MobileAds.GetClientFactory().BuildSqueezebackAdClient();
            client.OnAdLoaded += () =>
            {
                var squeezebackAd = new SqueezebackAd(client);
                MobileAds.RaiseAction(() =>
                {
                    adLoadCallback(squeezebackAd, null);
                });
            };
            client.OnAdFailedToLoad += (error) =>
            {
                var loadAdError = (error != null && error.LoadAdErrorClient != null)
                    ? new LoadAdError(error.LoadAdErrorClient)
                    : null;
                MobileAds.RaiseAction(() =>
                {
                    adLoadCallback(null, loadAdError);
                });
            };
            client.LoadAd(adUnitId, request ?? new AdRequest());
        }

        /// <summary>
        /// Shows the Squeezeback ad on the screen by squeezing the application content.
        /// </summary>
        public void Show(SqueezebackAdOptions options = null)
        {
            if (_client != null)
            {
                _client.Show(options);
            }
        }

        /// <summary>
        /// Hides the Squeezeback ad from the screen and restores the application content.
        /// </summary>
        public void Hide()
        {
            if (_client != null)
            {
                _client.Hide();
            }
        }

        /// <summary>
        /// Destroys the Squeezeback ad and cleans up resources.
        /// </summary>
        public void Destroy()
        {
            if (_client != null)
            {
                _client.Destroy();
            }
        }

        /// <summary>
        /// Returns the ad unit ID.
        /// </summary>
        public string GetAdUnitID()
        {
            return _client != null ? _client.GetAdUnitID() : null;
        }

        /// <summary>
        /// Returns the ResponseInfo for the loaded ad, or null if unavailable.
        /// </summary>
        public ResponseInfo GetResponseInfo()
        {
            var responseInfoClient = _client != null ? _client.GetResponseInfoClient() : null;
            return responseInfoClient != null ? new ResponseInfo(responseInfoClient) : null;
        }

        private void RegisterAdEvents()
        {
            if (_client == null)
            {
                return;
            }

            _client.OnAdShown += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdShown != null)
                    {
                        OnAdShown();
                    }
                });
            };

            _client.OnAdHidden += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdHidden != null)
                    {
                        OnAdHidden();
                    }
                });
            };

            _client.OnAdFailedToShow += (error) =>
            {
                var adError = (error != null && error.AdErrorClient != null)
                    ? new AdError(error.AdErrorClient)
                    : null;
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdFailedToShow != null)
                    {
                        OnAdFailedToShow(adError);
                    }
                });
            };

            _client.OnAdClicked += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdClicked != null)
                    {
                        OnAdClicked();
                    }
                });
            };

            _client.OnAdDidRecordImpression += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdImpressionRecorded != null)
                    {
                        OnAdImpressionRecorded();
                    }
                });
            };

            _client.OnAdDidPresentFullScreenContent += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdFullScreenContentOpened != null)
                    {
                        OnAdFullScreenContentOpened();
                    }
                });
            };

            _client.OnAdDidDismissFullScreenContent += () =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdFullScreenContentClosed != null)
                    {
                        OnAdFullScreenContentClosed();
                    }
                });
            };

            _client.OnPaidEvent += (adValue) =>
            {
                MobileAds.RaiseAction(() =>
                {
                    if (OnAdPaid != null)
                    {
                        OnAdPaid(adValue);
                    }
                });
            };
        }
    }
}
