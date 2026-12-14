using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class Workshop
{
    public int Id { get; set; }

    public string WorkshopName { get; set; } = null!;

    public string? HeadName { get; set; }

    public virtual ICollection<Brigade> Brigades { get; set; } = new List<Brigade>();

    public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
