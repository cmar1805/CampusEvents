using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.Services;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminController : Controller
{
    private const int DefaultPageSize = 10;
    private static readonly int[] AllowedPageSizes = { 10, 25, 50 };

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AdminController(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Events(int? page, int? pageSize)
    {
        if (Request.Query.ContainsKey(nameof(pageSize)) &&
            (!pageSize.HasValue || !AllowedPageSizes.Contains(pageSize.Value)))
        {
            return BadRequest();
        }

        var currentPageSize = pageSize.GetValueOrDefault(DefaultPageSize);
        var query = _context.Events.AsNoTracking();
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)currentPageSize);
        var currentPage = Math.Max(page.GetValueOrDefault(1), 1);

        if (totalPages > 0)
        {
            currentPage = Math.Min(currentPage, totalPages);
        }
        else
        {
            currentPage = 1;
        }

        var events = await query
            .Include(eventItem => eventItem.Category)
            .Include(eventItem => eventItem.Organizer)
            .OrderBy(eventItem => eventItem.StartDateTime)
            .ThenBy(eventItem => eventItem.Id)
            .Skip((currentPage - 1) * currentPageSize)
            .Take(currentPageSize)
            .ToListAsync();

        return View(new AdminEventsViewModel
        {
            Events = events,
            CurrentPage = currentPage,
            PageSize = currentPageSize,
            PageSizeOptions = AllowedPageSizes,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelEvent(int id, int? page, int? pageSize)
    {
        if (pageSize.HasValue && !AllowedPageSizes.Contains(pageSize.Value))
        {
            return BadRequest();
        }

        var returnRoute = new
        {
            page = Math.Max(page.GetValueOrDefault(1), 1),
            pageSize = pageSize.GetValueOrDefault(DefaultPageSize)
        };

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var eventItem = await EventWriteLock.LoadAsync(_context, id);

        if (eventItem is null)
        {
            await transaction.RollbackAsync();
            return NotFound();
        }

        if (eventItem.Status != EventStatus.Published)
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Only a Published Event can be cancelled.";
            return RedirectToAction(nameof(Events), returnRoute);
        }

        if (eventItem.StartDateTime <= _timeProvider.GetLocalNow().DateTime)
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "A Published Event can be cancelled only before it starts.";
            return RedirectToAction(nameof(Events), returnRoute);
        }

        eventItem.Status = EventStatus.Cancelled;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["StatusMessage"] = $"{eventItem.Title} was cancelled by an Administrator.";
        return RedirectToAction(nameof(Events), returnRoute);
    }
}
