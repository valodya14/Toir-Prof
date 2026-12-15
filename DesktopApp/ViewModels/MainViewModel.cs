using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopApp.Services;

namespace DesktopApp.ViewModels;

/// <summary>
/// Главная ViewModel десктопного приложения (АРМ Мастера), управляющая состоянием интерфейса, списками и командами.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    // HTTP-клиент для взаимодействия с локальным Web API
    private readonly ApiClient _api = new("http://localhost:5224");

    // Состояние авторизации и блокировки экрана при бездействии
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsNotAuthenticated))] private bool _isAuthenticated;
    public bool IsNotAuthenticated => !IsAuthenticated;
    [ObservableProperty] private bool _isScreenLocked;
    [ObservableProperty] private string _loginEmail = "ivanov@pmz.ru";
    [ObservableProperty] private string _loginPassword = "Password123!";
    [ObservableProperty] private string _unlockPassword = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _currentUserTitle = string.Empty;
    [ObservableProperty] private bool _isOffline;

    // Индекс активной вкладки
    [ObservableProperty] private int _selectedTabIndex;

    // Показатели оперативной сводки (KPI) на главной вкладке
    [ObservableProperty] private int _totalEquipment;
    [ObservableProperty] private int _inRepairEquipment;
    [ObservableProperty] private int _activeOrders;
    [ObservableProperty] private int _overdueOrders;
    [ObservableProperty] private decimal _totalDowntimeHours;

    // Коллекции данных для отображения в таблицах и выпадающих списках
    public ObservableCollection<EquipmentItemDto> Equipments { get; } = [];
    public ObservableCollection<WorkOrderItemDto> WorkOrders { get; } = [];
    public ObservableCollection<ScheduleItemDto> Schedules { get; } = [];
    public ObservableCollection<BrigadeItemDto> Brigades { get; } = [];
    public ObservableCollection<MaterialItemDto> Materials { get; } = [];

    // Выбранные строки в таблицах оборудования и графика ТО
    [ObservableProperty] private EquipmentItemDto? _selectedEquipment;
    [ObservableProperty] private ScheduleItemDto? _selectedScheduleItem;

    // Состояние модального окна назначения бригады
    [ObservableProperty] private bool _isAssignModalOpen;
    [ObservableProperty] private BrigadeItemDto? _selectedBrigadeForAssign;

    // Состояние модального окна завершения работ и списания материалов
    [ObservableProperty] private bool _isCompleteModalOpen;
    [ObservableProperty] private string _completionReportText = "Ремонтные работы выполнены в полном объеме, проверка пройдена.";
    [ObservableProperty] private MaterialItemDto? _selectedMaterialForWriteOff;
    [ObservableProperty] private decimal _writeOffQuantity = 1;

    // Состояние модального окна детальной карточки станка
    [ObservableProperty] private bool _isEquipmentDetailsOpen;
    [ObservableProperty] private string _equipmentsDetailsTitle = string.Empty;
    public ObservableCollection<StatusHistoryDto> SelectedEquipmentHistory { get; } = [];
    public ObservableCollection<WorkOrderItemDto> SelectedEquipmentOrder { get; } = [];

    [ObservableProperty] private string _equipmentDetailsTitle = string.Empty;
    public ObservableCollection<WorkOrderItemDto> SelectedEquipmentOrders { get; } = [];

    // Поиск и выбранная заявка
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private EquipmentItemDto? _selectedEquipmentForOrder;
    [ObservableProperty] private WorkOrderItemDto? _selectedWorkOrder;

    // Состояние и поля модального окна создания новой заявки
    [ObservableProperty] private bool _isCreateOrderOpen;
    [ObservableProperty] private string _newOrderType = "текущая";
    [ObservableProperty] private string _newOrderPriority = "средний";
    [ObservableProperty] private string _newOrderDescription = string.Empty;
    [ObservableProperty] private string _newOrderFailureReason = string.Empty;
    [ObservableProperty] private int _newOrderBrigadeId = 1;

    // Справочные списки типов заявок и уровней приоритета
    public List<string> OrderTypes { get; } = ["плановая", "аварийная", "текущая"];
    public List<string> Priorities { get; } = ["низкий", "средний", "высокий", "критический"];

    /// <summary>
    /// Выполняет вход пользователя в систему и запускает первоначальную загрузку всех справочников и списков.
    /// </summary>
    [RelayCommand]
    private async Task LoginAsync()
    {
        StatusMessage = "Выполняется вход...";
        var (ok, msg) = await _api.LoginAsync(LoginEmail, LoginPassword);
        IsOffline = _api.IsOffline;

        if (!ok)
        {
            StatusMessage = msg;
            return;
        }

        IsAuthenticated = true;
        IsScreenLocked = false;
        StatusMessage = string.Empty;
        CurrentUserTitle = $"{_api.CurrentUser?.FullName} ({_api.CurrentUser?.RoleName} - {_api.CurrentUser?.WorkshopName ?? "Все цеха"})";
        await RefreshAllAsync();
    }

    /// <summary>
    /// Снимает блокировку экрана после ввода пароля текущего пользователя.
    /// </summary>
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

    /// <summary>
    /// Завершает сеанс пользователя, сбрасывает токен и очищает загруженные списки.
    /// </summary>
    [RelayCommand]
    private void Logout()
    {
        _api.LogOut();
        IsAuthenticated = false;
        IsScreenLocked = false;
        LoginPassword = string.Empty;
        Equipments.Clear();
        WorkOrders.Clear();
    }

    /// <summary>
    /// Обновляет сводку KPI, список оборудования, заявок, график ТО, бригады и складские остатки.
    /// </summary>
    [RelayCommand]
    private async Task RefreshAllAsync()
    {
        if (!IsAuthenticated) return;

        // Загрузка сводных показателей для главной вкладки
        var summary = await _api.GetSummaryAsync();
        if (summary != null)
        {
            TotalEquipment = summary.TotalEquipment;
            InRepairEquipment = summary.InRepairEquipment;
            ActiveOrders = summary.ActiveOrders;
            OverdueOrders = summary.OverduOrders;
            TotalDowntimeHours = summary.TotalDowntimeHours;
        }

        // Обновление списка оборудования с учетом поискового запроса
        var eqList = await _api.GetEquipmentAsync(SearchQuery);
        Equipments.Clear();
        foreach (var e in eqList) Equipments.Add(e);

        // Обновление списка заявок с учетом поискового запроса
        var woList = await _api.GetWorkerOrdersAsync(SearchQuery);
        WorkOrders.Clear();
        foreach (var w in woList) WorkOrders.Add(w);

        // Обновление графика ТО, списка бригад и материалов на складе
        Schedules.Clear();
        foreach (var s in await _api.GetScheduleAsync()) Schedules.Add(s);

        Brigades.Clear();
        foreach (var b in await _api.GetBrigadeAsync()) Brigades.Add(b);

        Materials.Clear();
        foreach (var m in await _api.GetMaterialsAsync()) Materials.Add(m);

        IsOffline = _api.IsOffline;
        StatusMessage = IsOffline ? "ВНИМАНИЕ: офлайн режим (нет связи с API)" : $"Обновлено в {DateTime.Now:HH.mm.ss}";
    }
    /// <summary>
    /// Открывает окно создания новой заявки и при наличии восстанавливает несохраненный локальный черновик.
    /// </summary>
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
            StatusMessage = "Восстановлен несохранённый черновик заявки";
        }
        else
        {
            SelectedEquipmentForOrder = Equipments.FirstOrDefault();
            NewOrderDescription = string.Empty;
            NewOrderFailureReason = string.Empty;
        }

        IsCreateOrderOpen = true;
    }

    /// <summary>
    /// Закрывает модальное окно создания заявки без сохранения.
    /// </summary>
    [RelayCommand]
    private void CancelCreateOrder() => IsCreateOrderOpen = false;

    /// <summary>
    /// Проверяет корректность данных и отправляет новую заявку на сервер (при отсутствии сети сохраняет черновик).
    /// </summary>
    [RelayCommand]
    private async Task SubmitCreateOrderAsync()
    {
        var input = new WorkOrderValidationInput(
            SelectedEquipmentForOrder?.Id,
            NewOrderType,
            NewOrderDescription,
            NewOrderFailureReason,
            DateTime.Now.AddMinutes(10),
            DateTime.Now.AddHours(4)
        );

        // Предварительная клиентская валидация перед отправкой на сервер
        var (isValid, error) = WorkOrderCalculator.ValidateWorkOrder(input);
        if (!isValid)
        {
            StatusMessage = $"Ошибка валидации: {error}";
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
        StatusMessage = msg;

        if (ok)
        {
            IsCreateOrderOpen = false;
            await RefreshAllAsync();
        }
    }

    /// <summary>
    /// Окончательно закрывает выбранную заявку, фиксируя простой оборудования и возвращая его в работу.
    /// </summary>
    [RelayCommand]
    public async Task CloseSelectedOrderAsync()
    {
        if (SelectedWorkOrder == null)
        {
            StatusMessage = "Выберите заявку в таблице для закрытия";
            return;
        }

        var (ok, msg) = await _api.CloseWorkOrderAsync(SelectedWorkOrder.Id);
        StatusMessage = msg;
        if (ok) await RefreshAllAsync();
    }

    /// <summary>
    /// Открывает модальное окно выбора ремонтной бригады для выделенной заявки.
    /// </summary>
    [RelayCommand]
    private void OpenAssignModal()
    {
        if (SelectedWorkOrder == null)
        {
            StatusMessage = "Выберите заявку в таблице!";
            return;
        }
        SelectedBrigadeForAssign = Brigades.FirstOrDefault();
        IsAssignModalOpen = true;
    }

    /// <summary>
    /// Закрывает окно назначения бригады.
    /// </summary>
    [RelayCommand]
    private void CloseAssignModal() => IsAssignModalOpen = false;

    /// <summary>
    /// Отправляет на сервер отчет о выполненных работах и данные о списании материалов со склада.
    /// </summary>
    [RelayCommand]
    private async Task SubmitCompleteOrderAsync()
    {
        if (SelectedWorkOrder == null) return;
        var (ok, msg) = await _api.CompleteWorkOrderAsync(
            SelectedWorkOrder.Id,
            CompletionReportText,
            SelectedMaterialForWriteOff?.Id,
            WriteOffQuantity
        );

        StatusMessage = msg;
        if (ok)
        {
            IsCompleteModalOpen = false;
            await RefreshAllAsync();
        }
    }

    /// <summary>
    /// Формирует новую заявку на основе выделенной строки в графике планового ТО.
    /// </summary>
    [RelayCommand]
    private async Task GenerateOrderFromScheduleAsync()
    {
        if (SelectedScheduleItem == null)
        {
            StatusMessage = "Выберите строку в графике планового ТО";
            return;
        }
        var (ok, msg) = await _api.CreateOrderFromScheduleAsync(SelectedScheduleItem.Id);
        StatusMessage = msg;
        if (ok) await RefreshAllAsync();
    }

    /// <summary>
    /// Загружает и отображает подробную карточку выбранного станка с историей статусов и ремонтов.
    /// </summary>
    [RelayCommand]
    private async Task OpenEquipmentDetailsAsync()
    {
        if (SelectedEquipment == null)
        {
            StatusMessage = "Выберите станок в таблице";
            return;
        }
        var details = await _api.GetEquipmentDetailsAsync(SelectedEquipment.Id);
        if (details == null) return;

        EquipmentsDetailsTitle = $"{details.Equipment.InventoryNumber} - {details.Equipment.EquipmentName} ({details.Equipment.EquipmentModel})";
        SelectedEquipmentHistory.Clear();
        foreach (var h in details.StatusHistory) SelectedEquipmentHistory.Add(h);

        SelectedEquipmentOrder.Clear();
        foreach (var o in details.WorkOrders) SelectedEquipmentOrder.Add(o);

        IsEquipmentDetailsOpen = true;
    }

    /// <summary>
    /// Закрывает модальное окно карточки оборудования.
    /// </summary>
    [RelayCommand]
    private void CloseEquipmentDetails() => IsEquipmentDetailsOpen = false;

    /// <summary>
    /// Назначает выбранную бригаду на текущую заявку через API.
    /// </summary>
    [RelayCommand]
    private async Task SubmitAssignBrigadeAsync()
    {
        if (SelectedWorkOrder == null || SelectedBrigadeForAssign == null) return;
        var (ok, msg) = await _api.AssignBrigadeAsync(SelectedWorkOrder.Id, SelectedBrigadeForAssign.Id);
        StatusMessage = msg;
        if (ok)
        {
            IsAssignModalOpen = false;
            await RefreshAllAsync();
        }
    }

    /// <summary>
    /// Открывает модальное окно завершения работ и списания материалов для выделенной заявки.
    /// </summary>
    [RelayCommand]
    private void OpenCompleteModal()
    {
        if (SelectedWorkOrder == null)
        {
            StatusMessage = "Выберите заявку в таблице!";
            return;
        }
        SelectedMaterialForWriteOff = Materials.FirstOrDefault();
        WriteOffQuantity = 1;
        IsCompleteModalOpen = true;
    }

    /// <summary>
    /// Закрывает окно завершения работ и списания материалов.
    /// </summary>
    [RelayCommand]
    private void CloseCompleteModal() => IsCompleteModalOpen = false;
}
