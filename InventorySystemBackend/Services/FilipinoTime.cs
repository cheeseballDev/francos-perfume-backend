namespace InventorySystemBackend.Services
{
    public class FilipinoTime
    {
        private static readonly TimeSpan Offset = TimeSpan.FromHours(8);
        public static DateTime StartOfDayUtc(DateTime phDate) => DateTime.SpecifyKind(phDate.Date - Offset, DateTimeKind.Utc);
        public static DateTime EndOfDayUtc(DateTime phDate) => DateTime.SpecifyKind(phDate.Date.AddDays(1).AddTicks(-1) - Offset, DateTimeKind.Utc);
        public static DateTime NowPh => DateTime.UtcNow + Offset;
        public static DateTime TodayStartUtc => StartOfDayUtc(NowPh);
        public static DateTime ToPh(DateTime utc) => (utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc) + Offset;
        public static DateTime PhDayToUtc(DateTime instant) => StartOfDayUtc(ToPh(instant));
        public static DateTime PhLocalToUtc(DateTime phLocal) => DateTime.SpecifyKind(phLocal - Offset, DateTimeKind.Utc);
    }
}
