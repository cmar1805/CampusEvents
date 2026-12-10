using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.RegularExpressions;

namespace CampusEvents.Tests;

[TestClass]
[DoNotParallelize]
public sealed class AuthorizationIntegrationTests
{
    private static readonly string[] RequiredRoles =
    {
        RoleNames.Administrator,
        RoleNames.Organizer
    };

    private readonly List<string> _userIds = new();
    private string _connectionString = string.Empty;
    private string _participantId = string.Empty;
    private string _otherParticipantId = string.Empty;
    private string _ownerOrganizerId = string.Empty;
    private string _foreignOrganizerId = string.Empty;
    private string _administratorId = string.Empty;
    private int _categoryId;
    private int _eventId;
    private CampusEventsWebApplicationFactory? _factory;
    private HttpClient? _client;
    private bool _databaseInitialized;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connectionString = SqlServerTestDatabase.GetConnectionString();
        _factory = CreateFactory();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        await using var context = SqlServerTestDatabase.CreateContext(_connectionString);
        await SqlServerTestDatabase.MigrateAsync(context);
        _databaseInitialized = true;

        using var scope = _factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in RequiredRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                Assert.IsTrue(
                    roleResult.Succeeded,
                    string.Join("; ", roleResult.Errors.Select(error => error.Description)));
            }
        }

        _participantId = await CreateUserAsync(userManager, "Test Participant");
        _otherParticipantId = await CreateUserAsync(userManager, "Other Test Participant");
        _ownerOrganizerId = await CreateUserAsync(
            userManager,
            "Test Owner Organizer",
            RoleNames.Organizer);
        _foreignOrganizerId = await CreateUserAsync(
            userManager,
            "Test Foreign Organizer",
            RoleNames.Organizer);
        _administratorId = await CreateUserAsync(
            userManager,
            "Test Administrator",
            RoleNames.Administrator);

        var now = DateTime.Now;
        var category = new Category
        {
            Name = $"HTTP authorization test {Guid.NewGuid():N}"
        };
        context.Categories.Add(category);
        await context.SaveChangesAsync();
        _categoryId = category.Id;

        var eventItem = new Event
        {
            Title = $"HTTP authorization test {Guid.NewGuid():N}",
            Description = "Temporary event for HTTP authorization tests.",
            Location = "Test location",
            StartDateTime = now.AddDays(7),
            EndDateTime = now.AddDays(7).AddHours(1),
            Capacity = 10,
            Status = EventStatus.Published,
            CreatedAt = now,
            CategoryId = category.Id,
            OrganizerId = _ownerOrganizerId
        };
        context.Events.Add(eventItem);
        await context.SaveChangesAsync();
        _eventId = eventItem.Id;
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (!_databaseInitialized)
        {
            _client?.Dispose();
            _factory?.Dispose();
            return;
        }

        await using var context = SqlServerTestDatabase.CreateContext(_connectionString);
        await context.Registrations
            .Where(registration =>
                registration.EventId == _eventId || _userIds.Contains(registration.UserId))
            .ExecuteDeleteAsync();
        await context.Events
            .Where(eventItem => eventItem.Id == _eventId)
            .ExecuteDeleteAsync();
        await context.Categories
            .Where(category => category.Id == _categoryId)
            .ExecuteDeleteAsync();

        if (_factory is not null)
        {
            using var scope = _factory.Services.CreateScope();
            var userManager =
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var userId in _userIds)
            {
                var user = await userManager.FindByIdAsync(userId);
                if (user is not null)
                {
                    var result = await userManager.DeleteAsync(user);
                    Assert.IsTrue(
                        result.Succeeded,
                        string.Join("; ", result.Errors.Select(error => error.Description)));
                }
            }
        }

        _client?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    public async Task RoleProtectedRoutes_AllowOnlyTheirRequiredRoles()
    {
        using var anonymousAdmin = await _client!.GetAsync("/Admin");
        using var participantAdmin = await GetAsUserAsync(
            "/Admin",
            _participantId);
        using var organizerAdmin = await GetAsUserAsync(
            "/Admin",
            _ownerOrganizerId,
            RoleNames.Organizer);
        using var allowedAdmin = await GetAsUserAsync(
            "/Admin",
            _administratorId,
            RoleNames.Administrator);
        using var allowedOrganizer = await GetAsUserAsync(
            "/Events/Manage",
            _ownerOrganizerId,
            RoleNames.Organizer);
        using var administratorManage = await GetAsUserAsync(
            "/Events/Manage",
            _administratorId,
            RoleNames.Administrator);
        using var participantManage = await GetAsUserAsync(
            "/Events/Manage",
            _participantId);

        Assert.AreEqual(HttpStatusCode.Unauthorized, anonymousAdmin.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, participantAdmin.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, organizerAdmin.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, allowedAdmin.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, allowedOrganizer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, administratorManage.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, participantManage.StatusCode);
    }

    [TestMethod]
    public async Task OrganizerRegistrationRoster_EnforcesOwnerAndDualRoleException()
    {
        var path = $"/Events/Registrations/{_eventId}";
        using var owner = await GetAsUserAsync(
            path,
            _ownerOrganizerId,
            RoleNames.Organizer);
        using var foreignOrganizer = await GetAsUserAsync(
            path,
            _foreignOrganizerId,
            RoleNames.Organizer);
        using var administratorOnly = await GetAsUserAsync(
            path,
            _administratorId,
            RoleNames.Administrator);
        using var administratorAndOrganizer = await GetAsUserAsync(
            path,
            _administratorId,
            RoleNames.Administrator,
            RoleNames.Organizer);

        Assert.AreEqual(HttpStatusCode.OK, owner.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, foreignOrganizer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, administratorOnly.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, administratorAndOrganizer.StatusCode);
    }

    [TestMethod]
    public async Task OrganizerCanEditOnlyOwnedEvents()
    {
        var path = $"/Events/Edit/{_eventId}";
        using var owner = await GetAsUserAsync(
            path,
            _ownerOrganizerId,
            RoleNames.Organizer);
        using var foreignOrganizer = await GetAsUserAsync(
            path,
            _foreignOrganizerId,
            RoleNames.Organizer);
        using var administrator = await GetAsUserAsync(
            path,
            _administratorId,
            RoleNames.Administrator,
            RoleNames.Organizer);

        Assert.AreEqual(HttpStatusCode.OK, owner.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, foreignOrganizer.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, administrator.StatusCode);
    }

    [TestMethod]
    public async Task ParticipantsCanCancelOnlyTheirOwnRegistrations()
    {
        int participantRegistrationId;
        int otherParticipantRegistrationId;
        await using (var context = SqlServerTestDatabase.CreateContext(_connectionString))
        {
            var registrations = new[]
            {
                new Registration
                {
                    UserId = _participantId,
                    EventId = _eventId,
                    CreatedAt = DateTime.Now
                },
                new Registration
                {
                    UserId = _otherParticipantId,
                    EventId = _eventId,
                    CreatedAt = DateTime.Now
                }
            };
            context.Registrations.AddRange(registrations);
            await context.SaveChangesAsync();
            participantRegistrationId = registrations[0].Id;
            otherParticipantRegistrationId = registrations[1].Id;
        }

        var otherParticipantToken = await GetAntiforgeryTokenAsync(_otherParticipantId);
        using (var deniedResponse = await PostAsUserAsync(
                   $"/Registrations/Cancel?id={participantRegistrationId}",
                   _otherParticipantId,
                   otherParticipantToken))
        {
            Assert.AreEqual(HttpStatusCode.NotFound, deniedResponse.StatusCode);
        }

        await using (var context = SqlServerTestDatabase.CreateContext(_connectionString))
        {
            Assert.IsTrue(await context.Registrations.AnyAsync(registration =>
                registration.Id == participantRegistrationId &&
                registration.UserId == _participantId));
        }

        var participantToken = await GetAntiforgeryTokenAsync(_participantId);
        using (var ownerResponse = await PostAsUserAsync(
                   $"/Registrations/Cancel?id={participantRegistrationId}",
                   _participantId,
                   participantToken))
        {
            Assert.AreEqual(HttpStatusCode.Found, ownerResponse.StatusCode);
        }

        await using var verificationContext =
            SqlServerTestDatabase.CreateContext(_connectionString);
        Assert.IsFalse(await verificationContext.Registrations.AnyAsync(registration =>
            registration.Id == participantRegistrationId));
        Assert.IsTrue(await verificationContext.Registrations.AnyAsync(registration =>
            registration.Id == otherParticipantRegistrationId &&
            registration.UserId == _otherParticipantId));
    }

    [TestMethod]
    public async Task UnauthorizedEventCancellation_DoesNotChangePersistedStatus()
    {
        using var response = await PostAsUserAsync(
            $"/Events/Cancel?id={_eventId}",
            _participantId);
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

        await using var context = SqlServerTestDatabase.CreateContext(_connectionString);
        var eventItem = await context.Events
            .AsNoTracking()
            .SingleAsync(item => item.Id == _eventId);

        Assert.AreEqual(EventStatus.Published, eventItem.Status);
    }

    [TestMethod]
    public async Task UnexpectedException_ReturnsGenericServerErrorWithoutExceptionDetails()
    {
        using var response = await _client!.GetAsync("/__test/unexpected-error");
        var body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        StringAssert.Contains(body, "We could not complete your request.");
        Assert.IsFalse(body.Contains(
            "test-only-sensitive-exception-detail",
            StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task PublishedEvent_RemainsAvailableAfterApplicationHostRestart()
    {
        var path = $"/Events/Details/{_eventId}";
        using (var firstResponse = await _client!.GetAsync(path))
        {
            Assert.AreEqual(HttpStatusCode.OK, firstResponse.StatusCode);
            StringAssert.Contains(
                await firstResponse.Content.ReadAsStringAsync(),
                "HTTP authorization test");
        }

        _client.Dispose();
        _factory!.Dispose();

        _factory = CreateFactory();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        using var restartedResponse = await _client.GetAsync(path);
        var restartedBody = await restartedResponse.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, restartedResponse.StatusCode);
        StringAssert.Contains(restartedBody, "HTTP authorization test");
    }

    private CampusEventsWebApplicationFactory CreateFactory()
    {
        return new CampusEventsWebApplicationFactory(_connectionString);
    }

    private async Task<string> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string displayName,
        params string[] roles)
    {
        var id = Guid.NewGuid().ToString("N");
        _userIds.Add(id);
        var email = $"{id}@example.test";
        var user = new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            DisplayName = displayName
        };

        var createResult = await userManager.CreateAsync(
            user,
            $"TestPassword-{Guid.NewGuid():N}a1A");
        Assert.IsTrue(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(error => error.Description)));

        foreach (var role in roles)
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            Assert.IsTrue(
                roleResult.Succeeded,
                string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }

        return user.Id;
    }

    private async Task<HttpResponseMessage> GetAsUserAsync(
        string path,
        string userId,
        params string[] roles)
    {
        using var request = CreateUserRequest(HttpMethod.Get, path, userId, roles);
        return await _client!.SendAsync(request);
    }

    private async Task<HttpResponseMessage> PostAsUserAsync(
        string path,
        string userId,
        string? antiforgeryToken = null,
        params string[] roles)
    {
        using var request = CreateUserRequest(HttpMethod.Post, path, userId, roles);
        if (antiforgeryToken is not null)
        {
            request.Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>(
                    "__RequestVerificationToken",
                    antiforgeryToken)
            });
        }

        return await _client!.SendAsync(request);
    }

    private async Task<string> GetAntiforgeryTokenAsync(string userId)
    {
        using var response = await GetAsUserAsync("/Registrations/Mine", userId);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        var tokenMatch = Regex.Match(
            body,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase);

        Assert.IsTrue(tokenMatch.Success, "The page did not render an antiforgery token.");
        return WebUtility.HtmlDecode(tokenMatch.Groups[1].Value);
    }

    private static HttpRequestMessage CreateUserRequest(
        HttpMethod method,
        string path,
        string userId,
        string[] roles)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, userId);
        if (roles.Length > 0)
        {
            request.Headers.Add(
                TestAuthenticationHandler.RolesHeader,
                string.Join(',', roles));
        }

        return request;
    }
}
