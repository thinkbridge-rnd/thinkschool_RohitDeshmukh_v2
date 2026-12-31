using Microsoft.EntityFrameworkCore;
using QuotesApi.Domain.Collections;
using QuotesApi.Domain.Quotes;
using QuotesApi.Domain.Users;
using QuotesApi.Infrastructure.Messaging;

namespace QuotesApi.Data;

/// <summary>
/// The model and the repositories' view of the database. Abstract: each provider has its own subclass
/// (<see cref="SqliteQuotesDbContext"/>, <see cref="SqlServerQuotesDbContext"/>) so each can own its migrations and snapshot.
/// The app and the tests ask DI for QuotesDbContext and get the subclass that Database:Provider selected.
/// </summary>
public abstract class QuotesDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("Quotes");
            entity.HasKey(q => q.Id);

            entity.Property(q => q.Author)
                .IsRequired()
                .HasMaxLength(Quote.AuthorMaxLength);

            entity.Property(q => q.Text)
                .IsRequired()
                .HasMaxLength(Quote.TextMaxLength);

            entity.Property(q => q.CreatedAt)
                .IsRequired();

            entity.Property(q => q.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(q => q.OwnerId).HasMaxLength(512);

            // Soft delete: deleted quotes are invisible to every query.
            entity.HasQueryFilter(q => !q.IsDeleted);

            entity.HasIndex(q => q.CreatedAt);

            // 'authors with quotes' query filters IsDeleted (query filter) and groups/looks up by Author.
            // This index covers both columns, so SQL Server reads a narrow index instead of the whole table.
            entity.HasIndex(q => new { q.Author, q.IsDeleted });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(User.EmailMaxLength);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Scopes).IsRequired().HasMaxLength(512).HasDefaultValue(string.Empty);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Token).IsRequired().HasMaxLength(64);
            entity.HasIndex(t => t.Token).IsUnique();
            entity.Property(t => t.ReplacedByToken).HasMaxLength(64);
            entity.HasIndex(t => t.FamilyId);
            entity.HasOne<User>().WithMany().HasForeignKey(t => t.UserId);
        });

        modelBuilder.Entity<ProcessedMessage>(entity =>
        {
            // A message that has been processed by a consumer.
            entity.ToTable("ProcessedMessages");
            // Both columns: email and audit each get their own copy of the same message.
            entity.HasKey(p => new { p.Subscription, p.MessageId });
            entity.Property(p => p.Subscription).HasMaxLength(50);
            entity.Property(p => p.MessageId).HasMaxLength(128);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(o => o.Id);
            entity.HasOne(o => o.Quote).WithMany().HasForeignKey(o => o.QuoteId);
            // The relay asks "which rows are not sent yet?" every few seconds.
            entity.HasIndex(o => o.SentAt);
        });

        modelBuilder.Entity<Collection>(entity =>
        {
            entity.ToTable("Collections");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();

            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(Collection.NameMaxStorageLength);

            entity.Property(c => c.OwnerId)
                .IsRequired()
                .HasMaxLength(Collection.OwnerIdMaxLength);

            entity.HasIndex(c => c.OwnerId);

            // Optimistic concurrency: UPDATE ... WHERE Id = @id AND Version = @loadedVersion.
            // Every aggregate change bumps Version, so item-only changes still touch the root row.
            entity.Property(c => c.Version).IsConcurrencyToken();

            // CollectionItem is a value object: owned by Collection, stored in its own table,
            // with no identity outside its collection. No FK to Quotes: aggregates reference
            // each other by id only, so deleting a quote never mutates a collection behind its back.
            entity.OwnsMany(c => c.Items, items =>
            {
                items.ToTable("CollectionItems");
                items.WithOwner().HasForeignKey("CollectionId");

                // Composite key doubles as a DB-level guard against duplicate quotes.
                items.HasKey("CollectionId", nameof(CollectionItem.QuoteId));
                items.Property(i => i.QuoteId).ValueGeneratedNever();
                // SQLite stores DateTime as text without a Kind; mark values read back as UTC
                // so they serialize with a 'Z' exactly like freshly added ones.
                items.Property(i => i.AddedAt)
                    .IsRequired()
                    .HasConversion(
                        v => v,
                        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            });

            entity.Navigation(c => c.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
