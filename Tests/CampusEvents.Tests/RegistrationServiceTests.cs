using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

[TestClass]
[DoNotParallelize]
public sealed class RegistrationServiceTests
{
    private readonly HashSet<string> _createdUserIds = new(StringComparer.Ordinal);
    private string _participantId = string.Empty;
    private string? _connectionString;
    private int _categoryId;
    private int _eventId;
    private bool _migrationsApplied;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connectionString = SqlServerTestDatabase.GetConnectionString();

        await using var context = CreateContext();
        await SqlServerTestDatabase.MigrateAsync(context);
        _migrationsApplied = true;

        var now = DateTime.Now;
        var participant = CreateTestUser("Participant");
        _participantId = participant.Id;
        var category = new Category
        {
            Name = $"Registration test {Guid.NewGuid():N}"
        };

        context.Users.Add(participant);
        context.Categories.Add(category);
        await context.SaveChangesAsync();
        _categoryId = category.Id;

        var eventItem = new Event
        {
            Title = $"Registration test {Guid.NewGuid():N}",
            Description = "Temporary automated registration test.",
            Location = "Test location",
            StartDateTime = now.AddDays(2),
            EndDateTime = now.AddDays(2).AddHours(1),
            Capacity = 2,
            Status = EventStatus.Published,
            CreatedAt = now,
            CategoryId = category.Id,
            OrganizerId = participant.Id
        };

        context.Events.Add(eventItem);
        await context.SaveChangesAsync();
        _eventId = eventItem.Id;
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (!_migrationsApplied || string.IsNullOrWhiteSpace(_connectionString))
        {
            return;
        }

        var userIds = _createdUserIds.ToArray();
        await using var context = CreateContext();

        await context.Registrations
            .Where(registration =>
                registration.EventId == _eventId || userIds.Contains(registration.UserId))
            .ExecuteDeleteAsync();

        await context.Events
            .Where(eventItem => eventItem.Id == _eventId)
            .ExecuteDeleteAsync();

        await context.Categories
            .Where(category => category.Id == _categoryId)
            .ExecuteDeleteAsync();

        await context.Users
            .Where(user => userIds.Contains(user.Id))
            .ExecuteDeleteAsync();
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenPublishedEventHasCapacity_CreatesRegistration()
    {
        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);

        var result = await service.TryRegisterAsync(GetOnlyUserId(), _eventId);

        Assert.AreEqual(RegistrationAttemptStatus.Success, result);
        Assert.AreEqual(
            1,
            await context.Registrations.CountAsync(registration =>
                registration.EventId == _eventId));
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenParticipantAlreadyRegistered_ReturnsDuplicateWithoutAddingAnother()
    {
        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);
        var participantId = GetOnlyUserId();

        var firstResult = await service.TryRegisterAsync(participantId, _eventId);
        var secondResult = await service.TryRegisterAsync(participantId, _eventId);

        Assert.AreEqual(RegistrationAttemptStatus.Success, firstResult);
        Assert.AreEqual(RegistrationAttemptStatus.Duplicate, secondResult);
        Assert.AreEqual(
            1,
            await context.Registrations.CountAsync(registration =>
                registration.EventId == _eventId));
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenEventIsFull_ReturnsFullWithoutAddingRegistration()
    {
        await using (var setupContext = CreateContext())
        {
            var eventItem = await setupContext.Events.SingleAsync(item => item.Id == _eventId);
            eventItem.Capacity = 1;

            var existingParticipant = CreateTestUser("Existing participant");
            setupContext.Users.Add(existingParticipant);
            setupContext.Registrations.Add(new Registration
            {
                UserId = existingParticipant.Id,
                EventId = _eventId,
                CreatedAt = DateTime.Now
            });

            await setupContext.SaveChangesAsync();
        }

        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);

        var result = await service.TryRegisterAsync(GetOnlyUserId(), _eventId);

