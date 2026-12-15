using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DesktopApp.ViewModels;

namespace DesktopApp.Views;

/// <summary>
/// Главное окно приложения (АРМ Мастера) с механизмом автоматической блокировки экрана при бездействии пользователя.
/// </summary>
public partial class MainWindow : Window
{
    // Таймер отслеживания неактивности пользователя
    private readonly DispatcherTimer _idleTimer;

    public MainWindow()
    {
        InitializeComponent();

        // Настройка таймера блокировки экрана (срабатывает через 15 секунд бездействия)
        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _idleTimer.Tick += (_, _) =>
        {
            _idleTimer.Stop();
            if (DataContext is MainViewModel vm && vm.IsAuthenticated)
                vm.IsScreenLocked = true;
        };

        // Перехват событий движения мыши, кликов и нажатий клавиш на уровне туннелирования для сброса таймера
        AddHandler(PointerMovedEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, _) => ResetIdleTimer(), RoutingStrategies.Tunnel);

        _idleTimer.Start();
    }

    /// <summary>
    /// Перезапускает таймер бездействия при любой активности пользователя, если сессия активна и экран не заблокирован.
    /// </summary>
    private void ResetIdleTimer()
    {
        if (DataContext is MainViewModel vm && vm.IsAuthenticated && !vm.IsScreenLocked)
        {
            _idleTimer.Stop();
            _idleTimer.Start();
        }
    }
}
