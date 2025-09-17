using EntityFX.SetTime.Config;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EntityFX.SetTime.Adapters
{
    internal class LinuxTimeAdapter : ISystemTimeAdapter
    {
        private readonly ILogger logger;
        private SetTimeOption setTimeOption;

        public LinuxTimeAdapter(ILogger logger, SetTimeOption setTimeOption)
        {
            this.logger = logger;
            this.setTimeOption = setTimeOption;
        }

        private class LibcSettimeOfDay
        {
            private readonly ILogger logger;

            [StructLayout(LayoutKind.Sequential)]
            public struct Timeval
            {
                public long tv_sec;     // seconds
                public long tv_usec;    // microseconds
            }

            // Timezone structure (equivalent to struct timezone in C)
            [StructLayout(LayoutKind.Sequential)]
            public struct Timezone
            {
                public int tz_minuteswest; // minutes west of Greenwich
                public int tz_dsttime;     // type of DST correction
            }

            // Import settimeofday from libc
            [DllImport("libc", SetLastError = true)]
            private static extern int settimeofday(ref Timeval tv, ref Timezone tz);

            public LibcSettimeOfDay(ILogger logger)
            {
                this.logger = logger;
            }

            /// <summary>
            /// Sets the system time with microsecond precision
            /// </summary>
            /// <param name="unixTimestamp">Seconds since Unix epoch</param>
            /// <param name="microseconds">Microseconds component</param>
            /// <returns>True if successful, false otherwise</returns>
            private static bool SetTimeOfDay(long unixTimestamp, long microseconds)
            {
                var tv = new Timeval
                {
                    tv_sec = unixTimestamp,
                    tv_usec = microseconds
                };

                var tz = new Timezone(); // Usually set to null in modern implementations

                int result = settimeofday(ref tv, ref tz);

                if (result == -1)
                {
                    int errorCode = Marshal.GetLastWin32Error();
                    throw new System.ComponentModel.Win32Exception(errorCode,
                        $"settimeofday failed with error code: {errorCode}");
                }

                return result == 0;
            }

            /// <summary>
            /// Sets the system time using DateTime object
            /// </summary>
            /// <param name="dateTime">DateTime to set</param>
            /// <returns>True if successful, false otherwise</returns>
            public bool SetSystemTime(DateTime dateTime)
            {
                // Convert DateTime to Unix timestamp
                DateTime unixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                TimeSpan timeSpan = dateTime.ToUniversalTime() - unixEpoch;
                long seconds = (long)timeSpan.TotalSeconds;
                long microseconds = (long)((timeSpan.TotalSeconds - seconds) * 1000000);

                try
                {
                    return SetTimeOfDay(seconds, microseconds);
                }
                catch (Exception ex)
                {
                    logger.LogError($"Error using settimeofday syscall: {ex.Message}");
                    return false;
                }

            }
        }

        private class TimeDateCtl
        {
            private readonly ILogger logger;

            public TimeDateCtl(ILogger logger)
            {
                this.logger = logger;
            }

            /// <summary>
            /// Sets system time using 'timedatectl' command (systemd systems)
            /// </summary>
            public bool SetSystemTime(DateTime dateTime)
            {
                try
                {
                    string dateString = dateTime.ToString("yyyy-MM-dd HH:mm:ss");

                    using (var process = new Process())
                    {
                        process.StartInfo = new ProcessStartInfo
                        {
                            FileName = "timedatectl",
                            Arguments = $"set-time \"{dateString}\"",
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true
                        };

                        process.Start();
                        process.WaitForExit();

                        return process.ExitCode == 0;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError($"Error using timedatectl command: {ex.Message}");
                    return false;
                }
            }
        }

        private class LibcClockSetTime
        {
            // Clock IDs
            public const int CLOCK_REALTIME = 0;
            public const int CLOCK_MONOTONIC = 1;
            private readonly ILogger logger;

            // Timespec structure
            [StructLayout(LayoutKind.Sequential)]
            public struct Timespec
            {
                public long tv_sec;  // seconds
                public long tv_nsec; // nanoseconds
            }


            // Import clock_settime from libc
            [DllImport("libc", SetLastError = true)]
            private static extern int clock_settime(int clk_id, ref Timespec tp);

            public LibcClockSetTime(ILogger logger)
            {
                this.logger = logger;
            }

            public bool SetSystemTime(DateTime dateTime)
            {
                try
                {
                    return SetSystemTimeWithClockSetTime(dateTime);
                }
                catch (Exception ex)
                {
                    logger.LogError($"Error using clock_settime syscall: {ex.Message}");
                    return false;
                }

            }

            /// <summary>
            /// Sets system time using clock_settime (POSIX standard)
            /// </summary>
            private static bool SetSystemTimeWithClockSetTime(DateTime dateTime)
            {
                var ts = DateTimeToTimespec(dateTime);
                int result = clock_settime(CLOCK_REALTIME, ref ts);

                if (result == -1)
                {
                    int errorCode = Marshal.GetLastWin32Error();
                    throw new System.ComponentModel.Win32Exception(errorCode,
                        $"clock_settime failed with error code: {errorCode}");
                }

                return result == 0;
            }

            private static Timespec DateTimeToTimespec(DateTime dateTime)
            {
                DateTime unixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                TimeSpan timeSpan = dateTime.ToUniversalTime() - unixEpoch;

                return new Timespec
                {
                    tv_sec = (long)timeSpan.TotalSeconds,
                    tv_nsec = (long)((timeSpan.TotalSeconds - (long)timeSpan.TotalSeconds) * 1000000000)
                };
            }
        }

        private class ShellSetTime
        {
            private readonly ILogger logger;

            public ShellSetTime(ILogger logger)
            {
                this.logger = logger;
            }

            public bool SetShellDate(SetTimeOption timeSyncConfig, DateTime systemDateTime)
            {
                try
                {
                    var setDateCommand = string.Format(timeSyncConfig.ChangeDateCommand,
                        systemDateTime.ToString(timeSyncConfig.CommandDateFormat));
                    RunCommand(timeSyncConfig.ShellPath, setDateCommand);

                    if (!string.IsNullOrEmpty(timeSyncConfig.ChangeTimeCommand))
                    {
                        var setTimeCommand = string.Format(timeSyncConfig.ChangeTimeCommand,
                            systemDateTime.ToString(timeSyncConfig.CommandTimeFormat));
                        RunCommand(timeSyncConfig.ShellPath, setTimeCommand);
                    }

                    return true;
                }
                catch (Exception e)
                {
                    logger.LogError(e, "Failed to install time on home Unix OS.");
                    return false;
                }
            }

            public bool SetDateProcess(DateTime systemDateTime)
            {
                try
                {
                    RunCommand("date", new string[] { "--set", $"{systemDateTime:O}" });

                    return true;
                }
                catch (Exception e)
                {
                    logger.LogError(e, "Failed to install time on home Unix OS.");
                    return false;
                }
            }

            private static void RunCommand(string shell, string command)
            {
                var psi = new ProcessStartInfo
                {
                    FileName = shell,
                    Arguments = command,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process == null)
                    throw new ArgumentNullException(nameof(process));
                process.WaitForExit();
            }

            private static void RunCommand(string shell, string[] arguments)
            {
                var psi = new ProcessStartInfo
                {
                    FileName = shell,
                    Arguments = string.Join(" ", arguments),
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process == null)
                    throw new ArgumentNullException(nameof(process));
                process.WaitForExit();
            }
        }

        public bool SetSystemTime(DateTime systemDateTime)
        {
            logger.LogInformation($"{nameof(LinuxTimeAdapter)}: Set time using {setTimeOption.LinuxSetTimeMethod}");

            switch (setTimeOption.LinuxSetTimeMethod
)
            {
                case LinuxSetTimeMethod.SetTimeOfDay:
                    return new LibcSettimeOfDay(logger).SetSystemTime(systemDateTime);
                case LinuxSetTimeMethod.TimeDateCtl:
                    return new TimeDateCtl(logger).SetSystemTime(systemDateTime);
                case LinuxSetTimeMethod.ClockSetTime:
                    return new LibcClockSetTime(logger).SetSystemTime(systemDateTime);
                case LinuxSetTimeMethod.Date:
                    return new ShellSetTime(logger).SetDateProcess(systemDateTime);
                case LinuxSetTimeMethod.Shell:
                    return new ShellSetTime(logger).SetShellDate(setTimeOption, systemDateTime);
            }

            return false;
        }
    }
}