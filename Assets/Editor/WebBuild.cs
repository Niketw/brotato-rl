using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Web version that is hosted on GitHub Pages.
//
// From the Editor: Build > Web (GitHub Pages)
// From the command line, with the project closed in the Editor:
//   Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebBuild.Build -logFile build.log
public static class WebBuild
{
    const string OutputPath = "Build/Web"; // ignored by git

    // ML-Agents 3.0.0 bug: the TensorProxy finalizer reads tensors that were never allocated.
    // Desktop players swallow the exception, but the Web player logs it as a console error.
    // The null check is added only while building; the package file is restored afterwards.
    // Unity warns about an altered package during the build, which is expected.
    const string TensorProxyPath = "Packages/com.unity.ml-agents/Runtime/Inference/TensorProxy.cs";
    const string UncheckedLine = "if (data.dataOnBackend.backendType != BackendType.CPU)";
    const string CheckedLine = "if (data?.dataOnBackend != null && data.dataOnBackend.backendType != BackendType.CPU)";

    [MenuItem("Build/Web (GitHub Pages)")]
    public static void Build()
    {
        // GitHub Pages can't send a Content-Encoding header for pre-compressed files,
        // so the page has to be able to decompress them itself.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.template = "PROJECT:BrotatoRL";
        PlayerSettings.runInBackground = true; // keep playing when the page loses focus

        var packageFile = FileUtil.GetPhysicalPath(TensorProxyPath);
        var original = File.ReadAllText(packageFile);
        if (!original.Contains(UncheckedLine))
            Debug.LogWarning("TensorProxy.cs has changed; check whether the finalizer workaround is still needed.");

        BuildReport report;
        try
        {
            File.WriteAllText(packageFile, original.Replace(UncheckedLine, CheckedLine));
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
        }
        finally
        {
            File.WriteAllText(packageFile, original);
        }

        var summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Web build failed with {summary.totalErrors} error(s).");
        Debug.Log($"Web build written to {OutputPath} ({summary.totalSize / 1048576f:F1} MB, {summary.totalTime.TotalMinutes:F1} min)");
    }
}
