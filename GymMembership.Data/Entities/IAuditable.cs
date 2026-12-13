using System;

namespace GymMembership.Data.Entities
{
    /// <summary>
    /// An entity whose CreatedAt/UpdatedAt timestamps are maintained automatically by
    /// <see cref="Context.AppDbContext"/> when changes are saved. Values are UTC.
    /// </summary>
    public interface IAuditable
    {
        DateTime CreatedAt { get; set; }

        DateTime? UpdatedAt { get; set; }
    }
}
