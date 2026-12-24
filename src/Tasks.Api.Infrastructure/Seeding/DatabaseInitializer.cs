using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;
using Tasks.Api.Infrastructure.Persistence;

namespace Tasks.Api.Infrastructure.Seeding;

/// <summary>
/// Applies migrations, prepares avatar storage, and seeds the system administrator.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly TasksDbContext _dbContext;
    private readonly IAvatarStorage _storage;
    private readonly IUserRepository _users;
    private readonly SystemAdminOptions _options;
    private readonly IClock _clock;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdempotencyKeyRepository _idempotency;
    private readonly DemoDataSeeder _demoSeed;
    private readonly ILogger<DatabaseInitializer> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInitializer"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    /// <param name="storage"><see cref="IAvatarStorage"/>.</param>
    /// <param name="users"><see cref="IUserRepository"/>.</param>
    /// <param name="options"><see cref="SystemAdminOptions"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    /// <param name="passwordHasher"><see cref="IPasswordHasher"/>.</param>
    /// <param name="unitOfWork"><see cref="IUnitOfWork"/>.</param>
    /// <param name="idempotency"><see cref="IIdempotencyKeyRepository"/>.</param>
    /// <param name="demoSeed"><see cref="DemoDataSeeder"/>.</param>
    /// <param name="logger"><see cref="ILogger{DatabaseInitializer}"/>.</param>
    public DatabaseInitializer(
        TasksDbContext dbContext,
        IAvatarStorage storage,
        IUserRepository users,
        IOptions<SystemAdminOptions> options,
        IClock clock,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        IIdempotencyKeyRepository idempotency,
        DemoDataSeeder demoSeed,
        ILogger<DatabaseInitializer> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _dbContext = dbContext;
        _storage = storage;
        _users = users;
        _options = options.Value;
        _clock = clock;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _idempotency = idempotency;
        _demoSeed = demoSeed;
        _logger = logger;
    }

    /// <summary>
    /// Initializes the database and required storage.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when initialization finishes.</returns>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
        await _storage.EnsureReadyAsync(cancellationToken).ConfigureAwait(false);
        await SeedSystemAdminAsync(cancellationToken).ConfigureAwait(false);
        await _demoSeed.SeedAsync(cancellationToken).ConfigureAwait(false);
        await RemoveExpiredIdempotencyKeysAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedSystemAdminAsync(CancellationToken cancellationToken)
    {
        if (await _users.AnySystemAdminAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Email)
            || string.IsNullOrWhiteSpace(_options.Password)
            || string.IsNullOrWhiteSpace(_options.LastName)
            || string.IsNullOrWhiteSpace(_options.FirstName))
        {
            throw new InvalidOperationException(
                "SystemAdmin is missing. Set SystemAdmin__Email, SystemAdmin__Password, SystemAdmin__LastName, and SystemAdmin__FirstName.");
        }

        var email = _options.Email.Trim().ToLowerInvariant();
        var passwordErrors = PasswordRules.Validate(_options.Password, email);
        if (passwordErrors.Count > 0)
        {
            throw new InvalidOperationException("SystemAdmin password does not satisfy the password policy.");
        }

        var now = _clock.UtcNow;
        var admin = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            LastName = _options.LastName.Trim(),
            FirstName = _options.FirstName.Trim(),
            MustChangePassword = false,
            CanCreateProjects = true,
            IsSystemAdmin = true,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        admin.PasswordHash = _passwordHasher.Hash(new PasswordHashRequest(admin, _options.Password));
        await _users.AddAsync(admin, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Seeded system administrator {Email}", email);
    }

    private async Task RemoveExpiredIdempotencyKeysAsync(CancellationToken cancellationToken)
    {
        var removed = await _idempotency.RemoveExpiredAsync(_clock.UtcNow, cancellationToken).ConfigureAwait(false);
        if (removed == 0)
        {
            return;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Removed {Count} expired idempotency keys", removed);
    }
}
