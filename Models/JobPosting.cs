using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobPortal.Models
{
    public enum JobStatus { Pending, Approved, Rejected }

    public class JobPosting
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        [Required, StringLength(200)]
        public string Company { get; set; }

        [StringLength(100)]
        public string Location { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Salary { get; set; }

        public string Category { get; set; }
        public string JobType { get; set; }

        public JobStatus Status { get; set; } = JobStatus.Pending;

        public DateTime PostedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }

        [ForeignKey("Employer")]
        public string EmployerId { get; set; }
        public virtual ApplicationUser Employer { get; set; }

        public string ReviewedByAdminId { get; set; }

        [StringLength(500)]
        public string AdminNote { get; set; }

        public virtual ICollection<JobApplication> Applications { get; set; }
    }

    public class JobApplication
    {
        public int Id { get; set; }
        public int JobPostingId { get; set; }
        public virtual JobPosting JobPosting { get; set; }

        public string ApplicantId { get; set; }
        public virtual ApplicationUser Applicant { get; set; }

        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
        public string CoverLetter { get; set; }
        public string ResumeUrl { get; set; }
    }

    public class ActivityLog
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string IpAddress { get; set; }
    }
}
