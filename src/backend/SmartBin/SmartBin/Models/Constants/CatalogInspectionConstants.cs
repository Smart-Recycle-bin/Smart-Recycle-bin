namespace SmartBin.Models.Constants
{
    public static class RoleNames
    {
        public const string Citizen = "USER_CITIZEN";
        public const string Collector = "OPS_COLLECTOR";
        public const string Admin = "SYS_ADMIN";
    }

    public static class AccountStatuses
    {
        public const string Active = "active";
        public const string Suspended = "suspended";
        public const string Banned = "banned";
        public const string Inactive = "inactive";

        public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Active,
            Suspended,
            Banned,
            Inactive
        };
    }

    public static class VoucherCodeTypes
    {
        public const string Code = "code";
        public const string Qr = "qr";
        public const string Barcode = "barcode";

        public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Code,
            Qr,
            Barcode
        };
    }

    public static class VoucherStatus
    {
        public const string Unused = "unused";
        public const string Used = "used";
        public const string Expired = "expired";

        public static readonly string[] All = { Unused, Used, Expired };
    }

    public static class CatalogSettings
    {
        public const int PointsPerEgp = 100;
        public const int RetrainingThreshold = 1500;
        public const string QrBaseUrl = "https://cdn.ecobin.app/vouchers";
    }
}
