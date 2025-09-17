using EntityFX.SetTime.Adapters;
using EntityFX.SetTime.Config;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace EntityFX.SetTime
{
    public class SetTimeService : ISetTimeService
    {
        private readonly ILogger<SetTimeService> logger;
        private readonly SetTimeOption setTimeOption;

        public SetTimeService(ILogger<SetTimeService> logger, SetTimeOption setTimeOption)
        {
            this.logger = logger;
            this.setTimeOption = setTimeOption;
        }

        public bool InstallSystemTime(DateTime dateTime)
        {
            try
            {
                var systemTimeAdapter = GetSystemTimeAdapter();
                logger.LogInformation("Adapter: {0}", systemTimeAdapter.GetType().Name);
                var datetimeNow = DateTime.Now;

                var diff = (dateTime - datetimeNow).Duration();
                logger.LogInformation("Time difference dateTime - dateTimeNow - diff: {0} - {1} - {2}", dateTime, datetimeNow, diff);


                return systemTimeAdapter.SetSystemTime(dateTime);
            }
            catch (Exception ex)
            {
                logger.LogError("Failed to install time because of: {0}", ex.Message);
                return false;
            }
        }

        public bool InstallSystemTime(DateTimeOffset dateTime)
        {
            return InstallSystemTime(dateTime.DateTime);
        }

        protected virtual ISystemTimeAdapter GetSystemTimeAdapter()
        {
            if (
                setTimeOption.OverridePlatform == Platform.Default && RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
                setTimeOption.OverridePlatform == Platform.Windows
            )
            {
                return new WindowsTimeAdapter(logger);
            }

            return new LinuxTimeAdapter(logger, setTimeOption);
        }
    }
}