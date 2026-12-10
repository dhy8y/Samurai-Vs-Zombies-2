using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Build entry point used by .github/workflows/build-apk.yml
// Unity.exe -batchmode -quit -projectPath . -executeMethod CIBuild.BuildAndroid
public static class CIBuild
{
	public static void BuildAndroid()
	{
		string sdk = Environment.GetEnvironmentVariable("UNITY_ANDROID_SDK");
		string jdk = Environment.GetEnvironmentVariable("UNITY_JDK");
		if (!string.IsNullOrEmpty(sdk))
		{
			EditorPrefs.SetString("AndroidSdkRoot", sdk);
		}
		if (!string.IsNullOrEmpty(jdk))
		{
			EditorPrefs.SetString("JdkPath", jdk);
		}

		string keystore = Path.GetFullPath("PASSWORD IS decandrec.keystore");
		if (File.Exists(keystore))
		{
			PlayerSettings.Android.keystoreName = keystore;
			PlayerSettings.Android.keystorePass = Env("KEYSTORE_PASS", "decandrec");
			PlayerSettings.Android.keyaliasName = Env("KEY_ALIAS", "dar");
			PlayerSettings.Android.keyaliasPass = Env("KEY_ALIAS_PASS", "decandrec");
		}

		string buildSystem = Env("ANDROID_BUILD_SYSTEM", "internal");
		EditorUserBuildSettings.androidBuildSystem = buildSystem.Equals("gradle", StringComparison.OrdinalIgnoreCase)
			? AndroidBuildSystem.Gradle
			: AndroidBuildSystem.Internal;

		EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

		string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
		Directory.CreateDirectory("Build");
		string output = Path.Combine("Build", "SvZ2.apk");

		var options = new BuildPlayerOptions
		{
			scenes = scenes,
			locationPathName = output,
			target = BuildTarget.Android,
			targetGroup = BuildTargetGroup.Android,
			options = BuildOptions.None
		};

		var report = BuildPipeline.BuildPlayer(options);
		// In Unity 2017 BuildPlayer returns an error string (empty on success)
		if (!string.IsNullOrEmpty(report) || !File.Exists(output))
		{
			Debug.LogError("CIBuild: Android build FAILED: " + report);
			EditorApplication.Exit(1);
			return;
		}
		Debug.Log("CIBuild: Android build OK -> " + output);
		EditorApplication.Exit(0);
	}

	private static string Env(string name, string fallback)
	{
		string v = Environment.GetEnvironmentVariable(name);
		return string.IsNullOrEmpty(v) ? fallback : v;
	}
}
