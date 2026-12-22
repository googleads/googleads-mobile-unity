/*
 * Copyright (C) 2026 Google, Inc.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *      http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
package com.google.unity.ads.nextgen;

import android.app.Activity;
import android.view.View;
import com.google.android.libraries.ads.mobile.sdk.banner.AdView;
import com.google.android.libraries.ads.mobile.sdk.banner.BannerAd;
import com.google.android.libraries.ads.mobile.sdk.banner.BannerAdRequest;
import com.google.android.libraries.ads.mobile.sdk.common.AdLoadCallback;

/** A wrapper around {@link AdView} to improve unit testability. */
class AdViewWrapper {

  /** Factory for creating {@link AdViewWrapper} instances on the UI thread. */
  interface Factory {
    AdViewWrapper create(Activity activity);
  }

  private final AdView adView;

  AdViewWrapper(Activity activity) {
    this.adView = new AdView(activity);
  }

  View getView() {
    return adView;
  }

  void loadAd(BannerAdRequest adRequest, AdLoadCallback<BannerAd> callback) {
    adView.loadAd(adRequest, callback);
  }

  void registerBannerAd(BannerAd bannerAd, Activity activity) {
    adView.registerBannerAd(bannerAd, activity);
  }

  void destroy() {
    adView.destroy();
  }
}
