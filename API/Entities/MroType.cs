using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class MroType
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string TypeName { get; set; } = null!;

    public int? PeriodDays { get; set; }

    public short IsActive { get; set; }

    public string? Description { get; set; }

    public decimal PlannedDurationHours { get; set; }

    public virtual ICollection<ScheduleOfPlannedMro> ScheduleOfPlannedMros { get; set; } = new List<ScheduleOfPlannedMro>();
}
