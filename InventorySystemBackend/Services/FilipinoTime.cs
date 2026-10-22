namespace InventorySystemBackend.Services
{
    public class FilipinoTime
    {
        private static readonly TimeSpan Offset = TimeSpan.FromHours(8);

        public static DateTime StartOfDayUtc(DateTime phDate) =>
            DateTime.SpecifyKind(phDate.Date - Offset, DateTimeKind.Utc);

        public static DateTime EndOfDayUtc(DateTime phDate) =>
            DateTime.SpecifyKind(phDate.Date.AddDays(1).AddTicks(-1) - Offset, DateTimeKind.Utc);
    }
}
