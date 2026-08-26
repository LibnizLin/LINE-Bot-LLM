using Microsoft.EntityFrameworkCore;
using LineBotLLM.Models;

namespace LineBotLLM.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();
    public DbSet<ConversationHistory> ConversationHistories => Set<ConversationHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MessageLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.IsProcessed, e.Timestamp });
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<ConversationHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.Timestamp });
        });
    }
}