        Assert.AreEqual(RegistrationAttemptStatus.Full, result);
        Assert.AreEqual(
            1,
            await context.Registrations.CountAsync(registration =>
                registration.EventId == _eventId));
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenParticipantsCompeteForFinalSeat_OnlyOneSucceeds()
    {
        var competingParticipant = CreateTestUser("Competing participant");
        await using (var setupContext = CreateContext())
        {
            var eventItem = await setupContext.Events.SingleAsync(item => item.Id == _eventId);
            eventItem.Capacity = 1;
            setupContext.Users.Add(competingParticipant);
            await setupContext.SaveChangesAsync();
        }

        var startGate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<RegistrationAttemptStatus> RegisterAfterStartAsync(string userId)
        {
            await startGate.Task;
            await using var context = CreateContext();
            var service = new RegistrationService(context, TimeProvider.System);
            return await service.TryRegisterAsync(userId, _eventId);
        }

        var firstAttempt = RegisterAfterStartAsync(_participantId);
        var secondAttempt = RegisterAfterStartAsync(competingParticipant.Id);
        startGate.SetResult(true);

        var results = await Task.WhenAll(firstAttempt, secondAttempt);

        Assert.AreEqual(
            1,
            results.Count(result => result == RegistrationAttemptStatus.Success));
        Assert.AreEqual(
            1,
            results.Count(result => result == RegistrationAttemptStatus.Full));

        await using var verificationContext = CreateContext();
        Assert.AreEqual(
            1,
            await verificationContext.Registrations.CountAsync(registration =>
                registration.EventId == _eventId));
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenCapacityIsReducedConcurrently_PersistsConsistentState()
    {
        var startGate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<RegistrationAttemptStatus> RegisterAfterStartAsync()
        {
            await startGate.Task;
            await using var context = CreateContext();
            var service = new RegistrationService(context, TimeProvider.System);
            return await service.TryRegisterAsync(GetOnlyUserId(), _eventId);
        }

        async Task ReduceCapacityAfterStartAsync()
        {
            await startGate.Task;
            await using var context = CreateContext();
            await using var transaction =
                await context.Database.BeginTransactionAsync();
            var eventItem = await EventWriteLock.LoadAsync(context, _eventId);

            Assert.IsNotNull(eventItem);
            eventItem!.Capacity = 1;

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        var registrationAttempt = RegisterAfterStartAsync();
        var capacityReduction = ReduceCapacityAfterStartAsync();
        startGate.SetResult(true);

        var registrationResult = await registrationAttempt;
        await capacityReduction;

        Assert.IsTrue(
            registrationResult is RegistrationAttemptStatus.Success or
                RegistrationAttemptStatus.Full);

        await using var verificationContext = CreateContext();
        var eventItem = await verificationContext.Events
            .SingleAsync(item => item.Id == _eventId);
        var registrationCount = await verificationContext.Registrations
            .CountAsync(registration => registration.EventId == _eventId);

        Assert.AreEqual(1, eventItem.Capacity);
        Assert.IsTrue(registrationCount is 0 or 1);
        Assert.IsLessThanOrEqualTo(eventItem.Capacity, registrationCount);

        await verificationContext.DisposeAsync();

        await using var restartedContext = CreateContext();
        var persistedEvent = await restartedContext.Events
            .AsNoTracking()
            .SingleAsync(item => item.Id == _eventId);
        var persistedRegistrationCount = await restartedContext.Registrations
            .CountAsync(registration => registration.EventId == _eventId);

        Assert.AreEqual(1, persistedEvent.Capacity);
        Assert.AreEqual(registrationCount, persistedRegistrationCount);
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenEventIsCancelledConcurrently_RespectsFinalLifecycleState()
    {
        var startGate = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<RegistrationAttemptStatus> RegisterAfterStartAsync()
        {
            await startGate.Task;
            await using var context = CreateContext();
            var service = new RegistrationService(context, TimeProvider.System);
            return await service.TryRegisterAsync(_participantId, _eventId);
        }

        async Task CancelAfterStartAsync()
        {
            await startGate.Task;
            await using var context = CreateContext();
            await using var transaction =
                await context.Database.BeginTransactionAsync();
            var eventItem = await EventWriteLock.LoadAsync(context, _eventId);

            Assert.IsNotNull(eventItem);
            eventItem!.Status = EventStatus.Cancelled;

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        var registrationAttempt = RegisterAfterStartAsync();
        var cancellation = CancelAfterStartAsync();
        startGate.SetResult(true);

        var registrationResult = await registrationAttempt;
        await cancellation;

        Assert.IsTrue(
            registrationResult is RegistrationAttemptStatus.Success or
                RegistrationAttemptStatus.Unavailable);

        await using var verificationContext = CreateContext();
        var eventItem = await verificationContext.Events
            .AsNoTracking()
            .SingleAsync(item => item.Id == _eventId);
        var registrationCount = await verificationContext.Registrations
            .CountAsync(registration => registration.EventId == _eventId);

        Assert.AreEqual(EventStatus.Cancelled, eventItem.Status);
        Assert.IsLessThanOrEqualTo(eventItem.Capacity, registrationCount);

        await using var restartedContext = CreateContext();
        var persistedEvent = await restartedContext.Events
            .AsNoTracking()
            .SingleAsync(item => item.Id == _eventId);
        var persistedRegistrationCount = await restartedContext.Registrations
            .CountAsync(registration => registration.EventId == _eventId);

        Assert.AreEqual(EventStatus.Cancelled, persistedEvent.Status);
        Assert.AreEqual(registrationCount, persistedRegistrationCount);
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenEventIsDraft_ReturnsUnavailable()
    {
        await using (var setupContext = CreateContext())
        {
            var eventItem = await setupContext.Events.SingleAsync(item => item.Id == _eventId);
            eventItem.Status = EventStatus.Draft;
            await setupContext.SaveChangesAsync();
        }

        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);

        var result = await service.TryRegisterAsync(GetOnlyUserId(), _eventId);

        Assert.AreEqual(RegistrationAttemptStatus.Unavailable, result);
        Assert.AreEqual(0, await context.Registrations.CountAsync());
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenEventHasStarted_ReturnsUnavailable()
    {
        await using (var setupContext = CreateContext())
        {
            var eventItem = await setupContext.Events.SingleAsync(item => item.Id == _eventId);
            eventItem.StartDateTime = DateTime.Now.AddMinutes(-1);
            eventItem.EndDateTime = DateTime.Now.AddHours(1);
            await setupContext.SaveChangesAsync();
        }

        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);

        var result = await service.TryRegisterAsync(GetOnlyUserId(), _eventId);

        Assert.AreEqual(RegistrationAttemptStatus.Unavailable, result);
        Assert.AreEqual(0, await context.Registrations.CountAsync());
    }

    [TestMethod]
    public async Task TryRegisterAsync_WhenEventDoesNotExist_ReturnsEventNotFound()
    {
        await using var context = CreateContext();
        var service = new RegistrationService(context, TimeProvider.System);

        var result = await service.TryRegisterAsync(GetOnlyUserId(), int.MaxValue);

        Assert.AreEqual(RegistrationAttemptStatus.EventNotFound, result);
    }

    private ApplicationDbContext CreateContext()
    {
        return SqlServerTestDatabase.CreateContext(_connectionString ??
            throw new InvalidOperationException("The test database connection is unavailable."));
    }

    private ApplicationUser CreateTestUser(string displayName)
    {
        var id = Guid.NewGuid().ToString("N");
        var email = $"{id}@example.test";
        _createdUserIds.Add(id);

        return new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            DisplayName = displayName
        };
    }

    private string GetOnlyUserId() => _participantId;
}
