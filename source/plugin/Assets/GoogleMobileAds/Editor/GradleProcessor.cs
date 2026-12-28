using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using UnityEditor.Android;

namespace GoogleMobileAds.Editor {
  public class GradleProcessor : IPostGenerateGradleAndroidProject {
    public int callbackOrder {
      get { return 0; }
    }

    private const string ApplyFrom = "apply from: ";
    private const string GmaPluginPath = "GoogleMobileAdsPlugin.androidlib/";
    private const string LauncherPath = "../unityLibrary/" + GmaPluginPath;

    private const string PackagingOptionsGradle = "packaging_options.gradle";
    private const string NextGenExclusionsGradle = "next_gen_exclusions.gradle";
    // Excludes the Next Gen GMA SDK (ads-mobile-sdk) so that it is not bundled alongside the
    // Legacy GMA SDK (play-services-ads). Applied when the Standard (Legacy) SDK is selected.
    private const string LegacyGmaExclusionsGradle = "legacy_gma_exclusions.gradle";
    private const string NextGenResolutionStrategyGradle = "next_gen_resolution_strategy.gradle";
    private const string GmaValidateDependenciesGradle = "validate_dependencies.gradle";

    private const string GmaPackagingOptionsLauncher =
        ApplyFrom + "'" + LauncherPath + PackagingOptionsGradle + "'";
    private const string GmaPackagingOptions =
        ApplyFrom + "'" + GmaPluginPath + PackagingOptionsGradle + "'";
    private const string GmaNextGenExclusions =
        ApplyFrom + "'" + GmaPluginPath + NextGenExclusionsGradle + "'";
    private const string GmaLegacyGmaExclusions =
        ApplyFrom + "'" + GmaPluginPath + LegacyGmaExclusionsGradle + "'";
    private const string GmaNextGenResolutionStrategy =
        ApplyFrom + "'" + GmaPluginPath + NextGenResolutionStrategyGradle + "'";
    private const string GmaNextGenResolutionStrategyLauncher =
        ApplyFrom + "'" + LauncherPath + NextGenResolutionStrategyGradle + "'";

    // The newer versions of webkit (1.15.0+) require AGP 8.1.0+. Thus we are downgrading the
    // webkit and error_prone_annotations dependencies in Apps using older AGP versions.
    private static readonly Version gmaAgpDowngradeVersion = new Version("8.1.0");

    private static readonly XNamespace AndroidNamespace =
        "http://schemas.android.com/apk/res/android";
    private const string UnityPlayerActivityName = "com.unity3d.player.UnityPlayerActivity";
    private const string UnityPlayerGameActivityName =
        "com.unity3d.player.UnityPlayerGameActivity";
    private const string UnityActivityMetaDataName = "unityplayer.UnityActivity";

    public void OnPostGenerateGradleAndroidProject(string path) {
      var settings = GoogleMobileAdsSettings.LoadInstance();
      ProcessGradleProject(path, settings.EnableKotlinXCoroutinesPackagingOption,
                           settings.EffectiveGmaAndroidSdk,
                           GoogleMobileAds.Editor.Utils.AndroidGradlePluginVersion,
                           settings.EnableAndroidHardwareAcceleration);
    }

