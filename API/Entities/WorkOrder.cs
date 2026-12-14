using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class WorkOrder
{
    public int Id { get; set; }

    public string OrderNumber { get; set; } = null!;

    public int EquipmentId { get; set; }

    public int? ScheduleId { get; set; }

    public string OrderType { get; set; } = null!;

    public string Priority { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string? FailureReason { get; set; }

    public string? CompletionReport { get; set; }

    public int CreatedBy { get; set; }

    public int? BrigadeId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime PlannedStart { get; set; }

    public DateTime PlannedEnd { get; set; }

    public DateTime? ActualStart { get; set; }

    public DateTime? ActualEnd { get; set; }

    public virtual Brigade? Brigade { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual Equipment Equipment { get; set; } = null!;

    public virtual ScheduleOfPlannedMro? Schedule { get; set; }

    public decimal DowntimeHours { get; set; }

    public virtual ICollection<WorkOrderMaterial> WorkOrderMaterials { get; set; } = new List<WorkOrderMaterial>();
}
