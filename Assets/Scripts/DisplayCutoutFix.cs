using UnityEngine;

// Mod: draw the game under the camera notch / punch-hole on Android 9+ so
// modern phones don't get a black bar on one side in landscape.
public static class DisplayCutoutFix
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Apply()
	{
#if UNITY_ANDROID && !UNITY_EDITOR
		try
		{
			using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
			{
				if (version.GetStatic<int>("SDK_INT") < 28)
				{
					return;
				}
			}
			AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
			AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
			activity.Call("runOnUiThread", new AndroidJavaRunnable(delegate
			{
				AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
				AndroidJavaObject attrs = window.Call<AndroidJavaObject>("getAttributes");
				// LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES = 1
				attrs.Set<int>("layoutInDisplayCutoutMode", 1);
				window.Call("setAttributes", attrs);
			}));
		}
		catch (System.Exception e)
		{
			Debug.LogWarning("DisplayCutoutFix: " + e.Message);
		}
#endif
	}
}
