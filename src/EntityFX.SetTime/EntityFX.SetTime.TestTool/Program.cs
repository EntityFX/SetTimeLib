using EntityFX.SetTime;
using EntityFX.SetTime.Config;
using System.Runtime.InteropServices;

var name = typeof(Program).Assembly.GetName().Name;

Console.WriteLine($"""
Usage:
    {name} ["NEW_DATE"] [Platform:Windows|Linux|OSX [Method]]

    Platform=LINUX:
        Method=SetTimeOfDay|ClockSetTime|TimeDateCtl|Date|Shell

    Platform=WINDOWS:


    Example:
        Set specified time:
            {name} "2025-09-08T11:45"

        Set specified time using Windows platform adapter:
            {name} "2025-09-08T11:45" WINDOWS

        Set specified time using Linux platform adapter and libc method:
            {name} "2025-09-08T11:45" LINUX SetTimeOfDay


""");


var setTimeOption = new SetTimeOption();

var dateTimeToSet = DateTime.Now;
var overridePlatform = Platform.Default;
var method = LinuxSetTimeMethod.Date;

if (args.Length > 0)
{
    DateTime.TryParse(args[0], out dateTimeToSet);
    dateTimeToSet = dateTimeToSet.ToUniversalTime();
}

if (args.Length > 1)
{
    overridePlatform = Enum.Parse<Platform>(args[1]);
}

if (overridePlatform == Platform.Linux && args.Length > 2)
{
    method = Enum.Parse<LinuxSetTimeMethod>(args[2]);
}

setTimeOption.LinuxSetTimeMethod = method;

var timeReceiverService = new SetTimeService(null, setTimeOption);

Console.WriteLine($"Current OS: {RuntimeInformation.OSDescription}");
Console.WriteLine($"Current system time: {DateTime.Now:O}");
Console.WriteLine($"Will set time: {dateTimeToSet.ToLocalTime():O}");

Console.WriteLine($"Set time ...");
var result = timeReceiverService.InstallSystemTime(dateTimeToSet);
Console.WriteLine($"Set time result: {result}");
Console.WriteLine($"Current system time: {DateTime.Now:O}");