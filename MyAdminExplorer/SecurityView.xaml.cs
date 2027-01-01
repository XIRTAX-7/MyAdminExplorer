using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SentinelPath.Core;

namespace SentinelPath.Wpf;

public partial class SecurityView : UserControl
{
    private DesktopSession? _session;
    internal event Action<string, bool>? Notice;
    internal event Action? Restored;

    public SecurityView()
    {
        InitializeComponent();
        BackupHint.Text = SecurityPresentation.BackupHint;
        RestoreHint.Text = SecurityPresentation.RestoreHint;
    }

    internal void Clear()
    {
        _session = null;
        Secret.Clear();
        SelectedName.Text = "";
        Copies.ItemsSource = Events.ItemsSource = null;
        Overview.Visibility = Visibility.Visible;
        Confirmation.Visibility = Visibility.Collapsed;
    }

    internal void Open(DesktopSession session)
    {
        _session = session;
        Reload();
    }

    internal void Fill(IReadOnlyList<string> backups, IReadOnlyList<AuditEntry> audit)
    {
        Copies.ItemsSource = backups;
        Copies.SelectedIndex = backups.Count > 0 ? 0 : -1;
        Selector.Visibility = backups.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyBackups.Visibility = backups.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyAudit.Visibility = audit.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Events.ItemsSource = audit.Select(row => new
        {
            Time = SecurityPresentation.LocalTime(row), row.Actor, row.Action, Target = SecurityPresentation.Target(row)
        }).ToArray();
    }

    private void Reload(bool create = false)
    {
        if (_session == null) return;
        try
        {
            if (create) _session.CreateBackup();
            Fill(_session.Backups(), _session.Audit());
            Notice?.Invoke(create ? "Зашифрованная копия создана." : "", false);
        }
        catch (Exception error)
        {
            Fill([], []);
            Notice?.Invoke(error.Message, true);
        }
    }

    private void Refresh(object sender, RoutedEventArgs e) => Reload();
    private void CreateBackup(object sender, RoutedEventArgs e) => Reload(true);

    private void ConfirmRestore(object sender, RoutedEventArgs e)
    {
        if (Copies.SelectedItem is not string name) return;
        Notice?.Invoke("", false);
        SelectedName.Text = name;
        Overview.Visibility = Visibility.Collapsed;
        Confirmation.Visibility = Visibility.Visible;
        Secret.Focus();
    }

    private void Cancel(object sender, RoutedEventArgs e)
    {
        Secret.Clear();
        Notice?.Invoke("", false);
        Confirmation.Visibility = Visibility.Collapsed;
        Overview.Visibility = Visibility.Visible;
    }

    private void Restore(object sender, RoutedEventArgs e)
    {
        if (_session == null) return;
        try
        {
            _session.RestoreBackup(SelectedName.Text, Secret.Password);
            Restored?.Invoke();
            Notice?.Invoke("Профиль восстановлен. Войдите заново.", false);
        }
        catch (Exception error)
        {
            Notice?.Invoke(error.Message, true);
        }
        finally
        {
            Secret.Clear();
        }
    }
}
