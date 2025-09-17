namespace EntityFX.SetTime.Config
{
    public class SetTimeOption
    {
        public string ShellPath { get; set; } = "/bin/bash";
        public string ChangeDateCommand { get; set; } = "date --set {0}";

        public string ChangeTimeCommand { get; set; } = "date --set {0}";
        public string CommandDateFormat { get; set; } = "yyyy-MM-dd";
        public string CommandTimeFormat { get; set; } = "HH:mm:ss";

        public LinuxSetTimeMethod LinuxSetTimeMethod { get; set; } = LinuxSetTimeMethod.SetTimeOfDay;

        public Platform OverridePlatform { get; set; } = Platform.Default;
    }
}