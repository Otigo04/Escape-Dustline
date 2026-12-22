public static class RunNightShowcase
{
    public static string Main()
    {
        Dustline.EditorTools.Shorts.ShortsRecorder.NightShowcase(20.5f, 12f);
        return Dustline.EditorTools.Shorts.ShortsRecorder.IsRecording ? "recording" : "not recording";
    }
}
