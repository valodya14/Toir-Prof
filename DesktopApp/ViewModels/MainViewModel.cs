using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopApp.Services;

namespace DesktopApp.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ApiClient _api = new("http://localhost:5224");
    private readonly DispatcherTimer _autoRefreshTimer;

    // Авторизация, «Запомнить меня», показ пароля и блокировка экрана
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsNotAuthenticated))] private bool _isAuthenticated;
    public bool IsNotAuthenticated => !IsAuthenticated;
    [ObservableProperty] private bool _isScreenLocked;
    [ObservableProperty] private bool _isLoggingIn;
    [ObservableProperty] private bool _rememberMe = true;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(PasswordMaskChar))] private bool _showPassword;
    public char PasswordMaskChar => ShowPassword ? '\0' : '•';

    [ObservableProperty] private string _loginEmail = "ivanov@pmz.ru";
    [ObservableProperty] private string _loginPassword = "Password123!";
    [ObservableProperty] private string _unlockPassword = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _currentUserTitle = string.Empty;
    [ObservableProperty] private string _currentUserInitials = "ИП";
    [ObservableProperty] private bool _isOffline;
    [ObservableProperty] private bool _isBusy;

    // Toast-уведомления и модальное окно ошибок с кнопкой «Повторить»
    [ObservableProperty] private bool _isToastVisible;
    [ObservableProperty] private string _toastMessage = string.Empty;
    [ObservableProperty] private string _toastColor = "#16A34A";
    [ObservableProperty] private bool _isErrorModalOpen;
    [ObservableProperty] private string _errorModalText = string.Empty;

    // Навигация (7 разделов) и хлебные крошки
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(BreadcrumbText))] private int _selectedTabIndex;
    public string BreadcrumbText => SelectedTabIndex switch
    {
        0 => "ИС ТОиР-Проф  /  Главная (Дашборд)",
        1 => "ИС ТОиР-Проф  /  Оборудование",
        2 => "ИС ТОиР-Проф  /  Заявки на ремонт",
        3 => "ИС ТОиР-Проф  /  График планового ТО",
        4 => "ИС ТОиР-Проф  /  Склад материалов",
        5 => "ИС ТОиР-Проф  /  Ремонтные бригады",
        6 => "ИС ТОиР-Проф  /  Отчёты и аналитика",
        _ => "ИС ТОиР-Проф"
    };

    // Пользовательские настройки (сохраняются между сессиями)
    [ObservableProperty] private double _uiFontSize = 13;
    [ObservableProperty] private int _pageSize = 25;
    [ObservableProperty] private int _currentPage = 1;
    public List<int> PageSizes { get; } = new() { 25, 50, 100 };

    // Показатели KPI с индикацией тренда для Дашборда
    [ObservableProperty] private int _totalEquipment;
    [ObservableProperty] private int _inRepairEquipment;
    [ObservableProperty] private int _activeOrders;
    [ObservableProperty] private int _overdueOrders;
    [ObservableProperty] private int _todayOrders;
    [ObservableProperty] private double _avgCompletionHours;
    [ObservableProperty] private decimal _totalDowntimeHours;
    [ObservableProperty] private string _kpiTrendText = "▲ Данные синхронизированы";
    // Коллекции данных
    public ObservableCollection<EquipmentItemDto> Equipments { get; } = [];
    public ObservableCollection<WorkOrderItemDto> WorkOrders { get; } = [];
    public ObservableCollection<WorkOrderItemDto> RecentActiveOrders { get; } = [];
    public ObservableCollection<ScheduleItemDto> Schedules { get; } = [];
    public ObservableCollection<ScheduleItemDto> UpcomingSchedules7Days { get; } = [];
    public ObservableCollection<BrigadeItemDto> Brigades { get; } = [];
    public ObservableCollection<WorkOrderItemDto> SelectedBrigadeOrders { get; } = [];
    public ObservableCollection<MaterialItemDto> Materials { get; } = [];

    // Фильтры списков и календарь ТО
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _filterStatus = "Все";
    [ObservableProperty] private string _filterOrderType = "Все";
    [ObservableProperty] private string _filterPriority = "Все";
    [ObservableProperty] private DateTime? _selectedCalendarDate;
    public List<string> StatusFilters { get; } = ["Все", "создана", "назначена", "в работе", "выполнена", "закрыта", "в ремонте", "в простое"];
    public List<string> TypeFilters { get; } = ["Все", "плановая", "аварийная", "текущая"];
    public List<string> PriorityFilters { get; } = ["Все", "низкий", "средний", "высокий", "критический"];

    // Выбранные элементы и модальные окна
    [ObservableProperty] private EquipmentItemDto? _selectedEquipment;
    [ObservableProperty] private ScheduleItemDto? _selectedScheduleItem;
    [ObservableProperty] private WorkOrderItemDto? _selectedWorkOrder;
    [ObservableProperty] private EquipmentItemDto? _selectedEquipmentForOrder;
    [ObservableProperty] private BrigadeItemDto? _selectedBrigade;
    [ObservableProperty] private bool _isAssignModalOpen;
    [ObservableProperty] private BrigadeItemDto? _selectedBrigadeForAssign;
    [ObservableProperty] private bool _isCompleteModalOpen;
    [ObservableProperty] private string _completionReportText = "Ремонтные работы выполнены в полном объеме.";
    [ObservableProperty] private MaterialItemDto? _selectedMaterialForWriteOff;
    [ObservableProperty] private decimal _writeOffQuantity = 1;

    // Карточка оборудования (3 вкладки) и создание заявки
    [ObservableProperty] private bool _isEquipmentDetailsOpen;
    [ObservableProperty] private string _equipmentDetailsTitle = string.Empty;
    [ObservableProperty] private string _equipmentMainInfoText = string.Empty;
    public ObservableCollection<StatusHistoryDto> SelectedEquipmentHistory { get; } = [];
    public ObservableCollection<WorkOrderItemDto> SelectedEquipmentOrders { get; } = [];
    public ObservableCollection<ScheduleItemDto> SelectedEquipmentMroHistory { get; } = [];

    [ObservableProperty] private bool _isCreateOrderOpen;
    [ObservableProperty] private string _newOrderType = "текущая";
    [ObservableProperty] private string _newOrderPriority = "средний";
    [ObservableProperty] private string _newOrderDescription = string.Empty;
    [ObservableProperty] private string _newOrderFailureReason = string.Empty;
    [ObservableProperty] private int _newOrderBrigadeId = 1;
    public List<string> OrderTypes { get; } = ["плановая", "аварийная", "текущая"];
    public List<string> Priorities { get; } = ["низкий", "средний", "высокий", "критический"];

    // Раздел «Отчёты»
    [ObservableProperty] private string _selectedReportType = "1. Отчёт по заявкам на ремонт";
    [ObservableProperty] private string _reportPreviewText = string.Empty;
    [ObservableProperty] private string _reportPresetName = string.Empty;
    [ObservableProperty] private string? _selectedReportPreset;
    public List<string> ReportTypes { get; } = [
        "1. Отчёт по заявкам на ремонт",
        "2. Отчёт по простоям оборудования",
        "3. Отчёт по расходу и остаткам материалов",
        "4. Отчёт по выполнению графика ТО"
    ];
    public ObservableCollection<string> SavedReportPresets { get; } = ["Ежемесячный по простоям", "Сводка по заявкам цеха"];

        // Уведомления со счётчиком непрочитанных в шапке
    [ObservableProperty] private int _unreadNotificationsCount;
    [ObservableProperty] private bool _isNotificationsOpen;
    public ObservableCollection<string> NotificationsList { get; } = [];

    // Форма добавления/редактирования оборудования
    [ObservableProperty] private bool _isEquipmentFormOpen;
    [ObservableProperty] private string _equipmentFormTitle = "Новое оборудование";
    private int? _editingEquipmentId;
    [ObservableProperty] private string _eqInvNumber = string.Empty;
    [ObservableProperty] private string _eqName = string.Empty;
    [ObservableProperty] private string _eqModel = string.Empty;
    [ObservableProperty] private string _eqStatus = "в работе";
    [ObservableProperty] private DateTimeOffset _eqEntryDate = DateTimeOffset.Now.AddYears(-1);
    [ObservableProperty] private DateTimeOffset _eqStartedAt = DateTimeOffset.Now.AddYears(-1);
    public List<string> EquipmentStatuses { get; } = ["в работе", "в ремонте", "в простое", "выведено из эксплуатации"];

    // Форма добавления записи в график ТО
    public ObservableCollection<MroTypeItemDto> MroTypes { get; } = [];
    [ObservableProperty] private bool _isScheduleFormOpen;
    [ObservableProperty] private EquipmentItemDto? _schedEquipment;
    [ObservableProperty] private MroTypeItemDto? _schedMroType;
    [ObservableProperty] private DateTimeOffset _schedPlannedDate = DateTimeOffset.Now.AddDays(5);
    [ObservableProperty] private BrigadeItemDto? _schedBrigade;

    // Визуальные полосы диаграммы в предпросмотре отчёта
    [ObservableProperty] private double _chartInWorkPercent = 75;
    [ObservableProperty] private double _chartInRepairPercent = 25;

    [ObservableProperty] private string _filterEquipmentModel = string.Empty;
    [ObservableProperty] private bool _isDeleteConfirmOpen;
    [ObservableProperty] private string _deleteConfirmText = string.Empty;

    // Карточка заявки с таймлайном статусов и материалами
    [ObservableProperty] private bool _isOrderDetailsOpen;
    [ObservableProperty] private string _orderDetailsTitle = string.Empty;
    [ObservableProperty] private string _orderDetailsInfo = string.Empty;
    public ObservableCollection<string> OrderTimelineLines { get; } = [];
    public ObservableCollection<string> OrderMaterialsLines { get; } = [];


    public MainViewModel()
    {
        var (fontSize, pageSize) = _api.LoadSettings();
        UiFontSize = fontSize;
        PageSize = pageSize;

        _autoRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        _autoRefreshTimer.Tick += async (_, _) => await RefreshAllAsync();

        if (_api.TryRestoreSession())
        {
            IsAuthenticated = true;
            CurrentUserTitle = $"{_api.CurrentUser?.FullName} ({_api.CurrentUser?.RoleName} — {_api.CurrentUser?.WorkshopName ?? "Все цеха"})";
            CurrentUserInitials = _api.CurrentUser?.Initials ?? "ИП";
            _autoRefreshTimer.Start();
            _ = RefreshAllAsync();
        }
    }

    partial void OnUiFontSizeChanged(double value) => _api.SaveSettings(value, PageSize);

    [RelayCommand]
    private void IncreaseFontSize()
    {
        if (UiFontSize < 17) UiFontSize += 1;
    }

    [RelayCommand]
    private void DecreaseFontSize()
    {
        if (UiFontSize > 11) UiFontSize -= 1;
    }

    partial void OnPageSizeChanged(int value) => _api.SaveSettings(UiFontSize, value);
    partial void OnSelectedBrigadeChanged(BrigadeItemDto? value)
    {
        SelectedBrigadeOrders.Clear();
        if (value == null) return;
        foreach (var o in WorkOrders.Where(w => w.BrigadeName == value.BrigadeName && w.Status != "закрыта" && w.Status != "выполнена" && w.Status != "отменена"))
            SelectedBrigadeOrders.Add(o);
    }

    private void ShowToast(string message, bool isError = false)
    {
        ToastMessage = message;
        ToastColor = isError ? "#DC2626" : "#16A34A";
        IsToastVisible = true;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) => { t.Stop(); IsToastVisible = false; };
        t.Start();
    }

    [RelayCommand]
    private void ToggleShowPassword() => ShowPassword = !ShowPassword;
    [RelayCommand]
    private async Task LoginAsync()
    {
        if (!LoginEmail.Contains('@') || string.IsNullOrWhiteSpace(LoginPassword))
        {
            StatusMessage = "Введите корректный Email и пароль";
            return;
        }

        IsLoggingIn = true;
        StatusMessage = "Выполняется вход...";
        var (ok, msg) = await _api.LoginAsync(LoginEmail, LoginPassword);
        IsLoggingIn = false;
        IsOffline = _api.IsOffline;

        if (!ok)
        {
            StatusMessage = msg;
            return;
        }

        if (RememberMe && _api.CurrentUser != null)
            await _api.SaveSessionAsync(string.Empty, _api.CurrentUser, LoginPassword);
        else
            _api.ClearSession();

        IsAuthenticated = true;
        IsScreenLocked = false;
        StatusMessage = string.Empty;
        CurrentUserTitle = $"{_api.CurrentUser?.FullName} ({_api.CurrentUser?.RoleName} — {_api.CurrentUser?.WorkshopName ?? "Все цеха"})";
        CurrentUserInitials = _api.CurrentUser?.Initials ?? "ИП";
        _autoRefreshTimer.Start();
        ShowToast($"Добро пожаловать, {_api.CurrentUser?.FullName}");
        await RefreshAllAsync();
    }

    [RelayCommand]
    public void UnlockScreen()
    {
        if (UnlockPassword == _api.LastPassword)
        {
            IsScreenLocked = false;
            UnlockPassword = string.Empty;
            StatusMessage = string.Empty;
        }
        else
        {
            StatusMessage = "Неверный пароль для разблокировки";
        }
    }

    [RelayCommand]
    private void Logout()
    {
        _autoRefreshTimer.Stop();
        _api.LogOut();
        _api.ClearSession();
        IsAuthenticated = false;
        IsScreenLocked = false;
        LoginPassword = string.Empty;
        Equipments.Clear();
        WorkOrders.Clear();
    }

    [RelayCommand]
    private void CloseErrorModal() => IsErrorModalOpen = false;

    [RelayCommand]
    private async Task RefreshAllAsync()
    {
        if (!IsAuthenticated) return;
        IsBusy = true;

        try
        {
            // Автоотправка сохранённого черновика при восстановлении связи с API
            var pendingDraft = _api.LoadDraft();
            if (pendingDraft != null)
            {
                var (sent, _) = await _api.CreateWorkOrderAsync(pendingDraft);
                if (sent) ShowToast("Сохранённый черновик заявки автоматически отправлен!");
            }

            var summary = await _api.GetSummaryAsync();
            if (summary != null)
            {
                TotalEquipment = summary.TotalEquipment;
                InRepairEquipment = summary.InRepairEquipment;
                ActiveOrders = summary.ActiveOrders;
                OverdueOrders = summary.OverduOrders;
                TodayOrders = summary.TodayOrders;
                AvgCompletionHours = summary.AvgCompletionHours;
                TotalDowntimeHours = summary.TotalDowntimeHours;
                KpiTrendText = OverdueOrders > 0 ? $"▼ Просрочено: {OverdueOrders}" : "▲ Все работы в графике";
            }

            var statusParam = FilterStatus == "Все" ? null : FilterStatus;
            var eqList = await _api.GetEquipmentAsync(SearchQuery, statusParam);
            if (!string.IsNullOrWhiteSpace(FilterEquipmentModel))
                eqList = eqList.Where(e => e.EquipmentModel.Contains(FilterEquipmentModel, StringComparison.OrdinalIgnoreCase)).ToList();

            Equipments.Clear();
            foreach (var e in eqList.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
                Equipments.Add(e);


            var woList = await _api.GetWorkerOrdersAsync(SearchQuery, statusParam);
            if (FilterOrderType != "Все") woList = woList.Where(w => w.OrderType == FilterOrderType).ToList();
            if (FilterPriority != "Все") woList = woList.Where(w => w.Priority == FilterPriority).ToList();

            WorkOrders.Clear();
            RecentActiveOrders.Clear();
            foreach (var w in woList.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
                WorkOrders.Add(w);
            foreach (var w in woList.Where(x => x.Status != "закрыта" && x.Status != "отменена" && x.Status != "выполнена").Take(10))
                RecentActiveOrders.Add(w);


            var schedList = await _api.GetScheduleAsync();
            Schedules.Clear();
            UpcomingSchedules7Days.Clear();
            foreach (var s in schedList)
            {
                if (!SelectedCalendarDate.HasValue || s.PlannedDate.Date == SelectedCalendarDate.Value.Date)
                    Schedules.Add(s);
                if (s.IsOverdue || s.PlannedDate.Date <= DateTime.Today.AddDays(7))
                    UpcomingSchedules7Days.Add(s);
            }

            var brList = await _api.GetBrigadeAsync();
            Brigades.Clear();
            foreach (var b in brList)
            {
                b.ActiveOrdersCount = woList.Count(w => w.BrigadeName == b.BrigadeName && w.Status != "закрыта" && w.Status != "отменена" && w.Status != "выполнена");
                Brigades.Add(b);
            }

            Materials.Clear();
            foreach (var m in await _api.GetMaterialsAsync()) Materials.Add(m);
            MroTypes.Clear();
            foreach (var mt in await _api.GetMroTypesAsync()) MroTypes.Add(mt);

            NotificationsList.Clear();
            foreach (var s in UpcomingSchedules7Days.Where(x => x.IsOverdue))
                NotificationsList.Add($"Просрочено ТО: {s.EquipmentName} ({s.MroTypeName})");
            foreach (var m in Materials.Where(x => x.IsLowStock))
                NotificationsList.Add($"Дефицит на складе: {m.MaterialName} ({m.StockQuantity} {m.Unit})");
            UnreadNotificationsCount = NotificationsList.Count;

            IsOffline = _api.IsOffline;
            StatusMessage = IsOffline ? "ВНИМАНИЕ: офлайн режим (нет связи с API)" : $"Синхронизировано в {DateTime.Now:HH:mm:ss}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearCalendarFilter()
    {
        SelectedCalendarDate = null;
        _ = RefreshAllAsync();
    }

    [RelayCommand]
    private void NextPage() { CurrentPage++; _ = RefreshAllAsync(); }

    [RelayCommand]
    private void PrevPage() { if (CurrentPage > 1) { CurrentPage--; _ = RefreshAllAsync(); } }

    [RelayCommand]
    private void OpenCreateOrder()
    {
        var draft = _api.LoadDraft();
        if (draft != null)
        {
            NewOrderType = draft.OrderType;
            NewOrderPriority = draft.Priority;
            NewOrderDescription = draft.Description;
            NewOrderFailureReason = draft.FailureReason ?? string.Empty;
            SelectedEquipmentForOrder = Equipments.FirstOrDefault(e => e.Id == draft.EquipmentId) ?? Equipments.FirstOrDefault();
            ShowToast("Восстановлен локальный черновик заявки");
        }
        else
        {
            SelectedEquipmentForOrder = SelectedEquipment ?? Equipments.FirstOrDefault();
            NewOrderDescription = string.Empty;
            NewOrderFailureReason = string.Empty;
        }
        IsCreateOrderOpen = true;
    }

    [RelayCommand]
    private void CancelCreateOrder() => IsCreateOrderOpen = false;

    [RelayCommand]
    private async Task SubmitCreateOrderAsync()
    {
        var input = new WorkOrderValidationInput(
            SelectedEquipmentForOrder?.Id, NewOrderType, NewOrderDescription, NewOrderFailureReason,
            DateTime.Now.AddMinutes(10), DateTime.Now.AddHours(4));

        var (isValid, error) = WorkOrderCalculator.ValidateWorkOrder(input);
        if (!isValid)
        {
            ErrorModalText = error;
            IsErrorModalOpen = true;
            return;
        }

        var payload = new CreateOrderPayload
        {
            EquipmentId = SelectedEquipmentForOrder!.Id,
            OrderType = NewOrderType,
            Priority = NewOrderPriority,
            Description = NewOrderDescription,
            FailureReason = string.IsNullOrWhiteSpace(NewOrderFailureReason) ? null : NewOrderFailureReason,
            PlannedStart = DateTime.Now.AddMinutes(10),
            PlannedEnd = DateTime.Now.AddHours(4),
            BrigadeId = NewOrderBrigadeId
        };

        var (ok, msg) = await _api.CreateWorkOrderAsync(payload);
        IsOffline = _api.IsOffline;
        IsCreateOrderOpen = false;

        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private void RequestDeleteEquipment()
    {
        if (SelectedEquipment == null) { ShowToast("Выберите станок в таблице", true); return; }
        DeleteConfirmText = $"Вы действительно хотите удалить оборудование {SelectedEquipment.InventoryNumber} ({SelectedEquipment.EquipmentName})?";
        IsDeleteConfirmOpen = true;
    }

    [RelayCommand]
    private void CancelDeleteEquipment() => IsDeleteConfirmOpen = false;

    [RelayCommand]
    private async Task ConfirmDeleteEquipmentAsync()
    {
        IsDeleteConfirmOpen = false;
        if (SelectedEquipment == null) return;
        var (ok, msg) = await _api.DeleteEquipmentAsync(SelectedEquipment.Id);
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private void CreateOrderFromEquipmentCard()
    {
        IsEquipmentDetailsOpen = false;
        OpenCreateOrder();
    }


    [RelayCommand]
    public async Task CloseSelectedOrderAsync()
    {
        if (SelectedWorkOrder == null) { ShowToast("Выберите заявку в таблице", true); return; }
        var (ok, msg) = await _api.CloseWorkOrderAsync(SelectedWorkOrder.Id);
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private void OpenAssignModal()
    {
        if (SelectedWorkOrder == null) { ShowToast("Выберите заявку в таблице!", true); return; }
        SelectedBrigadeForAssign = Brigades.FirstOrDefault();
        IsAssignModalOpen = true;
    }

    [RelayCommand]
    private void CloseAssignModal() => IsAssignModalOpen = false;

    [RelayCommand]
    private async Task SubmitAssignBrigadeAsync()
    {
        if (SelectedWorkOrder == null || SelectedBrigadeForAssign == null) return;
        var (ok, msg) = await _api.AssignBrigadeAsync(SelectedWorkOrder.Id, SelectedBrigadeForAssign.Id);
        IsAssignModalOpen = false;
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private void OpenCompleteModal()
    {
        if (SelectedWorkOrder == null) { ShowToast("Выберите заявку в таблице!", true); return; }
        SelectedMaterialForWriteOff = Materials.FirstOrDefault();
        WriteOffQuantity = 1;
        IsCompleteModalOpen = true;
    }

    [RelayCommand]
    private void CloseCompleteModal() => IsCompleteModalOpen = false;

    [RelayCommand]
    private async Task SubmitCompleteOrderAsync()
    {
        if (SelectedWorkOrder == null) return;
        var (ok, msg) = await _api.CompleteWorkOrderAsync(SelectedWorkOrder.Id, CompletionReportText, SelectedMaterialForWriteOff?.Id, WriteOffQuantity);
        IsCompleteModalOpen = false;
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private async Task GenerateOrderFromScheduleAsync()
    {
        if (SelectedScheduleItem == null) { ShowToast("Выберите строку в графике ТО", true); return; }
        var (ok, msg) = await _api.CreateOrderFromScheduleAsync(SelectedScheduleItem.Id);
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private async Task OpenEquipmentDetailsAsync()
    {
        if (SelectedEquipment == null) { ShowToast("Выберите станок в таблице", true); return; }
        var details = await _api.GetEquipmentDetailsAsync(SelectedEquipment.Id);
        if (details == null) return;

        EquipmentDetailsTitle = $"{details.Equipment.InventoryNumber} — {details.Equipment.EquipmentName}";
        EquipmentMainInfoText = $"Инвентарный №: {details.Equipment.InventoryNumber}\nМодель: {details.Equipment.EquipmentModel}\nЦех: {details.Equipment.WorkshopName}\nТекущий статус: {details.Equipment.Status}";

        SelectedEquipmentHistory.Clear();
        foreach (var h in details.StatusHistory) SelectedEquipmentHistory.Add(h);

        SelectedEquipmentOrders.Clear();
        foreach (var o in details.WorkOrders) SelectedEquipmentOrders.Add(o);

        SelectedEquipmentMroHistory.Clear();
        foreach (var s in Schedules.Where(x => x.EquipmentId == SelectedEquipment.Id)) SelectedEquipmentMroHistory.Add(s);

        IsEquipmentDetailsOpen = true;
    }

    [RelayCommand]
    private void CloseEquipmentDetails() => IsEquipmentDetailsOpen = false;

    [RelayCommand]
    private void GenerateReportPreview()
    {
        ChartInRepairPercent = TotalEquipment > 0 ? Math.Round((double)InRepairEquipment / TotalEquipment * 100, 1) : 0; ChartInWorkPercent = 100 - ChartInRepairPercent;
        ReportPreviewText = $"ОТЧЁТ: {SelectedReportType}\nСформирован: {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                            $"Всего оборудования: {TotalEquipment} (в ремонте: {InRepairEquipment})\n" +
                            $"Активных заявок: {ActiveOrders} | Просрочено: {OverdueOrders}\n" +
                            $"Суммарный простой оборудования: {TotalDowntimeHours} ч.";
        ShowToast("Предпросмотр отчёта сформирован");
    }

    [RelayCommand]
    private void SaveReportPreset()
    {
        if (string.IsNullOrWhiteSpace(ReportPresetName)) return;
        SavedReportPresets.Add($"{ReportPresetName.Trim()} ({SelectedReportType})");
        ReportPresetName = string.Empty;
        ShowToast("Шаблон отчёта сохранён");
    }

    [RelayCommand]
    private async Task ExportReportPdfAsync()
    {
        var url = await _api.ExportReportPdfUrlAsync(SelectedReportType, DateTime.Today.AddMonths(-1), DateTime.Now);
        if (string.IsNullOrWhiteSpace(url))
        {
            ErrorModalText = "Не удалось сформировать PDF-отчёт";
            IsErrorModalOpen = true;
            return;
        }

        var pdfBytes = await _api.DownloadBytesAsync(url);
        if (pdfBytes != null && pdfBytes.Length > 0)
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            await File.WriteAllBytesAsync(path, pdfBytes);
            ShowToast("PDF-отчёт сохранён на Рабочий стол (ссылка API 15с)");

            try { Process.Start(new ProcessStartInfo { FileName = "firefox", Arguments = $"\"{path}\"", UseShellExecute = false }); }
            catch { }
        }
        else
        {
            ShowToast("PDF сформирован на сервере (ссылка активна 15 секунд)");
        }
    }


    [RelayCommand]
    private async Task ExportReportCsvAsync()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"report_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        var lines = new List<string> { "Номер;Оборудование;Тип;Приоритет;Статус" };
        lines.AddRange(WorkOrders.Select(w => $"{w.OrderNumber};{w.EquipmentName};{w.OrderType};{w.Priority};{w.Status}"));
        await File.WriteAllLinesAsync(path, lines, System.Text.Encoding.UTF8);
        ShowToast("Файл Excel (CSV) сохранён на Рабочий стол");
    }

    [RelayCommand]
    private void ToggleNotifications() => IsNotificationsOpen = !IsNotificationsOpen;

    [RelayCommand]
    private void OpenAddEquipment()
    {
        _editingEquipmentId = null;
        EquipmentFormTitle = "Добавление нового оборудования";
        EqInvNumber = $"INV-{DateTime.Now:mmss}";
        EqName = string.Empty;
        EqModel = string.Empty;
        EqStatus = "в работе";
        EqEntryDate = DateTimeOffset.Now.AddMonths(-6);
        EqStartedAt = DateTimeOffset.Now.AddMonths(-6);
        IsEquipmentFormOpen = true;
    }

    [RelayCommand]
    private void OpenEditEquipment()
    {
        if (SelectedEquipment == null) { ShowToast("Выберите станок в таблице", true); return; }
        _editingEquipmentId = SelectedEquipment.Id;
        EquipmentFormTitle = $"Редактирование: {SelectedEquipment.InventoryNumber}";
        EqInvNumber = SelectedEquipment.InventoryNumber;
        EqName = SelectedEquipment.EquipmentName;
        EqModel = SelectedEquipment.EquipmentModel;
        EqStatus = SelectedEquipment.Status;
        IsEquipmentFormOpen = true;
    }

    [RelayCommand]
    private void CloseEquipmentForm() => IsEquipmentFormOpen = false;

    [RelayCommand]
    private async Task SubmitEquipmentFormAsync()
    {
        if (string.IsNullOrWhiteSpace(EqInvNumber) || string.IsNullOrWhiteSpace(EqName) || string.IsNullOrWhiteSpace(EqModel))
        {
            ErrorModalText = "Заполните инвентарный номер, наименование и модель оборудования";
            IsErrorModalOpen = true;
            return;
        }
        if (EqStartedAt.Date < EqEntryDate.Date || EqStartedAt.Date > DateTime.Today)
        {
            ErrorModalText = "Ошибка валидации дат: дата ввода в работу должна быть >= даты ввода в эксплуатацию и <= текущей даты";
            IsErrorModalOpen = true;
            return;
        }

        var workshopId = _api.CurrentUser?.WorkshopId ?? 1;
        var (ok, msg) = await _api.SaveEquipmentAsync(_editingEquipmentId, EqInvNumber, EqName, EqModel, EqEntryDate.DateTime, EqStartedAt.DateTime, EqStatus, workshopId);
        IsEquipmentFormOpen = false;
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private void OpenAddSchedule()
    {
        SchedEquipment = Equipments.FirstOrDefault();
        SchedMroType = MroTypes.FirstOrDefault();
        SchedBrigade = Brigades.FirstOrDefault();
        SchedPlannedDate = DateTimeOffset.Now.AddDays(3);
        IsScheduleFormOpen = true;
    }

    [RelayCommand]
    private void CloseScheduleForm() => IsScheduleFormOpen = false;

    [RelayCommand]
    private async Task SubmitScheduleFormAsync()
    {
        if (SchedEquipment == null || SchedMroType == null) return;
        var (ok, msg) = await _api.CreateScheduleEntryAsync(SchedEquipment.Id, SchedMroType.Id, SchedPlannedDate.DateTime, SchedBrigade?.Id);
        IsScheduleFormOpen = false;
        if (ok) { ShowToast(msg); await RefreshAllAsync(); }
        else { ErrorModalText = msg; IsErrorModalOpen = true; }
    }

    [RelayCommand]
    private async Task OpenWorkOrderDetailsAsync()
    {
        if (SelectedWorkOrder == null) { ShowToast("Выберите заявку в таблице", true); return; }
        var details = await _api.GetWorkOrderDetailsAsync(SelectedWorkOrder.Id);
        if (details == null) return;
    
        var wo = details.WorkOrder;
        OrderDetailsTitle = $"Карточка заявки {wo.OrderNumber} ({wo.Status})";
        OrderDetailsInfo = $"Тип: {wo.OrderType}  |  Приоритет: {wo.Priority}  |  Простой: {wo.DowntimeHours} ч\n" +
                           $"Описание: {wo.Description}\n" +
                           (string.IsNullOrWhiteSpace(wo.FailureReason) ? "" : $"Причина отказа: {wo.FailureReason}\n") +
                           (string.IsNullOrWhiteSpace(wo.CompletionReport) ? "" : $"Отчёт о выполнении: {wo.CompletionReport}");
    
        OrderTimelineLines.Clear();
        OrderTimelineLines.Add($"{wo.CreatedAt:dd.MM.yyyy HH:mm}  |  Заявка создана (статус: создана)");
        foreach (var t in details.Timeline)
            OrderTimelineLines.Add(t.DisplayLine);
    
        OrderMaterialsLines.Clear();
        foreach (var m in wo.WorkOrderMaterials)
            OrderMaterialsLines.Add(m.DisplayLine);
        if (OrderMaterialsLines.Count == 0)
            OrderMaterialsLines.Add("Материалы по данной заявке не списывались");
    
        IsOrderDetailsOpen = true;
    }
    
    [RelayCommand]
    private void CloseWorkOrderDetails() => IsOrderDetailsOpen = false;
    

}
