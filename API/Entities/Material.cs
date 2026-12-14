using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class Material
{
    public int Id { get; set; }

    public string Article { get; set; } = null!;

    public string MaterialName { get; set; } = null!;

    public string Unit { get; set; } = null!;

    public string StorageLocation { get; set; } = null!;

    public string? Supplier { get; set; }

    public decimal StockQuantity { get; set; }
    
    public decimal MinQuantity { get; set; }
    
    public decimal UnitPrice { get; set; }

    public virtual ICollection<WorkOrderMaterial> WorkOrderMaterials { get; set; } = new List<WorkOrderMaterial>();
}
