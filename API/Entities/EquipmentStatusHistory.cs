using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class EquipmentStatusHistory
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public string? OldStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public int? ChangedBy { get; set; }

    public virtual User? ChangedByNavigation { get; set; }

    public virtual Equipment Equipment { get; set; } = null!;
}
