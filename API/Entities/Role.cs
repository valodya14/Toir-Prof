using System;
using System.Collections.Generic;

namespace API.Entities;

public partial class Role
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string RoleName { get; set; } = null!;

    public string? Responsibilities { get; set; }

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
