using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CapitalBuilder.Editor
{
    public static class BuildWindowsDemo
    {
        [MenuItem("Capital Builder/Собрать Windows x64 Demo")]
        public static void Build()
        {
            string directory=Environment.GetEnvironmentVariable("CAPITAL_DEMO_OUTPUT");
            if(string.IsNullOrEmpty(directory))directory=Path.GetFullPath("Builds/Capital Builder v0.1 Demo");
            Directory.CreateDirectory(directory);
            var group=BuildTargetGroup.Standalone;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CapitalUI/CapitalBuilderIcon.png");
            if(!icon)throw new BuildFailedException("Не найдена иконка приложения.");
            var sizes=PlayerSettings.GetIconSizesForTargetGroup(group);
            var icons=new Texture2D[sizes.Length];
            for(int i=0;i<icons.Length;i++)icons[i]=icon;
            PlayerSettings.SetIconsForTargetGroup(group,icons);
            string company=PlayerSettings.companyName;
            try
            {
                // Standalone demo saves are independent from the author's Editor portfolios.
                PlayerSettings.companyName="Capital Builder Demo";
                EditorUserBuildSettings.development=false;
                EditorUserBuildSettings.connectProfiler=false;
                EditorUserBuildSettings.allowDebugging=false;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{"Assets/Scenes/SampleScene.unity"},
                    locationPathName=Path.Combine(directory,"Capital Builder.exe"),
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
                if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
                Debug.Log($"Capital Builder {PlayerSettings.bundleVersion}: {report.summary.platform}, {report.summary.options}, {report.summary.totalErrors} errors");
            }
            finally{PlayerSettings.companyName=company;}
        }
    }
}
