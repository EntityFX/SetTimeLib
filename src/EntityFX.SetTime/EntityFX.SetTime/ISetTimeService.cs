namespace EntityFX.SetTime
{
    public interface ISetTimeService
    {
        bool InstallSystemTime(DateTime dateTime);

        bool InstallSystemTime(DateTimeOffset dateTime);
    }
}