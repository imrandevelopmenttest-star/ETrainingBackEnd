using ELearning.Application.DTOs.Report;
using ELearning.Core.Enums;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public interface IReportingService
{
    Task<ComplianceDataDto> GetComplianceDataAsync(ReportFilterDto filter);
    Task<TrainingStatsDto> GetTrainingStatsAsync(ReportFilterDto filter);
    Task<List<TopPerformerDto>> GetTopPerformersAsync(ReportFilterDto filter, int limit = 10);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(ReportFilterDto filter);
    Task<List<OrganizationOptionDto>> GetOrganizationsAsync();

    // Detailed reports
    Task<List<UserCompletionDto>> GetUserCompletionsAsync(ReportFilterDto filter);
    Task<List<TrainingAttemptDetailDto>> GetTrainingAttemptsAsync(ReportFilterDto filter);
    Task<List<RegisteredUserDto>> GetRegisteredUsersAsync(ReportFilterDto filter);
    Task<List<CreatedTrainingDto>> GetCreatedTrainingsAsync(ReportFilterDto filter);
    Task<List<CreatedFolderDto>> GetCreatedFoldersAsync(ReportFilterDto filter);
    Task<List<AssignmentDetailDto>> GetAssignmentsAsync(ReportFilterDto filter);
}

public class OrganizationOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}

public class ReportingService : IReportingService
{
    private readonly AppDbContext _context;

    public ReportingService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<OrganizationOptionDto>> GetOrganizationsAsync()
    {
        var organizations = await _context.Organizations
            .Where(o => o.IsActive)
            .OrderBy(o => o.Name)
            .Select(o => new OrganizationOptionDto
            {
                Id = o.Id,
                Name = o.Name,
                LogoUrl = o.LogoUrl
            })
            .ToListAsync();

        return organizations;
    }

