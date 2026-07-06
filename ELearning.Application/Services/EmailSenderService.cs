using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace ELearning.Application.Services;

public interface IEmailSenderService
{
    Task SendEmailAsync(string to, string subject, string body, bool isHtml = true);
    Task SendWelcomeEmailAsync(string to, string userName, string temporaryPassword, string organizationName, string loginUrl, Guid? organizationId = null);
    Task SendTrainingAssignmentEmailAsync(string to, string userName, List<string> trainingTitles, DateTime? dueDate, string organizationName, string loginUrl, Guid? organizationId = null);
    Task SendTrainingUnassignmentEmailAsync(string to, string userName, List<string> trainingTitles, string organizationName, Guid? organizationId = null);
    Task SendFolderAssignmentEmailAsync(string to, string userName, List<string> folderTitles, int totalTrainingCount, DateTime? dueDate, string organizationName, string loginUrl, Guid? organizationId = null);
    Task SendFolderUnassignmentEmailAsync(string to, string userName, List<string> folderTitles, string organizationName, Guid? organizationId = null);
    Task SendPasswordChangedEmailAsync(string to, string userName, string organizationName, string loginUrl, Guid? organizationId = null);
    Task SendPasswordResetEmailAsync(string to, string userName, string resetLink, string organizationName, Guid? organizationId = null);
}

public class EmailSenderService : IEmailSenderService
{
    private readonly IConfiguration _configuration;
    private readonly IEmailTemplateService _emailTemplateService;

