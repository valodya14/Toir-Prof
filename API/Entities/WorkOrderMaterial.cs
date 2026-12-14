using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class WorkOrderMaterial
{
    public int Id { get; set; }

    public int WorkOrderId { get; set; }

    public int MaterialId { get; set; }

    public string? CommentText { get; set; }

    public DateTime WrittenOffAt { get; set; }

    public virtual Material Material { get; set; } = null!;

    public virtual WorkOrder WorkOrder { get; set; } = null!;

    public decimal Quantity { get; set; }
    
    public decimal HistoricalPrice { get; set; }
}
