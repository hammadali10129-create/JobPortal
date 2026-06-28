using JobPortal.Data;
using JobPortal.Models;
using JobPortal.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Services
{
    // ── Activity Log Service ─────────────────────────────────────────────────
    public interface IActivityLogService
    {
        Task LogAsync(string userId, string action, string details, string ip = null);
        Task<List<ActivityLog>> GetRecentAsync(int count = 20);
    }

    public class ActivityLogService : IActivityLogService
    {
        private readonly ApplicationDbContext _db;
        public ActivityLogService(ApplicationDbContext db) => _db = db;

        public async Task LogAsync(string userId, string action, string details, string ip = null)
        {
            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Action = action,
                Details = details,
                IpAddress = ip,
                Timestamp = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        public async Task<List<ActivityLog>> GetRecentAsync(int count = 20)
            => await _db.ActivityLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.Timestamp)
                .Take(count)
                .ToListAsync();
    }

    // ── Admin Service ────────────────────────────────────────────────────────
    public interface IAdminService
    {
        Task<AdminDashboardViewModel> GetDashboardStatsAsync();
        Task<List<UserManagementViewModel>> GetAllUsersAsync();
        Task<bool> ToggleUserStatusAsync(string userId);
        Task<bool> DeleteUserAsync(string userId);
        Task<bool> ApproveJobAsync(int jobId, string adminId);
        Task<bool> RejectJobAsync(int jobId, string adminId, string note);
    }

    public class AdminService : IAdminService
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<AdminDashboardViewModel> GetDashboardStatsAsync()
        {
            var allUsers = await _db.Users.ToListAsync();
            var employers = await _userManager.GetUsersInRoleAsync("Employer");
            var jobSeekers = await _userManager.GetUsersInRoleAsync("JobSeeker");

            var today = DateTime.UtcNow.Date;
            var activeToday = await _db.ActivityLogs
                .Where(a => a.Timestamp >= today)
                .Select(a => a.UserId)
                .Distinct()
                .CountAsync();

            var jobs = await _db.JobPostings.ToListAsync();
            var recentActivity = await _db.ActivityLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.Timestamp)
                .Take(10)
                .ToListAsync();

            var pendingJobs = await _db.JobPostings
                .Include(j => j.Employer)
                .Where(j => j.Status == JobStatus.Pending)
                .OrderByDescending(j => j.PostedAt)
                .Take(5)
                .ToListAsync();

            var regByMonth = allUsers
                .GroupBy(u => u.CreatedAt.ToString("MMM yyyy"))
                .ToDictionary(g => g.Key, g => g.Count());

            var jobsByCategory = jobs
                .GroupBy(j => j.Category ?? "Other")
                .ToDictionary(g => g.Key, g => g.Count());

            return new AdminDashboardViewModel
            {
                TotalUsers = allUsers.Count,
                TotalEmployers = employers.Count,
                TotalJobSeekers = jobSeekers.Count,
                TotalJobs = jobs.Count,
                PendingJobs = jobs.Count(j => j.Status == JobStatus.Pending),
                ApprovedJobs = jobs.Count(j => j.Status == JobStatus.Approved),
                RejectedJobs = jobs.Count(j => j.Status == JobStatus.Rejected),
                TotalApplications = await _db.JobApplications.CountAsync(),
                ActiveUsersToday = activeToday,
                RecentActivity = recentActivity,
                RecentPendingJobs = pendingJobs,
                RegistrationsPerMonth = regByMonth,
                JobsByCategory = jobsByCategory
            };
        }

        public async Task<List<UserManagementViewModel>> GetAllUsersAsync()
        {
            var users = await _db.Users
                .Include(u => u.JobPostings)
                .Include(u => u.JobApplications)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var result = new List<UserManagementViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                result.Add(new UserManagementViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = roles.FirstOrDefault() ?? "Unknown",
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt,
                    JobCount = user.JobPostings?.Count ?? 0,
                    ApplicationCount = user.JobApplications?.Count ?? 0
                });
            }
            return result;
        }

        public async Task<bool> ToggleUserStatusAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;
            user.IsActive = !user.IsActive;
            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded;
        }

        public async Task<bool> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;
            var result = await _userManager.DeleteAsync(user);
            return result.Succeeded;
        }

        public async Task<bool> ApproveJobAsync(int jobId, string adminId)
        {
            var job = await _db.JobPostings.FindAsync(jobId);
            if (job == null) return false;
            job.Status = JobStatus.Approved;
            job.ReviewedAt = DateTime.UtcNow;
            job.ReviewedByAdminId = adminId;
            job.AdminNote = null;
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RejectJobAsync(int jobId, string adminId, string note)
        {
            var job = await _db.JobPostings.FindAsync(jobId);
            if (job == null) return false;
            job.Status = JobStatus.Rejected;
            job.ReviewedAt = DateTime.UtcNow;
            job.ReviewedByAdminId = adminId;
            job.AdminNote = note;
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
