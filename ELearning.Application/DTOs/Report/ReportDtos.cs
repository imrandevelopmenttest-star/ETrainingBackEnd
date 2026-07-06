namespace ELearning.Application.DTOs.Report;

public class ReportFilterDto
{
    public Guid? OrganizationId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class ComplianceDataDto
{
    public int TotalUsers { get; set; }
    public int CompliantUsers { get; set; }
    public int NonCompliantUsers { get; set; }
    public int CompliancePercentage { get; set; }
    public List<DepartmentComplianceDto> DepartmentBreakdown { get; set; } = new();
    public List<TrainingComplianceDto> TrainingBreakdown { get; set; } = new();
}

public class DepartmentComplianceDto
{
    public string DepartmentId { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalUsers { get; set; }
    public int CompliantUsers { get; set; }
    public int CompliancePercentage { get; set; }
}

public class TrainingComplianceDto
{
    public Guid TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public int AssignedCount { get; set; }
    public int CompletedCount { get; set; }
    public int InProgressCount { get; set; }
    public int FailedCount { get; set; }
    public decimal CompletionPercentage { get; set; }
}

public class TrainingStatsDto
{
    public int TotalTrainings { get; set; }
    public int ActiveTrainings { get; set; }
    public int TotalAttempts { get; set; }
    public decimal AverageScore { get; set; }
    public decimal PassRate { get; set; }
    public decimal CompletionRate { get; set; }
    public List<MonthlyTrendDto> MonthlyTrend { get; set; } = new();
}

public class MonthlyTrendDto
{
    public string Month { get; set; } = string.Empty;
    public int Completions { get; set; }
    public int Failures { get; set; }
    public decimal AverageScore { get; set; }
}

public class TopPerformerDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public int Completions { get; set; }
}

public class DashboardSummaryDto
{
    public int TotalUsers { get; set; }
    public int TotalTrainings { get; set; }
    public int ActiveTrainings { get; set; }
    public int TotalCompletions { get; set; }
    public decimal AverageScore { get; set; }
    public decimal PassRate { get; set; }
    public int CompliancePercentage { get; set; }
    public ComplianceDataDto ComplianceData { get; set; } = new();
    public TrainingStatsDto TrainingStats { get; set; } = new();
    public List<TopPerformerDto> TopPerformers { get; set; } = new();
}

// Detailed Report DTOs

public class UserCompletionDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public Guid TrainingId { get; set; }
    public string TrainingCode { get; set; } = string.Empty;
    public string TrainingTitle { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
    public decimal Score { get; set; }
    public bool IsPassed { get; set; }
    public int AttemptNumber { get; set; }
    public TimeSpan? Duration { get; set; }
}

public class TrainingAttemptDetailDto
{
    public Guid AttemptId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Score { get; set; }
    public bool? IsPassed { get; set; }
    public int AttemptNumber { get; set; }
}

public class RegisteredUserDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public int AssignedTrainings { get; set; }
    public int CompletedTrainings { get; set; }
}

public class CreatedTrainingDto
{
    public Guid TrainingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsMandatory { get; set; }
    public int AssignedCount { get; set; }
    public int CompletedCount { get; set; }
}

public class CreatedFolderDto
{
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public int TrainingCount { get; set; }
}

public class AssignmentDetailDto
{
    public Guid AssignmentId { get; set; }
    public string AssignmentType { get; set; } = string.Empty; // Training or Folder
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public Guid AssignedToUserId { get; set; }
    public string AssignedToUserName { get; set; } = string.Empty;
    public string AssignedToEmail { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public string AssignedByName { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? CompletedAt { get; set; }
}
