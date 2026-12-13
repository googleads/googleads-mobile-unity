// Copyright 2023 Google LLC. All Rights Reserved.

#import "GAMUInterstitial.h"

#import <CoreGraphics/CoreGraphics.h>
#import <UIKit/UIKit.h>

#import "GADUObjectCache.h"
#import "GADUPluginUtil.h"
#import "GAMUInterstitial.h"
#import "UnityInterface.h"


@interface GAMUInterstitial () <GADFullScreenContentDelegate, GADAppEventDelegate>
@end

@implementation GAMUInterstitial {
  // Keep a reference to the error object so references to Unity-level AdError objects are not
  // released until the ad object is released.
  NSError *_lastPresentError;
}

- (id)initWithAdManagerInterstitialClientReference:(GAMUTypeInterstitialClientRef * _Nonnull)
    interstitialClient {
  self = [super initWithInterstitialClientReference:interstitialClient];
  _interstitialClientGAM = interstitialClient;
  return self;
}

#if GMA_PREVIEW_FEATURES

+ (BOOL)isPreloadedAdAvailable:(NSString *)adUnitID {
  return [GAMInterstitialAd isPreloadedAdAvailable:adUnitID];
}

- (void)preloadedAdWithAdUnitID:(NSString *)adUnitID {
  self.interstitialAd = [GAMInterstitialAd preloadedAdWithAdUnitID:adUnitID];
  if (!self.interstitialAd) {
    NSLog(@"Preloaded ad failed to load for ad unit ID: %@", adUnitID);
    return;
  }
  self.interstitialAdGAM = (GAMInterstitialAd *)self.interstitialAd;
  self.interstitialAd.fullScreenContentDelegate = self;
  self.interstitialAdGAM.appEventDelegate = self;

  __weak GAMUInterstitial *weakSelf = self;
  self.interstitialAd.paidEventHandler = ^void(GADAdValue *_Nonnull adValue) {
    GAMUInterstitial *strongSelf = weakSelf;
    if (!strongSelf) {
      return;
    }
    if (strongSelf.paidEventCallback) {
      int64_t valueInMicros = [adValue.value decimalNumberByMultiplyingByPowerOf10:6].longLongValue;
      strongSelf.paidEventCallback(
          strongSelf.interstitialClient, (int)adValue.precision, valueInMicros,
          [adValue.currencyCode cStringUsingEncoding:NSUTF8StringEncoding]);
    }
  };
}

#endif  // GMA_PREVIEW_FEATURES

- (void)loadWithAdManagerAdUnitID:(nonnull NSString *)adUnitID
                          request:(nonnull GAMRequest *)request {
  __weak GAMUInterstitial *weakSelf = self;

  [GAMInterstitialAd
       loadWithAdManagerAdUnitID:adUnitID
                         request:request
      completionHandler:^(GAMInterstitialAd *_Nullable interstitialAd, NSError *_Nullable error) {
        GAMUInterstitial *strongSelf = weakSelf;
        if (!strongSelf) {
          return;
        }
        if (error || !interstitialAd) {
          if (strongSelf.adFailedToLoadCallback) {
            if (error) {
              GADUObjectCache *cache = GADUObjectCache.sharedInstance;
              cache[error.gadu_referenceKey] = error;
            }
            strongSelf.adFailedToLoadCallback(strongSelf.interstitialClient,
                                              (__bridge GADUTypeErrorRef)error);
          }
          return;
        }
        strongSelf.interstitialAd = interstitialAd;
        strongSelf.interstitialAdGAM = interstitialAd;
        strongSelf.interstitialAd.fullScreenContentDelegate = strongSelf;
        strongSelf.interstitialAdGAM.appEventDelegate = strongSelf;
        strongSelf.interstitialAd.paidEventHandler = ^void(GADAdValue *_Nonnull adValue) {
          GAMUInterstitial *strongSecondSelf = weakSelf;
          if (!strongSecondSelf) {
            return;
          }
          if (strongSecondSelf.paidEventCallback) {
            int64_t valueInMicros =
                [adValue.value decimalNumberByMultiplyingByPowerOf10:6].longLongValue;
            strongSecondSelf.paidEventCallback(
                strongSecondSelf.interstitialClient, (int)adValue.precision, valueInMicros,
                [adValue.currencyCode cStringUsingEncoding:NSUTF8StringEncoding]);
          }
        };
        if (strongSelf.adLoadedCallback) {
          strongSelf.adLoadedCallback(self.interstitialClient);
        }
      }];
}

#pragma mark GADAppEventDelegate Implementation

/// Called when the interstitial receives an app event.
- (void)interstitialAd:(nonnull GADInterstitialAd *)interstitialAd
    didReceiveAppEvent:(nonnull NSString *)name
              withInfo:(nullable NSString *)info {
  if (self.appEventCallback) {
    self.appEventCallback(self.interstitialClient, [name cStringUsingEncoding:NSUTF8StringEncoding],
        [info cStringUsingEncoding:NSUTF8StringEncoding]);
  }
}

@end
