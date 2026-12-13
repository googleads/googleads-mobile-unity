#if UNITY_IOS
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
using System.Runtime.InteropServices;
using System.Threading;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace GoogleMobileAds.iOS
{
    public class PictureInPictureAdClient :
        IPictureInPictureAdClient, IDisposable
    {
        private readonly IInsightsEmitter _insightsEmitter = InsightsEmitter.Instance;
        private const Insight.AdFormat PictureInPictureFormat =
            Insight.AdFormat.PictureInPicture;

        private IntPtr _pictureInPictureAdPtr;
        private IntPtr _pictureInPictureAdClientPtr;
        private string _adUnitId;

        #region Picture-in-Picture callback types

        internal delegate void GADUPictureInPictureAdLoadedCallback(
            IntPtr pipAdClient);

        internal delegate void GADUPictureInPictureAdFailToLoadCallback(
            IntPtr pipAdClient, IntPtr error);

        internal delegate void GADUPictureInPictureAdShownCallback(
            IntPtr pipAdClient);

        internal delegate void GADUPictureInPictureAdHiddenCallback(
            IntPtr pipAdClient);

        internal delegate void
            GADUPictureInPictureAdDidRecordImpressionCallback(
                IntPtr pipAdClient);

        internal delegate void GADUPictureInPictureAdDidRecordClickCallback(
            IntPtr pipAdClient);

        internal delegate void
            GADUPictureInPictureAdDidFailToShowCallback(
                IntPtr pipAdClient, IntPtr error);

        internal delegate void
            GADUPictureInPictureAdWillPresentFullScreenContentCallback(
                IntPtr pipAdClient);

        internal delegate void
            GADUPictureInPictureAdDidDismissFullScreenContentCallback(
                IntPtr pipAdClient);

        internal delegate void GADUPictureInPictureAdPaidEventCallback(
            IntPtr pipAdClient, int precision, long value,
            string currencyCode);

        #endregion

        public event Action OnAdLoaded;
        public event Action<LoadAdErrorClientEventArgs> OnAdFailedToLoad;
        public event Action OnAdShown;
        public event Action OnAdHidden;
        public event Action OnAdDidRecordImpression;
        public event Action OnAdClicked;
        public event Action<AdErrorClientEventArgs>
            OnAdFailedToPresentFullScreenContent;
        public event Action OnAdDidPresentFullScreenContent;
        public event Action OnAdDidDismissFullScreenContent;
        public event Action<AdValue> OnPaidEvent;

        public PictureInPictureAdClient()
        {
            CreatePictureInPictureAd();
        }

        // This property should be used when setting the _pictureInPictureAdPtr.
        private IntPtr PictureInPictureAdPtr
        {
            get
            {
                return this._pictureInPictureAdPtr;
            }
            set
            {
                IntPtr oldPtr = Interlocked.Exchange(ref this._pictureInPictureAdPtr, value);
                if (oldPtr != IntPtr.Zero)
                {
                    Externs.GADURelease(oldPtr);
                }
            }
        }

        public void CreatePictureInPictureAd()
        {
            if (this.PictureInPictureAdPtr != IntPtr.Zero)
            {
                return;
            }
            this._pictureInPictureAdClientPtr = (IntPtr)GCHandle.Alloc(this);
            this.PictureInPictureAdPtr =
                Externs.GADUCreatePictureInPictureAd(
                    this._pictureInPictureAdClientPtr);
            Externs.GADUSetPictureInPictureAdCallbacks(
                this.PictureInPictureAdPtr,
                PictureInPictureAdLoadedCallback,
                PictureInPictureAdFailedToLoadCallback,
                PictureInPictureAdShownCallback,
                PictureInPictureAdHiddenCallback,
                PictureInPictureAdDidRecordImpressionCallback,
                PictureInPictureAdDidRecordClickCallback,
                PictureInPictureAdDidFailToShowCallback,
                PictureInPictureAdWillPresentFullScreenContentCallback,
                PictureInPictureAdDidDismissFullScreenContentCallback,
                PictureInPictureAdPaidEventCallback);
        }

        public void LoadAd(string adUnitId, AdRequest request)
        {
            _adUnitId = adUnitId;
            if (this.PictureInPictureAdPtr == IntPtr.Zero)
            {
                CreatePictureInPictureAd();
            }
            IntPtr requestPtr = Utils.BuildAdRequest(request);
            Externs.GADULoadPictureInPictureAd(
                this.PictureInPictureAdPtr, adUnitId, requestPtr);
            Externs.GADURelease(requestPtr);
        }

        public void Show(PictureInPictureAdPosition position)
        {
            Externs.GADUShowPictureInPictureAd(
                this.PictureInPictureAdPtr, (int)position);
        }

        public void Hide()
        {
            Externs.GADUHidePictureInPictureAd(this.PictureInPictureAdPtr);
        }

        public void Destroy()
        {
            IntPtr adPtr = Interlocked.Exchange(ref this._pictureInPictureAdPtr, IntPtr.Zero);
            if (adPtr != IntPtr.Zero)
            {
                Externs.GADUDestroyPictureInPictureAd(adPtr);
                Externs.GADURelease(adPtr);
            }
        }

        public string GetAdUnitID()
        {
            return Externs.GADUGetPictureInPictureAdUnitID(
                this.PictureInPictureAdPtr);
        }

        public PictureInPictureAdPosition GetAdPosition()
        {
            return (PictureInPictureAdPosition)
                Externs.GADUGetPictureInPictureAdPosition(
                    this.PictureInPictureAdPtr);
        }

        public IResponseInfoClient GetResponseInfoClient()
        {
            return new ResponseInfoClient(
                ResponseInfoClientType.AdLoaded, this.PictureInPictureAdPtr);
        }

        public void Dispose()
        {
            this.Destroy();
            IntPtr clientPtr = Interlocked.Exchange(
                ref this._pictureInPictureAdClientPtr, IntPtr.Zero);
            if (clientPtr != IntPtr.Zero)
            {
                ((GCHandle)clientPtr).Free();
            }
            GC.SuppressFinalize(this);
        }

        ~PictureInPictureAdClient()
        {
            this.Dispose();
        }

        #region Picture-in-Picture ad callback methods

        private void EmitInsight(Insight.CuiName name, bool success = true)
        {
            _insightsEmitter.Emit(new Insight()
            {
                Name = name,
                Format = PictureInPictureFormat,
                AdUnitId = _adUnitId,
                Success = success,
            });
        }

        [MonoPInvokeCallback(typeof(GADUPictureInPictureAdLoadedCallback))]
        private static void PictureInPictureAdLoadedCallback(
            IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdLoaded);
            if (client.OnAdLoaded != null)
            {
                client.OnAdLoaded.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(GADUPictureInPictureAdFailToLoadCallback))]
        private static void PictureInPictureAdFailedToLoadCallback(
            IntPtr pipAdClient, IntPtr error)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                Externs.GADURelease(error);
                return;
            }
            LoadAdErrorClient loadAdErrorClient = new LoadAdErrorClient(error);
            try
            {
                client.EmitInsight(Insight.CuiName.AdLoaded, success: false);
                if (client.OnAdFailedToLoad != null)
                {
                    LoadAdErrorClientEventArgs args =
                        new LoadAdErrorClientEventArgs()
                    {
                        LoadAdErrorClient = loadAdErrorClient,
                    };
                    client.OnAdFailedToLoad.Invoke(args);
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

        [MonoPInvokeCallback(typeof(GADUPictureInPictureAdShownCallback))]
        private static void PictureInPictureAdShownCallback(
            IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client != null && client.OnAdShown != null)
            {
                client.OnAdShown.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(GADUPictureInPictureAdHiddenCallback))]
        private static void PictureInPictureAdHiddenCallback(
            IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client != null && client.OnAdHidden != null)
            {
                client.OnAdHidden.Invoke();
            }
        }

        [MonoPInvokeCallback(
            typeof(GADUPictureInPictureAdDidRecordImpressionCallback))]
        private static void PictureInPictureAdDidRecordImpressionCallback(
            IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdShown);
            if (client.OnAdDidRecordImpression != null)
            {
                client.OnAdDidRecordImpression.Invoke();
            }
        }

        [MonoPInvokeCallback(
            typeof(GADUPictureInPictureAdDidRecordClickCallback))]
        private static void PictureInPictureAdDidRecordClickCallback(
            IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdClicked);
            if (client.OnAdClicked != null)
            {
                client.OnAdClicked.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(
            GADUPictureInPictureAdDidFailToShowCallback))]
        private static void
            PictureInPictureAdDidFailToShowCallback(
                IntPtr pipAdClient, IntPtr error)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(
                Insight.CuiName.AdShowedFullScreenContent, success: false);
            if (client.OnAdFailedToPresentFullScreenContent != null)
            {
                AdErrorClientEventArgs args = new AdErrorClientEventArgs()
                {
                    AdErrorClient = new AdErrorClient(error),
                };
                client.OnAdFailedToPresentFullScreenContent.Invoke(args);
            }
        }

        [MonoPInvokeCallback(typeof(
            GADUPictureInPictureAdWillPresentFullScreenContentCallback))]
        private static void
            PictureInPictureAdWillPresentFullScreenContentCallback(
                IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdShowedFullScreenContent);
            if (client.OnAdDidPresentFullScreenContent != null)
            {
                client.OnAdDidPresentFullScreenContent.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(
            GADUPictureInPictureAdDidDismissFullScreenContentCallback))]
        private static void
            PictureInPictureAdDidDismissFullScreenContentCallback(
                IntPtr pipAdClient)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdDismissedFullScreenContent);
            if (client.OnAdDidDismissFullScreenContent != null)
            {
                client.OnAdDidDismissFullScreenContent.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(GADUPictureInPictureAdPaidEventCallback))]
        private static void PictureInPictureAdPaidEventCallback(
            IntPtr pipAdClient, int precision, long value,
            string currencyCode)
        {
            PictureInPictureAdClient client =
                IntPtrToPictureInPictureAdClient(pipAdClient);
            if (client == null)
            {
                return;
            }
            client.EmitInsight(Insight.CuiName.AdPaid);
            if (client.OnPaidEvent != null)
            {
                AdValue adValue = new AdValue()
                {
                    Precision = (AdValue.PrecisionType)precision,
                    Value = value,
                    CurrencyCode = currencyCode
                };
                client.OnPaidEvent.Invoke(adValue);
            }
        }

        private static PictureInPictureAdClient
            IntPtrToPictureInPictureAdClient(IntPtr pipAdClient)
        {
            GCHandle handle = (GCHandle)pipAdClient;
            return handle.Target as PictureInPictureAdClient;
        }

        #endregion
    }
}
#endif
