using Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Database;

public sealed class ApiContext : DbContext
{
    public ApiContext(DbContextOptions<ApiContext> options) : base(options)
    {
    }

    public DbSet<MessageEntity> Messages { get; set; }
}
