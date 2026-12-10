using UnityEngine;

public static class WebcamSettings
{
    private const string Key = "FlapFufu_WebcamDeviceName";

    public static string DeviceName
    {
        get => PlayerPrefs.GetString(Key, "");
        set
        {
            PlayerPrefs.SetString(Key, value);
            PlayerPrefs.Save();
        }
    }
}