/*
 * Copyright (C) 2026 Google LLC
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
import android.util.Log;
import androidx.annotation.ColorInt;
import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.annotation.VisibleForTesting;
import com.google.android.libraries.ads.mobile.sdk.common.AdLoadCallback;
import com.google.android.libraries.ads.mobile.sdk.common.AdValue;
import com.google.android.libraries.ads.mobile.sdk.common.FullScreenContentError;
import com.google.android.libraries.ads.mobile.sdk.common.LoadAdError;
import com.google.android.libraries.ads.mobile.sdk.common.ResponseInfo;
import com.google.android.libraries.ads.mobile.sdk.squeezeback.SqueezebackAd;
import com.google.android.libraries.ads.mobile.sdk.squeezeback.SqueezebackAdEventCallback;
import com.google.android.libraries.ads.mobile.sdk.squeezeback.SqueezebackAdOptions;
import com.google.android.libraries.ads.mobile.sdk.squeezeback.SqueezebackAdRequest;
import java.util.Objects;
import java.util.concurrent.Executor;

/** Native Java implementation for Squeezeback ads in the Google Mobile Ads Unity plugin. */
public class UnitySqueezebackAd {

  private static final String LOG_TAG = "GoogleMobileAds";

  private final Activity activity;
  private final UnitySqueezebackAdCallback callback;
  private final AdWrapper<SqueezebackAd> adWrapper;
  private final Executor executor;
  @Nullable private volatile SqueezebackAd squeezebackAd;

  public UnitySqueezebackAd(
      @NonNull Activity activity, @NonNull UnitySqueezebackAdCallback callback) {
    this(activity, callback, AdWrapper.forSqueezeback(), UnityExecutor.getExecutor());
  }

  @VisibleForTesting
  UnitySqueezebackAd(
      @NonNull Activity activity,
      @NonNull UnitySqueezebackAdCallback callback,
      AdWrapper<SqueezebackAd> adWrapper,
      @NonNull Executor executor) {
    this.activity = Objects.requireNonNull(activity);
    this.callback = Objects.requireNonNull(callback);
    this.adWrapper = adWrapper;
    this.executor = Objects.requireNonNull(executor);
  }

  /**
   * Loads a Squeezeback ad.
   *
   * @param request The native {@link SqueezebackAdRequest} object.
   */
  public void load(final SqueezebackAdRequest request) {
    try {
      adWrapper.load(
          request,
          new AdLoadCallback<SqueezebackAd>() {
            @Override
            public void onAdLoaded(@NonNull SqueezebackAd ad) {
              ad.setAdEventCallback(createEventCallback());
              squeezebackAd = ad;
              executor.execute(callback::onAdLoaded);
            }

            @Override
            public void onAdFailedToLoad(@NonNull LoadAdError loadAdError) {
              executor.execute(() -> callback.onAdFailedToLoad(loadAdError));
            }
          });
    } catch (RuntimeException e) {
      Log.e(LOG_TAG, "Failed to load SqueezebackAd.", e);
      LoadAdError error =
          new LoadAdError(
              LoadAdError.ErrorCode.INTERNAL_ERROR,
              e.getMessage() != null ? e.getMessage() : e.toString(),
              /* responseInfo= */ null);
      executor.execute(() -> callback.onAdFailedToLoad(error));
    }
  }

  /** Shows the Squeezeback ad with default options. */
  public void show() {
    showWithOptions(/* options= */ null);
  }

  /**
   * Shows the Squeezeback ad with the specified fallback background color.
   *
   * @param fallbackBackgroundColor The fallback ARGB background color ({@code 0xAARRGGBB}).
   */
  public void show(@ColorInt int fallbackBackgroundColor) {
    SqueezebackAdOptions options =
        new SqueezebackAdOptions.Builder()
            .setFallbackBackgroundColor(fallbackBackgroundColor)
            .build();
    showWithOptions(options);
  }

  /** Hides the Squeezeback ad. */
  public void hide() {
    activity.runOnUiThread(() -> {
      SqueezebackAd loadedAd = squeezebackAd;
      if (loadedAd != null) {
        loadedAd.hide();
      }
    });
  }

  /** Destroys the Squeezeback ad and cleans up references. */
  public void destroy() {
    activity.runOnUiThread(() -> {
      SqueezebackAd loadedAd = squeezebackAd;
      squeezebackAd = null;
      if (loadedAd != null) {
        loadedAd.destroy();
      }
    });
  }

  /** Returns {@link ResponseInfo} for the loaded ad, if available. */
  @Nullable
  public ResponseInfo getResponseInfo() {
    SqueezebackAd loadedAd = squeezebackAd;
    return loadedAd != null ? loadedAd.getResponseInfo() : null;
  }

  /** Returns the {@link SqueezebackAd} ad unit ID, if available. */
  @Nullable
  public String getAdUnitId() {
    SqueezebackAd loadedAd = squeezebackAd;
    return loadedAd != null ? loadedAd.getAdUnitId() : null;
  }

  private void showWithOptions(@Nullable SqueezebackAdOptions options) {
    activity.runOnUiThread(() -> {
      SqueezebackAd loadedAd = squeezebackAd;
      if (loadedAd == null) {
        Log.e(LOG_TAG, "Failed to show SqueezebackAd: ad is null.");
        return;
      }
      if (options != null) {
        loadedAd.show(activity, options);
      } else {
        loadedAd.show(activity);
      }
    });
  }

  private SqueezebackAdEventCallback createEventCallback() {
    return new SqueezebackAdEventCallback() {
      @Override
      public void onAdShown() {
        executor.execute(callback::onAdShown);
      }

      @Override
      public void onAdHidden() {
        executor.execute(callback::onAdHidden);
      }

      @Override
      public void onAdFailedToShow(@NonNull FullScreenContentError error) {
        executor.execute(() -> callback.onAdFailedToShow(error));
      }

      @Override
      public void onAdFailedToShowFullScreenContent(@NonNull FullScreenContentError error) {
        executor.execute(() -> callback.onAdFailedToShowFullScreenContent(error));
      }

      @Override
      public void onAdClicked() {
        executor.execute(callback::onAdClicked);
      }

      @Override
      public void onAdImpression() {
        executor.execute(callback::onAdImpression);
      }

      @Override
      public void onAdShowedFullScreenContent() {
        executor.execute(callback::onAdShowedFullScreenContent);
      }

      @Override
      public void onAdDismissedFullScreenContent() {
        executor.execute(callback::onAdDismissedFullScreenContent);
      }

      @Override
      public void onAdPaid(@NonNull AdValue adValue) {
        executor.execute(() ->
            callback.onPaidEvent(
                Util.getAdValuePrecisionType(adValue.getPrecisionType()),
                adValue.getValueMicros(),
                adValue.getCurrencyCode()));
      }
    };
  }
}