    // Updates the unityLibrary and launcher build.gradle files in the exported Gradle project
    // at `path` to apply the GMA plugin's Gradle scripts that match the given settings, and
    // optionally enables android:hardwareAccelerated="true" on the Unity activity in the
    // generated AndroidManifest.xml files.
    //
    // The settings are passed in as parameters, rather than read from GoogleMobileAdsSettings,
    // so that this method can be unit tested without the Unity Editor (loading the settings
    // asset requires native Editor APIs such as AssetDatabase).
    internal void ProcessGradleProject(string path, bool enableKotlinXCoroutinesPackagingOption,
                                       GoogleMobileAdsSettings.GmaAndroidSdk gmaAndroidSdk,
                                       Version agpVersion,
                                       bool enableAndroidHardwareAcceleration = false) {
      var rootDirinfo = new DirectoryInfo(path);
      var rootPath = rootDirinfo.Parent.FullName;
      var gradleList = Directory.GetFiles(rootPath, "build.gradle", SearchOption.AllDirectories);

      var packagingOptionsLauncher = GmaPackagingOptionsLauncher;
      var packagingOptionsUnityLibrary = GmaPackagingOptions;
      var nextGenExclusionsUnityLibrary = GmaNextGenExclusions;
      var legacyGmaExclusionsUnityLibrary = GmaLegacyGmaExclusions;
      var nextGenResolutionStrategyLauncher = GmaNextGenResolutionStrategyLauncher;
      var nextGenResolutionStrategyUnityLibrary = GmaNextGenResolutionStrategy;

      // Windows path requires '\\'
#if UNITY_EDITOR_WIN
      packagingOptionsLauncher = packagingOptionsLauncher.Replace("/", "\\\\");
      packagingOptionsUnityLibrary = packagingOptionsUnityLibrary.Replace("/", "\\\\");
      nextGenExclusionsUnityLibrary = nextGenExclusionsUnityLibrary.Replace("/", "\\\\");
      legacyGmaExclusionsUnityLibrary = legacyGmaExclusionsUnityLibrary.Replace("/", "\\\\");
      nextGenResolutionStrategyLauncher = nextGenResolutionStrategyLauncher.Replace("/", "\\\\");
      nextGenResolutionStrategyUnityLibrary =
          nextGenResolutionStrategyUnityLibrary.Replace("/", "\\\\");
#endif

      foreach (var gradlepath in gradleList) {
        if (!gradlepath.Contains("unityLibrary/build.gradle") &&
            !gradlepath.Contains("launcher/build.gradle") &&
            !gradlepath.Contains("unityLibrary\\build.gradle") &&
            !gradlepath.Contains("launcher\\build.gradle")) {
          continue;
        }

        var isUnityLibrary = gradlepath.Contains("unityLibrary/build.gradle") ||
                             gradlepath.Contains("unityLibrary\\build.gradle");
        var contents = File.ReadAllText(gradlepath);
        bool modified = false;

        // 1. Clear any previously injected gradle script references (to start with a clean
        // slate).
        if (contents.Contains(PackagingOptionsGradle)) {
          contents = DeleteLineContainingSubstring(contents, PackagingOptionsGradle);
          modified = true;
        }

        if (contents.Contains(NextGenExclusionsGradle)) {
          contents = DeleteLineContainingSubstring(contents, NextGenExclusionsGradle);
          modified = true;
        }

        if (contents.Contains(LegacyGmaExclusionsGradle)) {
          contents = DeleteLineContainingSubstring(contents, LegacyGmaExclusionsGradle);
          modified = true;
        }

        if (contents.Contains(NextGenResolutionStrategyGradle)) {
          contents = DeleteLineContainingSubstring(contents, NextGenResolutionStrategyGradle);
          modified = true;
        }

        // 2. Remove validate_dependencies.gradle script reference if present. This gradle file
        // is no longer needed since the offending AndroidManifest.xml tags have been removed.
        // This check will also be removed in the next major plugin release (v12.0.0).
        if (contents.Contains(GmaValidateDependenciesGradle)) {
          contents = DeleteLineContainingSubstring(contents, GmaValidateDependenciesGradle);
          modified = true;
        }

        // 3. Apply packaging options if enabled.
        if (enableKotlinXCoroutinesPackagingOption) {
          if (isUnityLibrary) {
            contents += Environment.NewLine + packagingOptionsUnityLibrary;
          } else if (gradlepath.Contains("launcher/build.gradle") ||
                     gradlepath.Contains("launcher\\build.gradle")) {
            contents += Environment.NewLine + packagingOptionsLauncher;
          }
          modified = true;
        }

        // 4. Apply Next-Gen resolution strategy if target is NextGen SDK and AGP version is
        // less than 8.1.0.
        if (gmaAndroidSdk == GoogleMobileAdsSettings.GmaAndroidSdk.NextGen) {
          if (isUnityLibrary) {
            contents += Environment.NewLine + nextGenExclusionsUnityLibrary;
            modified = true;
          }

          if (agpVersion < gmaAgpDowngradeVersion) {
            if (isUnityLibrary) {
              contents += Environment.NewLine + nextGenResolutionStrategyUnityLibrary;
              modified = true;
            } else if (gradlepath.Contains("launcher/build.gradle") ||
                       gradlepath.Contains("launcher\\build.gradle")) {
              contents += Environment.NewLine + nextGenResolutionStrategyLauncher;
              modified = true;
            }
          }
        } else {
          // 5. Apply Legacy GMA exclusions to unityLibrary if target is the Standard (Legacy)
          // SDK, so that the Next Gen GMA SDK is not bundled alongside the Legacy GMA SDK. This
          // mirrors next_gen_exclusions.gradle, which excludes the Legacy GMA SDK for NextGen
          // targets.
          if (isUnityLibrary) {
            contents += Environment.NewLine + legacyGmaExclusionsUnityLibrary;
            modified = true;
          }
        }

        if (modified) {
          File.WriteAllText(gradlepath, contents);
        }
      }

      if (enableAndroidHardwareAcceleration) {
        EnableHardwareAccelerationInManifest(
            Path.Combine(path, "src", "main", "AndroidManifest.xml"));
        EnableHardwareAccelerationInManifest(
            Path.Combine(rootPath, "launcher", "src", "main", "AndroidManifest.xml"));
      }
    }

