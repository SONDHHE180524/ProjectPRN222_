using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class DisputeAssignment
{
    public int Id { get; set; }

    public int DisputeId { get; set; }

    public int? AssignedAdminId { get; set; }

    public int? AssignedByAdminId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? AdminNotes { get; set; }

    public virtual User? AssignedAdmin { get; set; }

    public virtual User? AssignedByAdmin { get; set; }

    public virtual Dispute Dispute { get; set; } = null!;
}
