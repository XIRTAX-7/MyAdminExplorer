using MyAdminExplorer.Models;

namespace MyAdminExplorer.Services;

public class AccessPolicyService
{
    public AccessResult Evaluate(User user, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.Role == 1)
        {
            return AccessResult.Allowed;
        }

        if (!user.EveryDay && user.Even != (now.Day % 2 == 0))
        {
            return user.Even ? AccessResult.DeniedOddDay : AccessResult.DeniedEvenDay;
        }

        // В старом формате границы задают единый интервал, включая последний часовой рубеж.
        if (now - user.From.Date < TimeSpan.FromHours(user.FromTime))
        {
            return AccessResult.DeniedNotYetActive;
        }

        return now - user.To.Date > TimeSpan.FromHours(user.ToTime)
            ? AccessResult.DeniedExpired
            : AccessResult.Allowed;
    }

    public string GetDeniedMessage(User user, AccessResult result) => result switch
    {
        AccessResult.DeniedOddDay => "Вход разрешён только по чётным числам.",
        AccessResult.DeniedEvenDay => "Вход разрешён только по нечётным числам.",
        AccessResult.DeniedExpired or AccessResult.DeniedNotYetActive =>
            $"Вход разрешён с {user.From:dd.MM.yyyy} {user.FromTime:00}:00 по {user.To:dd.MM.yyyy} {user.ToTime:00}:00.",
        _ => "Доступ запрещён."
    };
}
