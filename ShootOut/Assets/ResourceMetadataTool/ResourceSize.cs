using System;
using System.Globalization;

namespace ResourceMetadataTool
{
    public static class ResourceSize
    {
        public const string MB = "MB";
        public const string GB = "GB";

        public static string DisplayUnit(string unit)
        {
            return unit == GB ? GB : MB;
        }

        public static decimal DisplayValue(long bytes, string unit)
        {
            long bytesPerUnit;
            switch (unit)
            {
                case MB:
                    bytesPerUnit = 1_000_000L;
                    break;
                case GB:
                    bytesPerUnit = 1_000_000_000L;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(unit));
            }
            return decimal.Round((decimal)bytes / bytesPerUnit, 2, MidpointRounding.AwayFromZero);
        }

        public static string FormatDisplay(long bytes, string unit)
        {
            return DisplayValue(bytes, unit).ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
