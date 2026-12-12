using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class User
{
    public int Id { get; set; }

    public string? Username { get; set; }

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string? Role { get; set; }

    public string? AvatarUrl { get; set; }

    public virtual ICollection<Address> Addresses { get; set; } = new List<Address>();

    public virtual AdminAccountProfile? AdminAccountProfile { get; set; }

    public virtual ICollection<Bid> Bids { get; set; } = new List<Bid>();

    public virtual ICollection<DisputeAssignment> DisputeAssignmentAssignedAdmins { get; set; } = new List<DisputeAssignment>();

    public virtual ICollection<DisputeAssignment> DisputeAssignmentAssignedByAdmins { get; set; } = new List<DisputeAssignment>();

    public virtual ICollection<Dispute> Disputes { get; set; } = new List<Dispute>();

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual ICollection<Message> MessageReceivers { get; set; } = new List<Message>();

    public virtual ICollection<Message> MessageSenders { get; set; } = new List<Message>();

    public virtual ICollection<OrderTable> OrderTables { get; set; } = new List<OrderTable>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual ICollection<ProductModeration> ProductModerations { get; set; } = new List<ProductModeration>();

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();

    public virtual ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();

    public virtual ICollection<ReviewModeration> ReviewModerations { get; set; } = new List<ReviewModeration>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<SensitiveAuditLog> SensitiveAuditLogs { get; set; } = new List<SensitiveAuditLog>();

    public virtual ICollection<Store> Stores { get; set; } = new List<Store>();

    public virtual ICollection<SystemAnnouncement> SystemAnnouncements { get; set; } = new List<SystemAnnouncement>();

    public virtual ICollection<UserModeration> UserModerationModeratedByAdmins { get; set; } = new List<UserModeration>();

    public virtual UserModeration? UserModerationUser { get; set; }
}
