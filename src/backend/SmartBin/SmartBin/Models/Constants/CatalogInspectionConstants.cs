namespace SmartBin.Models.Constants
{
    public static class RoleNames
    {
        public const string Citizen = "USER_CITIZEN";
        public const string Collector = "OPS_COLLECTOR";
        public const string Admin = "SYS_ADMIN";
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