    public async Task<ComplianceDataDto> GetComplianceDataAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1); // Include the entire end day

        // Get users query based on organization
        var usersQuery = _context.Users.AsQueryable();
        if (organizationId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.OrganizationId == organizationId.Value);
        }

        var totalUsers = await usersQuery.CountAsync();

        // Get user trainings with results
        var userTrainingsQuery = _context.UserTrainings
            .Include(ut => ut.User)
            .Include(ut => ut.Training)
            .Include(ut => ut.TrainingAttempts)
                .ThenInclude(ta => ta.TrainingResult)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            userTrainingsQuery = userTrainingsQuery.Where(ut => ut.User.OrganizationId == organizationId.Value);
        }

        // Apply date filter to attempts
        if (fromDate.HasValue || toDate.HasValue)
        {
            userTrainingsQuery = userTrainingsQuery.Where(ut =>
                ut.TrainingAttempts.Any(ta =>
                    ta.CompletedAt.HasValue &&
                    (!fromDate.HasValue || ta.CompletedAt >= fromDate.Value) &&
                    (!toDate.HasValue || ta.CompletedAt < toDate.Value)
                )
            );
        }

        var userTrainings = await userTrainingsQuery.ToListAsync();

        // Filter attempts by date range in memory
        if (fromDate.HasValue || toDate.HasValue)
        {
            foreach (var ut in userTrainings)
            {
                ut.TrainingAttempts = ut.TrainingAttempts
                    .Where(ta =>
                        ta.CompletedAt.HasValue &&
                        (!fromDate.HasValue || ta.CompletedAt >= fromDate.Value) &&
                        (!toDate.HasValue || ta.CompletedAt < toDate.Value))
                    .ToList();
            }
        }

        // Calculate compliant users (users who have passed all mandatory trainings)
        var mandatoryTrainingsQuery = _context.Trainings.Where(t => t.IsMandatory && t.IsActive);
        if (organizationId.HasValue)
        {
            mandatoryTrainingsQuery = mandatoryTrainingsQuery.Where(t => t.OrganizationId == organizationId.Value || t.OrganizationId == null);
        }
        var mandatoryTrainingIds = await mandatoryTrainingsQuery.Select(t => t.Id).ToListAsync();

        // Group by user to check compliance
        var userComplianceMap = new Dictionary<Guid, bool>();
        var userIds = await usersQuery.Select(u => u.Id).ToListAsync();

        foreach (var userId in userIds)
        {
            var userAssignments = userTrainings.Where(ut => ut.UserId == userId).ToList();

            // Check if user has passed all assigned mandatory trainings
            var assignedMandatory = userAssignments.Where(ut => mandatoryTrainingIds.Contains(ut.TrainingId)).ToList();

            if (assignedMandatory.Count == 0)
            {
                // No mandatory trainings assigned - consider compliant
                userComplianceMap[userId] = true;
            }
            else
            {
                // Check if all mandatory trainings are passed
                var allPassed = assignedMandatory.All(ut =>
                    ut.TrainingAttempts.Any(ta => ta.TrainingResult?.IsPassed == true));
                userComplianceMap[userId] = allPassed;
            }
        }

        var compliantUsers = userComplianceMap.Count(kv => kv.Value);
        var nonCompliantUsers = totalUsers - compliantUsers;
        var compliancePercentage = totalUsers > 0 ? (int)Math.Round((decimal)compliantUsers / totalUsers * 100) : 0;

        // Training breakdown
        var trainingsQuery = _context.Trainings.Where(t => t.IsActive);
        if (organizationId.HasValue)
        {
            trainingsQuery = trainingsQuery.Where(t => t.OrganizationId == organizationId.Value || t.OrganizationId == null);
        }
        var trainings = await trainingsQuery.ToListAsync();

        var trainingBreakdown = new List<TrainingComplianceDto>();
        foreach (var training in trainings)
        {
            var trainingAssignments = userTrainings.Where(ut => ut.TrainingId == training.Id).ToList();
            var assignedCount = trainingAssignments.Count;

            var completedCount = trainingAssignments.Count(ut =>
                ut.TrainingAttempts.Any(ta => ta.TrainingResult?.IsPassed == true));

            var inProgressCount = trainingAssignments.Count(ut =>
                ut.Status == AssignmentStatus.InProgress &&
                !ut.TrainingAttempts.Any(ta => ta.TrainingResult?.IsPassed == true));

            var failedCount = trainingAssignments.Count(ut =>
                ut.TrainingAttempts.Any(ta => ta.TrainingResult?.IsPassed == false) &&
                !ut.TrainingAttempts.Any(ta => ta.TrainingResult?.IsPassed == true));

            var completionPercentage = assignedCount > 0
                ? Math.Round((decimal)completedCount / assignedCount * 100, 1)
                : 0;

            trainingBreakdown.Add(new TrainingComplianceDto
            {
                TrainingId = training.Id,
                TrainingTitle = training.Title,
                AssignedCount = assignedCount,
                CompletedCount = completedCount,
                InProgressCount = inProgressCount,
                FailedCount = failedCount,
                CompletionPercentage = completionPercentage
            });
        }

        // Department breakdown (using organization as department for now)
        // In a full implementation, you might have a Department entity
        var departmentBreakdown = new List<DepartmentComplianceDto>();

        if (organizationId.HasValue)
        {
            var org = await _context.Organizations.FindAsync(organizationId.Value);
            if (org != null)
            {
                departmentBreakdown.Add(new DepartmentComplianceDto
                {
                    DepartmentId = org.Id.ToString(),
                    DepartmentName = org.Name,
                    TotalUsers = totalUsers,
                    CompliantUsers = compliantUsers,
                    CompliancePercentage = compliancePercentage
                });
            }
        }
        else
        {
            // Group by organization for SuperAdmin
            var organizations = await _context.Organizations.ToListAsync();
            foreach (var org in organizations)
            {
                var orgUsers = await _context.Users.Where(u => u.OrganizationId == org.Id).CountAsync();
                var orgUserIds = await _context.Users.Where(u => u.OrganizationId == org.Id).Select(u => u.Id).ToListAsync();
                var orgCompliant = orgUserIds.Count(uid => userComplianceMap.ContainsKey(uid) && userComplianceMap[uid]);
                var orgPercentage = orgUsers > 0 ? (int)Math.Round((decimal)orgCompliant / orgUsers * 100) : 0;

                departmentBreakdown.Add(new DepartmentComplianceDto
                {
                    DepartmentId = org.Id.ToString(),
                    DepartmentName = org.Name,
                    TotalUsers = orgUsers,
                    CompliantUsers = orgCompliant,
                    CompliancePercentage = orgPercentage
                });
            }
        }

        return new ComplianceDataDto
        {
            TotalUsers = totalUsers,
            CompliantUsers = compliantUsers,
            NonCompliantUsers = nonCompliantUsers,
            CompliancePercentage = compliancePercentage,
            DepartmentBreakdown = departmentBreakdown,
            TrainingBreakdown = trainingBreakdown.OrderByDescending(t => t.AssignedCount).Take(10).ToList()
        };
    }

    public async Task<TrainingStatsDto> GetTrainingStatsAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        // Get trainings
        var trainingsQuery = _context.Trainings.AsQueryable();
        if (organizationId.HasValue)
        {
            trainingsQuery = trainingsQuery.Where(t => t.OrganizationId == organizationId.Value || t.OrganizationId == null);
        }

        var totalTrainings = await trainingsQuery.CountAsync();
        var activeTrainings = await trainingsQuery.Where(t => t.IsActive).CountAsync();

        // Get attempts
        var attemptsQuery = _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.User)
            .Include(ta => ta.TrainingResult)
            .Where(ta => ta.Status == AttemptStatus.Completed)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.UserTraining.User.OrganizationId == organizationId.Value);
        }

        // Apply date filter
        if (fromDate.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.CompletedAt >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.CompletedAt < toDate.Value);
        }

        var attempts = await attemptsQuery.ToListAsync();
        var totalAttempts = attempts.Count;

        // Calculate scores
        var resultsWithScores = attempts
            .Where(a => a.TrainingResult != null)
            .Select(a => a.TrainingResult!)
            .ToList();

        var averageScore = resultsWithScores.Any()
            ? Math.Round(resultsWithScores.Average(r => r.Score), 1)
            : 0;

        var passedCount = resultsWithScores.Count(r => r.IsPassed);
        var passRate = resultsWithScores.Any()
            ? Math.Round((decimal)passedCount / resultsWithScores.Count * 100, 1)
            : 0;

        // Calculate completion rate
        var userTrainingsQuery = _context.UserTrainings.AsQueryable();
        if (organizationId.HasValue)
        {
            userTrainingsQuery = userTrainingsQuery.Where(ut => ut.User.OrganizationId == organizationId.Value);
        }
        var totalAssignments = await userTrainingsQuery.CountAsync();
        var completedAssignments = await userTrainingsQuery
            .Where(ut => ut.Status == AssignmentStatus.Passed)
            .CountAsync();
        var completionRate = totalAssignments > 0
            ? Math.Round((decimal)completedAssignments / totalAssignments * 100, 1)
            : 0;

        // Monthly trend (based on date range or last 6 months)
        var trendStartDate = fromDate ?? DateTime.UtcNow.AddMonths(-6);
        var trendEndDate = toDate ?? DateTime.UtcNow;
        var monthlyData = attempts
            .Where(a => a.CompletedAt.HasValue)
            .GroupBy(a => new { a.CompletedAt!.Value.Year, a.CompletedAt!.Value.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Completions = g.Count(a => a.TrainingResult?.IsPassed == true),
                Failures = g.Count(a => a.TrainingResult?.IsPassed == false),
                AvgScore = g.Where(a => a.TrainingResult != null).Any()
                    ? g.Where(a => a.TrainingResult != null).Average(a => a.TrainingResult!.Score)
                    : 0
            })
            .OrderBy(m => m.Year)
            .ThenBy(m => m.Month)
            .ToList();

        var monthlyTrend = new List<MonthlyTrendDto>();
        for (int i = 5; i >= 0; i--)
        {
            var date = DateTime.UtcNow.AddMonths(-i);
            var monthData = monthlyData.FirstOrDefault(m => m.Year == date.Year && m.Month == date.Month);

            monthlyTrend.Add(new MonthlyTrendDto
            {
                Month = date.ToString("MMM"),
                Completions = monthData?.Completions ?? 0,
                Failures = monthData?.Failures ?? 0,
                AverageScore = Math.Round(monthData?.AvgScore ?? 0, 1)
            });
        }

        return new TrainingStatsDto
        {
            TotalTrainings = totalTrainings,
            ActiveTrainings = activeTrainings,
            TotalAttempts = totalAttempts,
            AverageScore = averageScore,
            PassRate = passRate,
            CompletionRate = completionRate,
            MonthlyTrend = monthlyTrend
        };
    }

    public async Task<List<TopPerformerDto>> GetTopPerformersAsync(ReportFilterDto filter, int limit = 10)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var attemptsQuery = _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.User)
            .Include(ta => ta.TrainingResult)
            .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.UserTraining.User.OrganizationId == organizationId.Value);
        }

        // Apply date filter
        if (fromDate.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.CompletedAt >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            attemptsQuery = attemptsQuery.Where(ta => ta.CompletedAt < toDate.Value);
        }

        var attempts = await attemptsQuery.ToListAsync();

        var performers = attempts
            .GroupBy(a => new { a.UserTraining.UserId, a.UserTraining.User.FullName })
            .Select(g => new TopPerformerDto
            {
                UserId = g.Key.UserId,
                UserName = g.Key.FullName,
                Completions = g.Count(a => a.TrainingResult?.IsPassed == true),
                Score = Math.Round(g.Average(a => a.TrainingResult?.Score ?? 0), 0)
            })
            .Where(p => p.Completions > 0)
            .OrderByDescending(p => p.Score)
            .ThenByDescending(p => p.Completions)
            .Take(limit)
            .ToList();

        return performers;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        // Run queries sequentially (DbContext is not thread-safe)
        var totalUsers = await _context.Users
            .AsNoTracking()
            .Where(u => !organizationId.HasValue || u.OrganizationId == organizationId.Value)
            .CountAsync();

        var totalTrainings = await _context.Trainings
            .AsNoTracking()
            .Where(t => !organizationId.HasValue || t.OrganizationId == organizationId.Value || t.OrganizationId == null)
            .CountAsync();

        var activeTrainings = await _context.Trainings
            .AsNoTracking()
            .Where(t => !organizationId.HasValue || t.OrganizationId == organizationId.Value || t.OrganizationId == null)
            .Where(t => t.IsActive)
            .CountAsync();

        var totalAssignments = await _context.UserTrainings
            .AsNoTracking()
            .Where(ut => !organizationId.HasValue || ut.User.OrganizationId == organizationId.Value)
            .CountAsync();

        var completedAssignments = await _context.UserTrainings
            .AsNoTracking()
            .Where(ut => !organizationId.HasValue || ut.User.OrganizationId == organizationId.Value)
            .Where(ut => ut.Status == AssignmentStatus.Passed || ut.Status == AssignmentStatus.Completed)
            .CountAsync();

        // Get attempt stats
        var attemptsQuery = _context.TrainingAttempts
            .AsNoTracking()
            .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
            .Where(ta => !organizationId.HasValue || ta.UserTraining.User.OrganizationId == organizationId.Value)
            .Where(ta => !fromDate.HasValue || ta.CompletedAt >= fromDate.Value)
            .Where(ta => !toDate.HasValue || ta.CompletedAt < toDate.Value);

        var totalAttempts = await attemptsQuery.CountAsync();
        var passedCount = await attemptsQuery.Where(ta => ta.TrainingResult!.IsPassed).CountAsync();
        var avgScoreRaw = await attemptsQuery
            .Select(ta => (double?)ta.TrainingResult!.Score)
            .AverageAsync();

        // Get top performers data
        var topPerformersData = await attemptsQuery
            .Where(ta => ta.TrainingResult!.IsPassed)
            .Select(ta => new { ta.UserTraining.UserId, ta.UserTraining.User.FullName, ta.TrainingResult!.Score })
            .ToListAsync();

        // Get monthly trend data (last 6 months)
        var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);
        var monthlyData = await _context.TrainingAttempts
            .AsNoTracking()
            .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
            .Where(ta => !organizationId.HasValue || ta.UserTraining.User.OrganizationId == organizationId.Value)
            .Where(ta => ta.CompletedAt >= sixMonthsAgo)
            .Select(ta => new { ta.CompletedAt, ta.TrainingResult!.IsPassed })
            .ToListAsync();

        var monthlyTrend = monthlyData
            .Where(m => m.CompletedAt.HasValue)
            .GroupBy(m => new { m.CompletedAt!.Value.Year, m.CompletedAt!.Value.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g => new MonthlyTrendDto
            {
                Month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                Completions = g.Count(x => x.IsPassed),
                Failures = g.Count(x => !x.IsPassed)
            })
            .ToList();

        var averageScore = avgScoreRaw.HasValue ? Math.Round((decimal)avgScoreRaw.Value, 1) : 0m;
        var passRate = totalAttempts > 0 ? Math.Round((decimal)passedCount / totalAttempts * 100, 1) : 0m;
        var completionRate = totalAssignments > 0 ? Math.Round((decimal)completedAssignments / totalAssignments * 100, 1) : 0m;
        var compliancePercentage = (int)completionRate;

        // Calculate top performers in memory
        var topPerformers = topPerformersData
            .GroupBy(x => new { x.UserId, x.FullName })
            .Select(g => new TopPerformerDto
            {
                UserId = g.Key.UserId,
                UserName = g.Key.FullName,
                Completions = g.Count(),
                Score = Math.Round(g.Average(x => (decimal)x.Score), 0)
            })
            .OrderByDescending(p => p.Score)
            .ThenByDescending(p => p.Completions)
            .Take(5)
            .ToList();

        var trainingStats = new TrainingStatsDto
        {
            TotalTrainings = totalTrainings,
            ActiveTrainings = activeTrainings,
            TotalAttempts = totalAttempts,
            AverageScore = averageScore,
            PassRate = passRate,
            CompletionRate = completionRate,
            MonthlyTrend = monthlyTrend
        };

        var complianceData = new ComplianceDataDto
        {
            TotalUsers = totalUsers,
            CompliantUsers = completedAssignments,
            NonCompliantUsers = totalUsers - completedAssignments,
            CompliancePercentage = compliancePercentage,
            TrainingBreakdown = new List<TrainingComplianceDto>()
        };

        return new DashboardSummaryDto
        {
            TotalUsers = totalUsers,
            TotalTrainings = totalTrainings,
            ActiveTrainings = activeTrainings,
            TotalCompletions = totalAttempts,
            AverageScore = averageScore,
            PassRate = passRate,
            CompliancePercentage = compliancePercentage,
            ComplianceData = complianceData,
            TrainingStats = trainingStats,
            TopPerformers = topPerformers
        };
    }

    // Detailed Reports

    public async Task<List<UserCompletionDto>> GetUserCompletionsAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        // First, get the data with projection
        var attempts = await _context.TrainingAttempts
            .AsNoTracking()
            .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
            .Where(ta => !organizationId.HasValue || ta.UserTraining.User.OrganizationId == organizationId.Value)
            .Where(ta => !fromDate.HasValue || ta.CompletedAt >= fromDate.Value)
            .Where(ta => !toDate.HasValue || ta.CompletedAt < toDate.Value)
            .OrderByDescending(ta => ta.CompletedAt)
            .Select(ta => new
            {
                ta.Id,
                ta.UserTrainingId,
                ta.StartedAt,
                ta.CompletedAt,
                UserId = ta.UserTraining.UserId,
                UserName = ta.UserTraining.User.FullName,
                Email = ta.UserTraining.User.Email,
                OrganizationName = ta.UserTraining.User.Organization != null ? ta.UserTraining.User.Organization.Name : "N/A",
                TrainingId = ta.UserTraining.TrainingId,
                TrainingCode = ta.UserTraining.Training.Code ?? string.Empty,
                TrainingTitle = ta.UserTraining.Training.Title,
                Score = ta.TrainingResult!.Score,
                IsPassed = ta.TrainingResult.IsPassed
            })
            .ToListAsync();

        // Group attempts by UserTrainingId to calculate attempt number
        var attemptsByUserTraining = attempts
            .GroupBy(ta => ta.UserTrainingId)
            .ToDictionary(g => g.Key, g => g.OrderBy(ta => ta.StartedAt).Select(ta => ta.Id).ToList());

        return attempts.Select(ta => {
            var attemptIds = attemptsByUserTraining.GetValueOrDefault(ta.UserTrainingId, new List<Guid>());
            var attemptNumber = attemptIds.IndexOf(ta.Id) + 1;

            return new UserCompletionDto
            {
                UserId = ta.UserId,
                UserName = ta.UserName,
                Email = ta.Email,
                OrganizationName = ta.OrganizationName,
                TrainingId = ta.TrainingId,
                TrainingCode = ta.TrainingCode,
                TrainingTitle = ta.TrainingTitle,
                CompletedAt = ta.CompletedAt!.Value,
                Score = ta.Score,
                IsPassed = ta.IsPassed,
                AttemptNumber = attemptNumber,
                Duration = ta.CompletedAt.HasValue && ta.StartedAt != default
                    ? ta.CompletedAt.Value - ta.StartedAt
                    : null
            };
        }).ToList();
    }

    public async Task<List<TrainingAttemptDetailDto>> GetTrainingAttemptsAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var attempts = await _context.TrainingAttempts
            .AsNoTracking()
            .Where(ta => !organizationId.HasValue || ta.UserTraining.User.OrganizationId == organizationId.Value)
            .Where(ta => !fromDate.HasValue || ta.StartedAt >= fromDate.Value)
            .Where(ta => !toDate.HasValue || ta.StartedAt < toDate.Value)
            .OrderByDescending(ta => ta.StartedAt)
            .Select(ta => new
            {
                ta.Id,
                ta.UserTrainingId,
                ta.StartedAt,
                ta.CompletedAt,
                ta.Status,
                UserId = ta.UserTraining.UserId,
                UserName = ta.UserTraining.User.FullName,
                Email = ta.UserTraining.User.Email,
                TrainingId = ta.UserTraining.TrainingId,
                TrainingTitle = ta.UserTraining.Training.Title,
                Score = ta.TrainingResult != null ? (decimal?)ta.TrainingResult.Score : null,
                IsPassed = ta.TrainingResult != null ? (bool?)ta.TrainingResult.IsPassed : null
            })
            .ToListAsync();

        // Group attempts by UserTrainingId to calculate attempt number
        var attemptsByUserTraining = attempts
            .GroupBy(ta => ta.UserTrainingId)
            .ToDictionary(g => g.Key, g => g.OrderBy(ta => ta.StartedAt).Select(ta => ta.Id).ToList());

        return attempts.Select(ta => {
            var attemptIds = attemptsByUserTraining.GetValueOrDefault(ta.UserTrainingId, new List<Guid>());
            var attemptNumber = attemptIds.IndexOf(ta.Id) + 1;

            return new TrainingAttemptDetailDto
            {
                AttemptId = ta.Id,
                UserId = ta.UserId,
                UserName = ta.UserName,
                Email = ta.Email,
                TrainingId = ta.TrainingId,
                TrainingTitle = ta.TrainingTitle,
                StartedAt = ta.StartedAt,
                CompletedAt = ta.CompletedAt,
                Status = ta.Status.ToString(),
                Score = ta.Score,
                IsPassed = ta.IsPassed,
                AttemptNumber = attemptNumber
            };
        }).ToList();
    }

    public async Task<List<RegisteredUserDto>> GetRegisteredUsersAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var query = _context.Users
            .AsNoTracking()
            .Where(u => !organizationId.HasValue || u.OrganizationId == organizationId.Value)
            .Where(u => !fromDate.HasValue || u.CreatedAt >= fromDate.Value)
            .Where(u => !toDate.HasValue || u.CreatedAt < toDate.Value)
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new RegisteredUserDto
            {
                UserId = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role != null ? u.Role.Name : "N/A",
                OrganizationName = u.Organization != null ? u.Organization.Name : "N/A",
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive,
                AssignedTrainings = u.UserTrainings.Count(),
                CompletedTrainings = u.UserTrainings.Count(ut =>
                    ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed))
            });

        return await query.ToListAsync();
    }

    public async Task<List<CreatedTrainingDto>> GetCreatedTrainingsAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var query = _context.Trainings
            .AsNoTracking()
            .Where(t => !organizationId.HasValue || t.OrganizationId == organizationId.Value || t.OrganizationId == null)
            .Where(t => !fromDate.HasValue || t.CreatedAt >= fromDate.Value)
            .Where(t => !toDate.HasValue || t.CreatedAt < toDate.Value)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new CreatedTrainingDto
            {
                TrainingId = t.Id,
                Title = t.Title,
                Description = t.Description ?? "",
                OrganizationName = t.Organization != null ? t.Organization.Name : "Global",
                CreatedAt = t.CreatedAt,
                CreatedByName = "System",
                IsActive = t.IsActive,
                IsMandatory = t.IsMandatory,
                AssignedCount = t.UserTrainings.Count(),
                CompletedCount = t.UserTrainings.Count(ut =>
                    ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed))
            });

        return await query.ToListAsync();
    }

    public async Task<List<CreatedFolderDto>> GetCreatedFoldersAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var query = _context.Folders
            .AsNoTracking()
            .Where(f => !organizationId.HasValue || f.OrganizationId == organizationId.Value)
            .Where(f => !fromDate.HasValue || f.CreatedAt >= fromDate.Value)
            .Where(f => !toDate.HasValue || f.CreatedAt < toDate.Value)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new CreatedFolderDto
            {
                FolderId = f.Id,
                Name = f.Title,
                Description = f.Description ?? "",
                OrganizationName = f.Organization != null ? f.Organization.Name : "N/A",
                CreatedAt = f.CreatedAt,
                CreatedByName = f.CreatedBy != null ? f.CreatedBy.FullName : "System",
                TrainingCount = f.Trainings.Count()
            });

        return await query.ToListAsync();
    }

    public async Task<List<AssignmentDetailDto>> GetAssignmentsAsync(ReportFilterDto filter)
    {
        var organizationId = filter.OrganizationId;
        var fromDate = filter.FromDate;
        var toDate = filter.ToDate?.AddDays(1);

        var query = _context.UserTrainings
            .AsNoTracking()
            .Where(ut => !organizationId.HasValue || ut.User.OrganizationId == organizationId.Value)
            .Where(ut => !fromDate.HasValue || ut.AssignedAt >= fromDate.Value)
            .Where(ut => !toDate.HasValue || ut.AssignedAt < toDate.Value)
            .OrderByDescending(ut => ut.AssignedAt)
            .Select(ut => new AssignmentDetailDto
            {
                AssignmentId = ut.Id,
                AssignmentType = "Training",
                ItemId = ut.TrainingId,
                ItemName = ut.Training.Title,
                AssignedToUserId = ut.UserId,
                AssignedToUserName = ut.User.FullName,
                AssignedToEmail = ut.User.Email,
                AssignedAt = ut.AssignedAt,
                AssignedByName = "System",
                DueDate = ut.DueDate,
                Status = ut.Status.ToString(),
                CompletedAt = ut.TrainingAttempts
                    .Where(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed)
                    .OrderByDescending(ta => ta.CompletedAt)
                    .Select(ta => ta.CompletedAt)
                    .FirstOrDefault()
            });

        return await query.ToListAsync();
    }
}
