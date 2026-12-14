using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class Brigade
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string BrigadeName { get; set; } = null!;

    public string Specialization { get; set; } = null!;

    public int? WorkshopId { get; set; }

    public virtual ICollection<ScheduleOfPlannedMro> ScheduleOfPlannedMros { get; set; } = new List<ScheduleOfPlannedMro>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();

    public virtual Workshop? Workshop { get; set; }
}
