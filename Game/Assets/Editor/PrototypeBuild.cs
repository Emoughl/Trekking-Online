using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.OSXStandalone;

namespace TrekkingOnline.Prototype
{
    public static class PrototypeBuild
    {
        [MenuItem("Trekking Online/Build Movement Prototype (macOS Intel)")]
        public static void BuildMacIntel()
        {
            const string output = "Builds/macOS/MovementPrototypeIntel.app";
            const string scene = "Assets/Scenes/MovementPrototype.unity";
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            OSArchitecture previousArchitecture = UserBuildSettings.architecture;
            try
            {
                UserBuildSettings.architecture = OSArchitecture.x64;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { scene },
                    locationPathName = output,
                    target = BuildTarget.StandaloneOSX
                });

                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"macOS Intel build ended with {report.summary.result}.");
                }
            }
            finally
            {
                UserBuildSettings.architecture = previousArchitecture;
            }
        }
    }
}
