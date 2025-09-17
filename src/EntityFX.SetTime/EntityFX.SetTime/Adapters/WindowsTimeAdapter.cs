using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace EntityFX.SetTime.Adapters
{
    internal class WindowsTimeAdapter : ISystemTimeAdapter
    {
        private readonly ILogger logger;

        public WindowsTimeAdapter(ILogger logger)
        {
            this.logger = logger;
        }

        public bool SetSystemTime(DateTime dt)
        {
            try
            {
                SYSTEMTIME st = new SYSTEMTIME
                {
                    wYear = Convert.ToInt16(dt.Year),
                    wMonth = Convert.ToInt16(dt.Month),
                    wDay = Convert.ToInt16(dt.Day),
                    wHour = Convert.ToInt16(dt.Hour),
                    wMinute = Convert.ToInt16(dt.Minute),
                    wSecond = Convert.ToInt16(dt.Second),
                    wMilliseconds = Convert.ToInt16(dt.Millisecond)
                };
                SetSystemTime(ref st);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to install time on home OS Windows.");
                return false;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetSystemTime(ref SYSTEMTIME st);


        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEMTIME
        {
            public short wYear;
            public short wMonth;
            public short wDayOfWeek;
            public short wDay;
            public short wHour;
            public short wMinute;
            public short wSecond;
            public short wMilliseconds;
        }
    }
}