    public EmailSenderService(IConfiguration configuration, IEmailTemplateService emailTemplateService)
    {
        _configuration = configuration;
        _emailTemplateService = emailTemplateService;
    }

    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true)
    {
        var smtpHost = _configuration["Email:SmtpHost"] ?? "smtp.gmail.com";
        var smtpPort = int.Parse(_configuration["Email:SmtpPort"] ?? "587");
        var smtpUsername = _configuration["Email:Username"] ?? "";
        var smtpPassword = _configuration["Email:Password"] ?? "";
        var fromEmail = _configuration["Email:FromEmail"] ?? smtpUsername;
        var fromName = _configuration["Email:FromName"] ?? "E-Learning Platform";

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            Credentials = new NetworkCredential(smtpUsername, smtpPassword),
            EnableSsl = true
        };

        var mailMessage = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = isHtml
        };
        mailMessage.To.Add(to);

        await client.SendMailAsync(mailMessage);
    }

    public async Task SendWelcomeEmailAsync(string to, string userName, string temporaryPassword, string organizationName, string loginUrl, Guid? organizationId = null)
    {
        // Get the welcome email template
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("Welcome", organizationId);

        if (template == null)
        {
            // Fallback to a simple welcome email if no template exists
            var fallbackSubject = $"Welcome to {organizationName} - Your Learning Journey Begins!";
            var fallbackBody = $@"
                <h1>Welcome to {organizationName}!</h1>
                <p>Dear {userName},</p>
                <p>Your account has been created. Here are your login credentials:</p>
                <p><strong>Email:</strong> {to}</p>
                <p><strong>Temporary Password:</strong> {temporaryPassword}</p>
                <p>Please login and change your password.</p>
                <p><a href='{loginUrl}'>Login Now</a></p>
            ";
            await SendEmailAsync(to, fallbackSubject, fallbackBody);
            return;
        }

        // Replace placeholders in the template
        var subject = ReplacePlaceholders(template.Subject, userName, to, temporaryPassword, organizationName, loginUrl);
        var body = ReplacePlaceholders(template.Body, userName, to, temporaryPassword, organizationName, loginUrl);

        await SendEmailAsync(to, subject, body);
    }

    private string ReplacePlaceholders(string content, string userName, string userEmail, string tempPassword, string organizationName, string loginUrl)
    {
        return content
            .Replace("{{UserName}}", userName)
            .Replace("{{UserEmail}}", userEmail)
            .Replace("{{TempPassword}}", tempPassword)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{LoginLink}}", loginUrl)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
    }

    public async Task SendTrainingAssignmentEmailAsync(string to, string userName, List<string> trainingTitles, DateTime? dueDate, string organizationName, string loginUrl, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("TrainingAssignment", organizationId);

        var trainingCount = trainingTitles.Count;
        var isBulk = trainingCount > 1;
        var trainingListHtml = BuildTrainingListHtml(trainingTitles);

        string subject;
        string body;

        if (template == null)
        {
            subject = isBulk
                ? $"{trainingCount} New Trainings Assigned"
                : $"New Training Assigned: {trainingTitles.First()}";
            var dueDateText = dueDate.HasValue ? $"<p><strong>Due Date:</strong> {dueDate.Value:MMMM dd, yyyy}</p>" : "";
            body = $@"
                <h1>New Training Assignment</h1>
                <p>Dear {userName},</p>
                <p>You have been assigned {(isBulk ? $"{trainingCount} new trainings" : "a new training")}:</p>
                {trainingListHtml}
                {dueDateText}
                <p>Please login to start your training.</p>
                <p><a href='{loginUrl}'>Login Now</a></p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplaceAssignmentPlaceholders(template.Subject, userName, to, trainingTitles, new List<string>(), trainingCount, dueDate, organizationName, loginUrl);
            body = ReplaceAssignmentPlaceholders(template.Body, userName, to, trainingTitles, new List<string>(), trainingCount, dueDate, organizationName, loginUrl);
        }

        await SendEmailAsync(to, subject, body);
    }

    public async Task SendFolderAssignmentEmailAsync(string to, string userName, List<string> folderTitles, int totalTrainingCount, DateTime? dueDate, string organizationName, string loginUrl, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("FolderAssignment", organizationId);

        var folderCount = folderTitles.Count;
        var isBulk = folderCount > 1;
        var folderListHtml = BuildFolderListHtml(folderTitles);

        string subject;
        string body;

        if (template == null)
        {
            subject = isBulk
                ? $"{folderCount} New Training Folders Assigned"
                : $"New Training Folder Assigned: {folderTitles.First()}";
            var dueDateText = dueDate.HasValue ? $"<p><strong>Due Date:</strong> {dueDate.Value:MMMM dd, yyyy}</p>" : "";
            body = $@"
                <h1>New Training Folder Assignment</h1>
                <p>Dear {userName},</p>
                <p>You have been assigned {(isBulk ? $"{folderCount} new training folders" : "a new training folder")}:</p>
                {folderListHtml}
                <p><strong>Total Trainings:</strong> {totalTrainingCount}</p>
                {dueDateText}
                <p>Please login to start your trainings.</p>
                <p><a href='{loginUrl}'>Login Now</a></p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplaceAssignmentPlaceholders(template.Subject, userName, to, new List<string>(), folderTitles, totalTrainingCount, dueDate, organizationName, loginUrl);
            body = ReplaceAssignmentPlaceholders(template.Body, userName, to, new List<string>(), folderTitles, totalTrainingCount, dueDate, organizationName, loginUrl);
        }

        await SendEmailAsync(to, subject, body);
    }

    private static string BuildTrainingListHtml(List<string> trainingTitles)
    {
        if (trainingTitles.Count == 1)
        {
            return $"<p><strong>Training:</strong> {trainingTitles.First()}</p>";
        }

        var listItems = string.Join("", trainingTitles.Select(t => $"<li>{t}</li>"));
        return $"<p><strong>Trainings:</strong></p><ul>{listItems}</ul>";
    }

    private static string BuildFolderListHtml(List<string> folderTitles)
    {
        if (folderTitles.Count == 1)
        {
            return $"<p><strong>Folder:</strong> {folderTitles.First()}</p>";
        }

        var listItems = string.Join("", folderTitles.Select(f => $"<li>{f}</li>"));
        return $"<p><strong>Folders:</strong></p><ul>{listItems}</ul>";
    }

    private string ReplaceAssignmentPlaceholders(string content, string userName, string userEmail, List<string> trainingTitles, List<string> folderTitles, int count, DateTime? dueDate, string organizationName, string loginUrl)
    {
        var dueDateStr = dueDate.HasValue ? dueDate.Value.ToString("MMMM dd, yyyy") : "No deadline";

        // Build training list for template
        var trainingListHtml = trainingTitles.Any() ? BuildTrainingListHtml(trainingTitles) : "";
        var singleTrainingTitle = trainingTitles.Count == 1 ? trainingTitles.First() : $"{trainingTitles.Count} Trainings";

        // Build folder list for template
        var folderListHtml = folderTitles.Any() ? BuildFolderListHtml(folderTitles) : "";
        var singleFolderTitle = folderTitles.Count == 1 ? folderTitles.First() : $"{folderTitles.Count} Folders";

        return content
            .Replace("{{UserName}}", userName)
            .Replace("{{UserEmail}}", userEmail)
            .Replace("{{TrainingTitle}}", singleTrainingTitle)
            .Replace("{{TrainingList}}", trainingListHtml)
            .Replace("{{FolderTitle}}", singleFolderTitle)
            .Replace("{{FolderList}}", folderListHtml)
            .Replace("{{TrainingCount}}", count.ToString())
            .Replace("{{DueDate}}", dueDateStr)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{LoginLink}}", loginUrl)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
    }

    public async Task SendPasswordChangedEmailAsync(string to, string userName, string organizationName, string loginUrl, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("PasswordChanged", organizationId);

        var changedAt = DateTime.UtcNow.ToString("MMMM dd, yyyy 'at' hh:mm tt 'UTC'");

        string subject;
        string body;

        if (template == null)
        {
            subject = $"Password Changed Successfully - {organizationName}";
            body = $@"
                <h1>Password Changed Successfully</h1>
                <p>Dear {userName},</p>
                <p>Your password has been changed successfully on {changedAt}.</p>
                <p>If you did not make this change, please contact your administrator immediately.</p>
                <p><a href='{loginUrl}'>Login Now</a></p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplacePasswordChangedPlaceholders(template.Subject, userName, to, changedAt, organizationName, loginUrl);
            body = ReplacePasswordChangedPlaceholders(template.Body, userName, to, changedAt, organizationName, loginUrl);
        }

        await SendEmailAsync(to, subject, body);
    }

    private string ReplacePasswordChangedPlaceholders(string content, string userName, string userEmail, string changedAt, string organizationName, string loginUrl)
    {
        return content
            .Replace("{{UserName}}", userName)
            .Replace("{{UserEmail}}", userEmail)
            .Replace("{{ChangedAt}}", changedAt)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{LoginLink}}", loginUrl)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
    }

    public async Task SendTrainingUnassignmentEmailAsync(string to, string userName, List<string> trainingTitles, string organizationName, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("TrainingUnassignment", organizationId);

        var trainingCount = trainingTitles.Count;
        var isBulk = trainingCount > 1;
        var trainingListHtml = BuildTrainingListHtml(trainingTitles);

        string subject;
        string body;

        if (template == null)
        {
            subject = isBulk
                ? $"{trainingCount} Trainings Have Been Unassigned"
                : $"Training Unassigned: {trainingTitles.First()}";
            body = $@"
                <h1>Training Unassignment Notice</h1>
                <p>Dear {userName},</p>
                <p>The following training(s) have been unassigned from your account:</p>
                {trainingListHtml}
                <p>If you believe this was done in error, please contact your administrator.</p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplaceUnassignmentPlaceholders(template.Subject, userName, to, trainingTitles, new List<string>(), trainingCount, organizationName);
            body = ReplaceUnassignmentPlaceholders(template.Body, userName, to, trainingTitles, new List<string>(), trainingCount, organizationName);
        }

        await SendEmailAsync(to, subject, body);
    }

    public async Task SendFolderUnassignmentEmailAsync(string to, string userName, List<string> folderTitles, string organizationName, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("FolderUnassignment", organizationId);

        var folderCount = folderTitles.Count;
        var isBulk = folderCount > 1;
        var folderListHtml = BuildFolderListHtml(folderTitles);

        string subject;
        string body;

        if (template == null)
        {
            subject = isBulk
                ? $"{folderCount} Training Folders Have Been Unassigned"
                : $"Training Folder Unassigned: {folderTitles.First()}";
            body = $@"
                <h1>Training Folder Unassignment Notice</h1>
                <p>Dear {userName},</p>
                <p>The following training folder(s) have been unassigned from your account:</p>
                {folderListHtml}
                <p>If you believe this was done in error, please contact your administrator.</p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplaceUnassignmentPlaceholders(template.Subject, userName, to, new List<string>(), folderTitles, folderCount, organizationName);
            body = ReplaceUnassignmentPlaceholders(template.Body, userName, to, new List<string>(), folderTitles, folderCount, organizationName);
        }

        await SendEmailAsync(to, subject, body);
    }

    private string ReplaceUnassignmentPlaceholders(string content, string userName, string userEmail, List<string> trainingTitles, List<string> folderTitles, int count, string organizationName)
    {
        var trainingListHtml = trainingTitles.Any() ? BuildTrainingListHtml(trainingTitles) : "";
        var singleTrainingTitle = trainingTitles.Count == 1 ? trainingTitles.First() : $"{trainingTitles.Count} Trainings";

        var folderListHtml = folderTitles.Any() ? BuildFolderListHtml(folderTitles) : "";
        var singleFolderTitle = folderTitles.Count == 1 ? folderTitles.First() : $"{folderTitles.Count} Folders";

        return content
            .Replace("{{UserName}}", userName)
            .Replace("{{UserEmail}}", userEmail)
            .Replace("{{TrainingTitle}}", singleTrainingTitle)
            .Replace("{{TrainingList}}", trainingListHtml)
            .Replace("{{FolderTitle}}", singleFolderTitle)
            .Replace("{{FolderList}}", folderListHtml)
            .Replace("{{Count}}", count.ToString())
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
    }

    public async Task SendPasswordResetEmailAsync(string to, string userName, string resetLink, string organizationName, Guid? organizationId = null)
    {
        var template = await _emailTemplateService.GetEffectiveTemplateAsync("PasswordReset", organizationId);

        string subject;
        string body;

        if (template == null)
        {
            subject = $"Reset Your Password - {organizationName}";
            body = $@"
                <h1>Password Reset Request</h1>
                <p>Dear {userName},</p>
                <p>We received a request to reset your password. Click the button below to create a new password:</p>
                <p style='margin: 30px 0;'>
                    <a href='{resetLink}' style='background: linear-gradient(135deg, #1e3a5f 0%, #2c5282 100%); color: white; padding: 12px 30px; text-decoration: none; border-radius: 8px; font-weight: 600;'>Reset Password</a>
                </p>
                <p>This link will expire in 1 hour.</p>
                <p>If you didn't request a password reset, you can safely ignore this email. Your password will remain unchanged.</p>
                <p>Best regards,<br/>{organizationName}</p>
            ";
        }
        else
        {
            subject = ReplacePasswordResetPlaceholders(template.Subject, userName, to, resetLink, organizationName);
            body = ReplacePasswordResetPlaceholders(template.Body, userName, to, resetLink, organizationName);
        }

        await SendEmailAsync(to, subject, body);
    }

    private string ReplacePasswordResetPlaceholders(string content, string userName, string userEmail, string resetLink, string organizationName)
    {
        return content
            .Replace("{{UserName}}", userName)
            .Replace("{{UserEmail}}", userEmail)
            .Replace("{{ResetLink}}", resetLink)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());
    }
}
