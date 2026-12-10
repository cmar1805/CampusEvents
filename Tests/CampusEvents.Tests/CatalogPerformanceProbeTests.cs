using System.Diagnostics;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CampusEvents.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CatalogPerformanceProbeTests
{
    private const int EventCount = 500;
    private const int RegistrationsPerEvent = 4;
    private const int ParticipantCount = 200;
    private const int RequestCount = 10;

    private readonly List<int> _eventIds = new();
    private readonly List<string> _userIds = new();
    private string _connectionString = string.Empty;
    private int _categoryId;
    private CampusEventsWebApplicationFactory? _factory;
    private HttpClient? _client;
    private bool _databaseInitialized;

    public TestContext TestContext { get; set; } = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _connectionString = SqlServerTestDatabase.GetConnectionString();
        _factory = new CampusEventsWebApplicationFactory(_connectionString);
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        await using var context = SqlServerTestDatabase.CreateContext(_connectionString);
        await SqlServerTestDatabase.MigrateAsync(context);
        _databaseInitialized = true;

        var now = DateTime.Now;
        var organizer = CreateUser("Performance organizer");
        var participants = Enumerable.Range(0, ParticipantCount)
            .Select(index => CreateUser($"Performance participant {index}"))
            .ToArray();
        var category = new Category
        {
            Name = $"Catalog performance {Guid.NewGuid():N}"
        };

        context.Users.AddRange(participants.Prepend(organizer));
        context.Categories.Add(category);
        await context.SaveChangesAsync();
        _categoryId = category.Id;

        var events = Enumerable.Range(0, EventCount)
            .Select(index => new Event
            {
                Title = $"Catalog performance event {index:D3}",
                Description = "Synthetic event for the isolated performance probe.",
                Location = $"Performance hall {index % 10}",
                StartDateTime = now.AddDays(30).AddMinutes(index),
                EndDateTime = now.AddDays(30).AddMinutes(index).AddHours(1),
                Capacity = RegistrationsPerEvent + 1,
                Status = EventStatus.Published,
                CreatedAt = now,
                CategoryId = category.Id,
                OrganizerId = organizer.Id
            })
            .ToArray();

        context.Events.AddRange(events);
        await context.SaveChangesAsync();
        _eventIds.AddRange(events.Select(eventItem => eventItem.Id));

        var registrations = events.SelectMany((eventItem, eventIndex) =>
            Enumerable.Range(0, RegistrationsPerEvent)
                .Select(registrationIndex => new Registration
                {
                    EventId = eventItem.Id,
                    UserId = participants[
                        (eventIndex * RegistrationsPerEvent + registrationIndex) %
                        participants.Length].Id,
                    CreatedAt = now.AddMinutes(eventIndex)
                }));

        context.Registrations.AddRange(registrations);
        await context.SaveChangesAsync();

        Assert.AreEqual(
            EventCount * RegistrationsPerEvent,
            await context.Registrations.CountAsync(registration =>
                _eventIds.Contains(registration.EventId)));
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_databaseInitialized)
        {
            await using var context = SqlServerTestDatabase.CreateContext(_connectionString);
            await context.Registrations
                .Where(registration => _eventIds.Contains(registration.EventId))
                .ExecuteDeleteAsync();
            await context.Events
                .Where(eventItem => _eventIds.Contains(eventItem.Id))
                .ExecuteDeleteAsync();
            await context.Categories
                .Where(category => category.Id == _categoryId)
                .ExecuteDeleteAsync();
            await context.Users
                .Where(user => _userIds.Contains(user.Id))
                .ExecuteDeleteAsync();
        }

        _client?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    [TestCategory("Performance")]
    public async Task BrowseAndDetails_ReturnResponsesForRepresentativeDataset()
    {
        var browsePath = $"/Events?categoryId={_categoryId}&pageSize=10";
        var detailsPath = $"/Events/Details/{_eventIds[0]}";

        using (var browseWarmup = await _client!.GetAsync(browsePath))
        {
            Assert.AreEqual(System.Net.HttpStatusCode.OK, browseWarmup.StatusCode);
        }

        using (var detailsWarmup = await _client.GetAsync(detailsPath))
        {
            Assert.AreEqual(System.Net.HttpStatusCode.OK, detailsWarmup.StatusCode);
        }

        using (var browseResponse = await _client.GetAsync(browsePath))
        {
            var browseBody = await browseResponse.Content.ReadAsStringAsync();
            Assert.AreEqual(System.Net.HttpStatusCode.OK, browseResponse.StatusCode);
            Assert.AreEqual(10, CountRenderedEvents(browseBody));
            StringAssert.Contains(browseBody, "of 500 events.");
            StringAssert.Contains(browseBody, "Page 1 of 50");
        }

        var searchPath =
            $"/Events?categoryId={_categoryId}&search={Uri.EscapeDataString("event 250")}";
        using (var searchResponse = await _client.GetAsync(searchPath))
        {
            var searchBody = await searchResponse.Content.ReadAsStringAsync();
            Assert.AreEqual(System.Net.HttpStatusCode.OK, searchResponse.StatusCode);
            Assert.AreEqual(1, CountRenderedEvents(searchBody));
            StringAssert.Contains(searchBody, "Catalog performance event 250");
        }

        using (var pageResponse = await _client.GetAsync(
                   $"/Events?categoryId={_categoryId}&pageSize=25&page=2"))
        {
            var pageBody = await pageResponse.Content.ReadAsStringAsync();
            Assert.AreEqual(System.Net.HttpStatusCode.OK, pageResponse.StatusCode);
            Assert.AreEqual(25, CountRenderedEvents(pageBody));
            StringAssert.Contains(pageBody, "Page 2 of 20");
        }

        var browseMeasurements = await MeasureAsync(browsePath);
        var detailsMeasurements = await MeasureAsync(detailsPath);

        TestContext.WriteLine(
            $"Dataset: {EventCount} published events, " +
            $"{EventCount * RegistrationsPerEvent} current registrations.");
        TestContext.WriteLine(
            $"Browse: median {Percentile(browseMeasurements, 0.50):F1} ms, " +
            $"p95 {Percentile(browseMeasurements, 0.95):F1} ms.");
        TestContext.WriteLine(
            $"Details: median {Percentile(detailsMeasurements, 0.50):F1} ms, " +
            $"p95 {Percentile(detailsMeasurements, 0.95):F1} ms.");
    }

    private ApplicationUser CreateUser(string displayName)
    {
        var id = Guid.NewGuid().ToString("N");
        var email = $"{id}@example.test";
        _userIds.Add(id);

        return new ApplicationUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            DisplayName = displayName
        };
    }

    private async Task<double[]> MeasureAsync(string path)
    {
        var measurements = new double[RequestCount];
        for (var index = 0; index < measurements.Length; index++)
        {
            var stopwatch = Stopwatch.StartNew();
            using var response = await _client!.GetAsync(path);
            var body = await response.Content.ReadAsStringAsync();
            stopwatch.Stop();

            Assert.AreEqual(System.Net.HttpStatusCode.OK, response.StatusCode);
            StringAssert.Contains(body, "Catalog performance");
            measurements[index] = stopwatch.Elapsed.TotalMilliseconds;
        }

        return measurements;
    }

    private static int CountRenderedEvents(string body)
    {
        return Regex.Matches(body, "class=\"event-card\"").Count;
    }

    private static double Percentile(double[] values, double percentile)
    {
        var ordered = values.Order().ToArray();
        var index = (int)Math.Ceiling(percentile * ordered.Length) - 1;
        return ordered[Math.Clamp(index, 0, ordered.Length - 1)];
    }
}
