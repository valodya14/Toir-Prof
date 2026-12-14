using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DesktopApp.ViewModels;

namespace DesktopApp.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _idleTimer;

    public MainWindow()
    {
        InitializeComponent();

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _idleTimer.Tick += (_, _) =>
        {
            _idleTimer.Stop();
            if (DataContext is MainViewModel vm && vm.IsAuthenticated)
                vm.IsScreenLocked = true;
        };

        AddHandler(PointerMovedEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);

        _idleTimer.Start();
    }

    private void ResetIdleTimer()
    {
        if (DataContext is MainViewModel vm && vm.IsAuthenticated && !vm.IsScreenLocked)
        {
            _idleTimer.Stop();
            _idleTimer.Start();
        }
    }
}