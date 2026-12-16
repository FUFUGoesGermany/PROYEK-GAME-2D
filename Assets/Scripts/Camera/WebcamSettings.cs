public static class WebcamSettings
{
    public static string DeviceName
    {
        get => SaveSystem.Data.webcamDevice;
        set
        {
            SaveSystem.Data.webcamDevice = value;
            SaveSystem.Save();
        }
    }
}