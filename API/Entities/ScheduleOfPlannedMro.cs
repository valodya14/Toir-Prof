using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class ScheduleOfPlannedMro
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public int MroTypeId { get; set; }

    public DateTime PlannedDate { get; set; }

    public string Status { get; set; } = null!;

    public int? ResponsibleBrigadeId { get; set; }

    public virtual Equipment Equipment { get; set; } = null!;

    public virtual MroType MroType { get; set; } = null!;

    public virtual Brigade? ResponsibleBrigade { get; set; }

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
