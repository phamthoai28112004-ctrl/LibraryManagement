namespace Library.Application.Common;

public static class Roles
{
    public const string Admin = "Admin";
    public const string ThuThu = "ThuThu";
    public const string BanDoc = "BanDoc";

    public static readonly IReadOnlyList<string> All = [Admin, ThuThu, BanDoc];
}
