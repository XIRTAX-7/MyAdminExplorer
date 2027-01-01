using MyAdminExplorer.Models;

namespace SentinelPath.Core;

public sealed record Account(string Login, bool IsAdmin, DateTime From, DateTime To,
    int FromTime, int ToTime, int Parity, string[] Forbidden)
{
    internal static Account FromUser(User user) =>
        new(user.Login, user.Role == 1, user.From, user.To, user.FromTime, user.ToTime,
            user.EveryDay ? 0 : user.Even ? 2 : 1, user.ForbiddenList.ToArray());

    internal User ToUser(string hash)
    {
        if (string.IsNullOrWhiteSpace(Login) || Login.Trim() != Login ||
            Login.Contains('|') || Login.Any(char.IsControl) || Login.StartsWith('#'))
            throw new ArgumentException("Укажите логин без крайних пробелов, начального # и символа |.");

        if (FromTime is < 0 or > 23 || ToTime is < 1 or > 24 || Parity is < 0 or > 2 ||
            To.Date == DateTime.MaxValue.Date && ToTime == 24 ||
            From.Date.AddHours(FromTime) >= To.Date.AddHours(ToTime))
            throw new ArgumentException("Проверьте период доступа и часы начала и окончания.");

        return new User
        {
            Login = Login, Password = hash, Role = (byte)(IsAdmin ? 1 : 0),
            From = From.Date, To = To.Date, FromTime = FromTime, ToTime = ToTime,
            Even = Parity == 2, EveryDay = Parity == 0,
            ForbiddenList = Forbidden.Select(DirectoryBrowser.NormalizeRule).Distinct().ToList()
        };
    }
}
