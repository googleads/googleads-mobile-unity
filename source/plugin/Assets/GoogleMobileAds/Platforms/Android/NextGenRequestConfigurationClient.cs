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

using UnityEngine;

using GoogleMobileAds.Api;
using System.Collections.Generic;

namespace GoogleMobileAds.Android {
  public class NextGenRequestConfigurationClient {
    public static AndroidJavaObject BuildRequestConfiguration(
        RequestConfiguration requestConfiguration) {
      AndroidJavaObject requestConfigurationBuilder =
          new AndroidJavaObject(NextGenUtils.RequestConfigurationBuilderClassName);
      if (requestConfiguration.MaxAdContentRating != null) {
        AndroidJavaObject maxAdContentRating = null;
        string ratingValue = requestConfiguration.MaxAdContentRating.Value;
        if (ratingValue == Api.MaxAdContentRating.G.Value) {
          maxAdContentRating =
              new AndroidJavaClass(NextGenUtils.MaxAdContentRatingClassName)
                  .GetStatic<AndroidJavaObject>("MAX_AD_CONTENT_RATING_G");
        } else if (ratingValue == Api.MaxAdContentRating.PG.Value) {
          maxAdContentRating =
              new AndroidJavaClass(NextGenUtils.MaxAdContentRatingClassName)
                  .GetStatic<AndroidJavaObject>("MAX_AD_CONTENT_RATING_PG");
        } else if (ratingValue == Api.MaxAdContentRating.T.Value) {
          maxAdContentRating =
              new AndroidJavaClass(NextGenUtils.MaxAdContentRatingClassName)
                  .GetStatic<AndroidJavaObject>("MAX_AD_CONTENT_RATING_T");
        } else if (ratingValue == Api.MaxAdContentRating.MA.Value) {
          maxAdContentRating =
              new AndroidJavaClass(NextGenUtils.MaxAdContentRatingClassName)
                  .GetStatic<AndroidJavaObject>("MAX_AD_CONTENT_RATING_MA");
        } else {
          maxAdContentRating =
              new AndroidJavaClass(NextGenUtils.MaxAdContentRatingClassName)
                  .GetStatic<AndroidJavaObject>("MAX_AD_CONTENT_RATING_UNSPECIFIED");
        }

        requestConfigurationBuilder.Call<AndroidJavaObject>("setMaxAdContentRating",
                                                            maxAdContentRating);
      }

      if (requestConfiguration.TestDeviceIds.Count > 0) {
        AndroidJavaObject testDeviceIdsJavaObject =
            Utils.GetJavaListObject(requestConfiguration.TestDeviceIds);
        requestConfigurationBuilder = requestConfigurationBuilder.Call<AndroidJavaObject>(
            "setTestDeviceIds", testDeviceIdsJavaObject);
      }

      if (requestConfiguration.AgeRestrictedTreatment.HasValue) {
        AndroidJavaObject ageRestrictedTreatmentCode = null;
        switch (requestConfiguration.AgeRestrictedTreatment.GetValueOrDefault()) {
          case Api.AgeRestrictedTreatment.Child:
            ageRestrictedTreatmentCode =
                new AndroidJavaClass(NextGenUtils.AgeRestrictedTreatmentClassName)
                    .GetStatic<AndroidJavaObject>("CHILD");
            break;
          case Api.AgeRestrictedTreatment.Teen:
            ageRestrictedTreatmentCode =
                new AndroidJavaClass(NextGenUtils.AgeRestrictedTreatmentClassName)
                    .GetStatic<AndroidJavaObject>("TEEN");
            break;
          case Api.AgeRestrictedTreatment.Unspecified:
            ageRestrictedTreatmentCode =
                new AndroidJavaClass(NextGenUtils.AgeRestrictedTreatmentClassName)
                    .GetStatic<AndroidJavaObject>("UNSPECIFIED");
            break;
        }

        if (ageRestrictedTreatmentCode != null) {
          requestConfigurationBuilder.Call<AndroidJavaObject>("setAgeRestrictedTreatment",
                                                              ageRestrictedTreatmentCode);
        }
      }
      if (requestConfiguration.PublisherPrivacyPersonalizationState.HasValue) {
        AndroidJavaObject personalizationState = null;
        switch (requestConfiguration.PublisherPrivacyPersonalizationState.GetValueOrDefault()) {
          case Api.PublisherPrivacyPersonalizationState.Default:
            personalizationState =
                new AndroidJavaClass(NextGenUtils.PublisherPrivacyPersonalizationStateEnumName)
                    .GetStatic<AndroidJavaObject>("DEFAULT");
            break;
          case Api.PublisherPrivacyPersonalizationState.Disabled:
            personalizationState =
                new AndroidJavaClass(NextGenUtils.PublisherPrivacyPersonalizationStateEnumName)
                    .GetStatic<AndroidJavaObject>("DISABLED");
            break;
          case Api.PublisherPrivacyPersonalizationState.Enabled:
            personalizationState =
                new AndroidJavaClass(NextGenUtils.PublisherPrivacyPersonalizationStateEnumName)
                    .GetStatic<AndroidJavaObject>("ENABLED");
            break;
        }

        if (personalizationState != null) {
          requestConfigurationBuilder.Call<AndroidJavaObject>(
              "setPublisherPrivacyPersonalizationState", personalizationState);
        }
      }
      return requestConfigurationBuilder.Call<AndroidJavaObject>("build");
    }

    public static RequestConfiguration GetRequestConfiguration(
        AndroidJavaObject androidRequestConfiguration) {
      AndroidJavaObject ageRestrictedTreatmentEnum =
          androidRequestConfiguration.Call<AndroidJavaObject>("getAgeRestrictedTreatment");
      AgeRestrictedTreatment ageRestrictedTreatment = AgeRestrictedTreatment.Unspecified;
      if (ageRestrictedTreatmentEnum != null) {
        int value = ageRestrictedTreatmentEnum.Call<int>("getValue");
        ageRestrictedTreatment = (AgeRestrictedTreatment)value;
      }

      MaxAdContentRating maxAdContentRating = MaxAdContentRating.ToMaxAdContentRating(
          androidRequestConfiguration.Call<string>("getMaxAdContentRating"));
      List<string> testDeviceIds = GoogleMobileAds.Android.Utils.GetCsTypeList(
          androidRequestConfiguration.Call<AndroidJavaObject>("getTestDeviceIds"));

      AndroidJavaObject publisherPrivacyPersonalizationStateEnum =
          androidRequestConfiguration.Call<AndroidJavaObject>(
              "getPublisherPrivacyPersonalizationState");
      PublisherPrivacyPersonalizationState publisherPrivacyPersonalizationState =
          (PublisherPrivacyPersonalizationState)publisherPrivacyPersonalizationStateEnum.Call<int>(
              "ordinal");

      RequestConfiguration requestConfiguration = new RequestConfiguration() {
        MaxAdContentRating = maxAdContentRating,
        AgeRestrictedTreatment = ageRestrictedTreatment,
        TestDeviceIds = testDeviceIds,
        PublisherPrivacyPersonalizationState = publisherPrivacyPersonalizationState
      };

      return requestConfiguration;
    }
  }

}
