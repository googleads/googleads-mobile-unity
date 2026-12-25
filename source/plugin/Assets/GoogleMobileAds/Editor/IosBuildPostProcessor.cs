// Copyright (C) 2026 Google LLC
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

#if UNITY_IPHONE || UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace GoogleMobileAds.Editor {
  /// <summary>
  /// iOS post-process build script that adds the -ObjC linker flag to UnityFramework so
  /// Objective-C categories in static libraries (such as Swift Package Manager dependencies)
  /// are linked.
  /// </summary>
  public static class IosBuildPostProcessor {
    [PostProcessBuild]
    public static void OnPostProcessBuild(BuildTarget buildTarget, string path) {
      if (buildTarget != BuildTarget.iOS) {
        return;
      }

      string projectPath = PBXProject.GetPBXProjectPath(path);
      if (!File.Exists(projectPath)) {
        return;
      }

      PBXProject project = new PBXProject();
      project.ReadFromFile(projectPath);
      string unityFrameworkTargetGuid = project.GetUnityFrameworkTargetGuid();
      if (!string.IsNullOrEmpty(unityFrameworkTargetGuid)) {
        project.AddBuildProperty(unityFrameworkTargetGuid, "OTHER_LDFLAGS", "-ObjC");
        project.WriteToFile(projectPath);
      }
    }
  }
}
#endif
