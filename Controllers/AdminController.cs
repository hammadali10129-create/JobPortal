using JobPortal.Data;
using JobPortal.Models;
using JobPortal.Models.ViewModels;
using JobPortal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/[controller]/[action]")]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;

        public AdminController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext db,
            IActivityLogService activityLog)
        {
            _adminService = adminService;
            _userManager = userManager;
            _db = db;
            _activityLog = activityLog;
        }

        // ── Dashboard ────────────────────────────────────────────────────────

        [HttpGet("/Admin/Dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var model = await _adminService.GetDashboardStatsAsync();
            return View(model);
        }

        // ── User Management ──────────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            var users = await _adminService.GetAllUsersAsync();
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var model = new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                IsActive = user.IsActive,
                Role = roles.FirstOrDefault(),
                Bio = user.Bio
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.Email;
            user.NormalizedEmail = model.Email.ToUpper();
            user.NormalizedUserName = model.Email.ToUpper();
            user.IsActive = model.IsActive;
            user.Bio = model.Bio;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var e in updateResult.Errors)
                    ModelState.AddModelError("", e.Description);
                return View(model);
            }

            // Update Role
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(model.Role))
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            var adminId = _userManager.GetUserId(User);
            await _activityLog.LogAsync(adminId, "EditUser", $"Edited user: {user.Email}");

            TempData["Success"] = "User updated successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string id)
        {
            var result = await _adminService.ToggleUserStatusAsync(id);
            var adminId = _userManager.GetUserId(User);
            await _activityLog.LogAsync(adminId, "ToggleStatus", $"Toggled status for user: {id}");
            TempData[result ? "Success" : "Error"] = result ? "User status updated." : "Failed to update status.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            if (id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Users));
            }

            var result = await _adminService.DeleteUserAsync(id);
            var adminId = _userManager.GetUserId(User);
            await _activityLog.LogAsync(adminId, "DeleteUser", $"Deleted user: {id}");
            TempData[result ? "Success" : "Error"] = result ? "User deleted." : "Failed to delete user.";
            return RedirectToAction(nameof(Users));
        }

        // ── Job Management ───────────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Jobs(string status = "Pending")
        {
            var query = _db.JobPostings
                .Include(j => j.Employer)
                .AsQueryable();

            if (Enum.TryParse<JobStatus>(status, out var statusEnum))
                query = query.Where(j => j.Status == statusEnum);

            var jobs = await query.OrderByDescending(j => j.PostedAt).ToListAsync();
            ViewBag.CurrentStatus = status;
            return View(jobs);
        }

        [HttpGet]
        public async Task<IActionResult> JobDetails(int id)
        {
            var job = await _db.JobPostings
                .Include(j => j.Employer)
                .Include(j => j.Applications).ThenInclude(a => a.Applicant)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null) return NotFound();
            return View(job);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveJob(int id)
        {
            var adminId = _userManager.GetUserId(User);
            var result = await _adminService.ApproveJobAsync(id, adminId);
            await _activityLog.LogAsync(adminId, "ApproveJob", $"Approved job posting ID: {id}");
            TempData[result ? "Success" : "Error"] = result ? "Job approved." : "Failed to approve job.";
            return RedirectToAction(nameof(Jobs));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectJob(int id, string note)
        {
            var adminId = _userManager.GetUserId(User);
            var result = await _adminService.RejectJobAsync(id, adminId, note);
            await _activityLog.LogAsync(adminId, "RejectJob", $"Rejected job posting ID: {id}. Note: {note}");
            TempData[result ? "Success" : "Error"] = result ? "Job rejected." : "Failed to reject job.";
            return RedirectToAction(nameof(Jobs));
        }

        // ── Activity Logs ────────────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> ActivityLogs(int page = 1)
        {
            int pageSize = 25;
            var total = await _db.ActivityLogs.CountAsync();
            var logs = await _db.ActivityLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
            return View(logs);
        }
    }
}
