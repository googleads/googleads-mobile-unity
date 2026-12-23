using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GoogleMobileAds.Editor
{
  internal class GoogleMobileAdsSettings : ScriptableObject
  {
    private const string MobileAdsSettingsResDir = "Assets/GoogleMobileAds/Resources";

    private const string MobileAdsSettingsFile = "GoogleMobileAdsSettings";

    private const string MobileAdsSettingsFileExtension = ".asset";

    // Project-relative path of the settings asset.
    internal const string AssetPath =
        MobileAdsSettingsResDir + "/" + MobileAdsSettingsFile + MobileAdsSettingsFileExtension;

    public enum GmaAndroidSdk
    {
      Standard = 0,
      NextGen = 1
    }

    internal static GoogleMobileAdsSettings LoadInstance()
    {
      // Read from resources.
      var instance = Resources.Load<GoogleMobileAdsSettings>(MobileAdsSettingsFile);

      // Create instance if null.
      if (instance == null)
      {
        Directory.CreateDirectory(MobileAdsSettingsResDir);
        instance = ScriptableObject.CreateInstance<GoogleMobileAdsSettings>();
        string assetPath = Path.Combine(MobileAdsSettingsResDir,
                                        MobileAdsSettingsFile + MobileAdsSettingsFileExtension);
        AssetDatabase.CreateAsset(instance, assetPath);
        AssetDatabase.SaveAssets();
      }

      return instance;
    }

    [SerializeField]
    private string adMobAndroidAppId = string.Empty;

    [SerializeField]
    private string adMobIOSAppId = string.Empty;

    [SerializeField]
    private bool enableKotlinXCoroutinesPackagingOption = true;

    [SerializeField]
    private bool enableAndroidHardwareAcceleration = false;

    [SerializeField]
    private bool enableGradleBuildPreProcessor = true;

    [SerializeField]
    private bool disableOptimizeInitialization;

    [SerializeField]
    private bool disableOptimizeAdLoading;

    [SerializeField]
    private string userTrackingUsageDescription;

    [SerializeField]
    private string userLanguage = "en";

    [SerializeField]
    private bool overrideDefaultGmaAndroidSdk = false;

    [SerializeField]
    private int selectedGmaAndroidSdk = 0;

    // The EDM opt-out depends on `enableExternalDependencyManager` and `edmPackageDetected`
    // persisting in the settings asset, which is shared through version control and is not
    // shipped in the `.unitypackage`. If they are lost or reset, `EdmDependencyInstaller` treats
    // the project as a first-time import and adds EDM back, undoing the publisher's removal.
    //
    // When true, the plugin installs and uses Unity's External Dependency Manager package.
    // Disabled automatically when the publisher removes the package after it was installed.
    [SerializeField]
    private bool enableExternalDependencyManager = true;

    // Whether Unity's External Dependency Manager package has been detected in this project.
    // Used to tell a publisher removal apart from a first-time import.
    [SerializeField]
    private bool edmPackageDetected;

    // The version of EDM that the plugin most recently added to this project. If the plugin
    // requires a different version, it adds EDM again at that version.
    [SerializeField]
    private string addedEdmVersion;

    [SerializeField]
    private int debugGeography = 0;

    [SerializeField]
    private List<string> testDeviceHashedIds = new List<string>();

    public string GoogleMobileAdsAndroidAppId
    {
      get { return adMobAndroidAppId; }

      set { adMobAndroidAppId = value; }
    }

    public bool EnableGradleBuildPreProcessor
    {
      get { return enableGradleBuildPreProcessor; }

      set { enableGradleBuildPreProcessor = value; }
    }

    public bool EnableKotlinXCoroutinesPackagingOption
    {
      get { return enableKotlinXCoroutinesPackagingOption; }

      set { enableKotlinXCoroutinesPackagingOption = value; }
    }

    public bool EnableAndroidHardwareAcceleration
    {
      get { return enableAndroidHardwareAcceleration; }

      set { enableAndroidHardwareAcceleration = value; }
    }

    public string GoogleMobileAdsIOSAppId
    {
      get { return adMobIOSAppId; }

      set { adMobIOSAppId = value; }
    }

    public bool DisableOptimizeInitialization
    {
      get { return disableOptimizeInitialization; }

      set { disableOptimizeInitialization = value; }
    }

    public bool DisableOptimizeAdLoading
    {
      get { return disableOptimizeAdLoading; }

      set { disableOptimizeAdLoading = value; }
    }

    public string UserTrackingUsageDescription
    {
      get { return userTrackingUsageDescription; }

      set { userTrackingUsageDescription = value; }
    }

    public string UserLanguage
    {
      get { return userLanguage; }

      set { userLanguage = value; }
    }

    public bool OverrideDefaultGmaAndroidSdk
    {
      get { return overrideDefaultGmaAndroidSdk; }

      set { overrideDefaultGmaAndroidSdk = value; }
    }

    public int SelectedGmaAndroidSdk
    {
      get { return selectedGmaAndroidSdk; }

      set { selectedGmaAndroidSdk = value; }
    }

    public bool EnableExternalDependencyManager
    {
      get { return enableExternalDependencyManager; }

      set { enableExternalDependencyManager = value; }
    }

    public bool EdmPackageDetected
    {
      get { return edmPackageDetected; }

      set { edmPackageDetected = value; }
    }

    public string AddedEdmVersion
    {
      get { return addedEdmVersion; }

      set { addedEdmVersion = value; }
    }

    public int DebugGeography
    {
      get { return debugGeography; }

      set { debugGeography = value; }
    }

    public List<string> TestDeviceHashedIds
    {
      get { return testDeviceHashedIds ?? (testDeviceHashedIds = new List<string>()); }

      set { testDeviceHashedIds = value ?? new List<string>(); }
    }

    /// <summary>
    /// Returns the active GMA Android SDK architecture.
    /// This property is decoupled from the stored value to allow easily switching the default
    /// to Next-Gen in the next phase of migration for users who haven't overridden the default.
    /// </summary>
    public GmaAndroidSdk EffectiveGmaAndroidSdk
    {
      get
      {
        if (overrideDefaultGmaAndroidSdk)
        {
          return (GmaAndroidSdk)selectedGmaAndroidSdk;
        }
        return GmaAndroidSdk.Standard;
      }
    }
  }
}