    private static void EnableHardwareAccelerationInManifest(string manifestPath) {
      if (!File.Exists(manifestPath)) {
        return;
      }

      XDocument manifest;
      var readerSettings = new XmlReaderSettings {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
      };
      using (var reader = XmlReader.Create(manifestPath, readerSettings)) {
        manifest = XDocument.Load(reader);
      }

      var application = manifest.Root?.Element("application");
      if (application == null) {
        return;
      }

      bool modified = false;
      foreach (var activity in application.Elements("activity")) {
        if (!IsUnityActivity(activity)) {
          continue;
        }
        var hwAccelAttr = activity.Attribute(AndroidNamespace + "hardwareAccelerated");
        if (hwAccelAttr == null ||
            !string.Equals(hwAccelAttr.Value, "true", StringComparison.OrdinalIgnoreCase)) {
          activity.SetAttributeValue(AndroidNamespace + "hardwareAccelerated", "true");
          modified = true;
        }
      }

      if (modified) {
        manifest.Save(manifestPath);
      }
    }

    private static bool IsUnityActivity(XElement activity) {
      var name = activity.Attribute(AndroidNamespace + "name")?.Value;
      if (name == UnityPlayerActivityName || name == UnityPlayerGameActivityName) {
        return true;
      }
      foreach (var metaData in activity.Elements("meta-data")) {
        var metaName = metaData.Attribute(AndroidNamespace + "name")?.Value;
        var metaValue = metaData.Attribute(AndroidNamespace + "value")?.Value;
        if (metaName == UnityActivityMetaDataName &&
            string.Equals(metaValue, "true", StringComparison.OrdinalIgnoreCase)) {
          return true;
        }
      }
      return false;
    }

    private string DeleteLineContainingSubstring(string file, string substring) {
      string escapedSubstring = System.Text.RegularExpressions.Regex.Escape(substring);
      string pattern = @"^.*" + escapedSubstring + @".*(?:\r\n|\r|\n|$)";
      return System.Text.RegularExpressions.Regex.Replace(
          file, pattern, "", System.Text.RegularExpressions.RegexOptions.Multiline);
    }
  }
}
