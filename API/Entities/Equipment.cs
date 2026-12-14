using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class Equipment
{
    public int Id { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public string EquipmentName { get; set; } = null!;

    public string EquipmentModel { get; set; } = null!;

    public string? SerialNumber { get; set; }

    public string? Manufacturer { get; set; }

    public DateTime EntryDate { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? DecommissionedAt { get; set; }

    public string Status { get; set; } = null!;

    public int WorkshopId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<EquipmentStatusHistory> EquipmentStatusHistories { get; set; } = new List<EquipmentStatusHistory>();

    public virtual ICollection<ScheduleOfPlannedMro> ScheduleOfPlannedMros { get; set; } = new List<ScheduleOfPlannedMro>();

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();

    public virtual Workshop Workshop { get; set; } = null!;
}
