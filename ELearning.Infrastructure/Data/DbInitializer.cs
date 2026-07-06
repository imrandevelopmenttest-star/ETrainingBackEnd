using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // Seed Permissions
        var permissions = await SeedPermissionsAsync(context);

        // Seed Roles with their permissions
        var roles = await SeedRolesAsync(context, permissions);

        // Seed SuperAdmin user
        await SeedSuperAdminAsync(context, roles["SuperAdmin"]);

        // Seed Certificate Templates
        await SeedCertificateTemplatesAsync(context);

        // Seed Email Templates
        await SeedEmailTemplatesAsync(context);

        // Fix existing folders to have IsActive = true
        await FixFoldersIsActiveAsync(context);
    }

    private static async Task FixFoldersIsActiveAsync(AppDbContext context)
    {
        // Update all folders that have IsActive = false and belong to an active organization
        var foldersToFix = await context.Folders
            .Where(f => !f.IsActive && f.Organization != null && f.Organization.IsActive)
            .ToListAsync();

        if (foldersToFix.Any())
        {
            foreach (var folder in foldersToFix)
            {
                folder.IsActive = true;
            }
            await context.SaveChangesAsync();
        }
    }

    private static async Task<Dictionary<string, Permission>> SeedPermissionsAsync(AppDbContext context)
    {
        var permissionDefinitions = new List<(string Name, string DisplayName, string Module)>
        {
            // Users
            ("users.view", "View Users", "Users"),
            ("users.create", "Create Users", "Users"),
            ("users.edit", "Edit Users", "Users"),
            ("users.delete", "Delete Users", "Users"),

            // Trainings
            ("trainings.view", "View Trainings", "Trainings"),
            ("trainings.create", "Create Trainings", "Trainings"),
            ("trainings.edit", "Edit Trainings", "Trainings"),
            ("trainings.delete", "Delete Trainings", "Trainings"),

            // Checklists
            ("checklists.view", "View Checklists", "Checklists"),
            ("checklists.create", "Create Checklists", "Checklists"),
            ("checklists.edit", "Edit Checklists", "Checklists"),
            ("checklists.delete", "Delete Checklists", "Checklists"),

            // Organizations
            ("organizations.view", "View Organizations", "Organizations"),
            ("organizations.create", "Create Organizations", "Organizations"),
            ("organizations.edit", "Edit Organizations", "Organizations"),
            ("organizations.delete", "Delete Organizations", "Organizations"),

            // Assignments
            ("assignments.view", "View Assignments", "Assignments"),
            ("assignments.create", "Create Assignments", "Assignments"),
            ("assignments.delete", "Delete Assignments", "Assignments"),

            // Content
            ("content.view", "View Content", "Content"),
            ("content.create", "Create Content", "Content"),
            ("content.edit", "Edit Content", "Content"),
            ("content.delete", "Delete Content", "Content"),

            // Roles & Permissions (SuperAdmin only)
            ("roles.view", "View Roles", "Roles"),
            ("roles.create", "Create Roles", "Roles"),
            ("roles.edit", "Edit Roles", "Roles"),
            ("roles.delete", "Delete Roles", "Roles"),
            ("permissions.view", "View Permissions", "Permissions"),
            ("permissions.create", "Create Permissions", "Permissions"),
            ("permissions.edit", "Edit Permissions", "Permissions"),
            ("permissions.delete", "Delete Permissions", "Permissions"),
        };

        var existingPermissions = await context.Permissions.ToDictionaryAsync(p => p.Name);
        var permissionsDict = new Dictionary<string, Permission>();

        foreach (var (name, displayName, module) in permissionDefinitions)
        {
            if (!existingPermissions.TryGetValue(name, out var permission))
            {
                permission = new Permission
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    DisplayName = displayName,
                    Module = module
                };
                await context.Permissions.AddAsync(permission);
                existingPermissions[name] = permission;
            }
            permissionsDict[name] = permission;
        }

        await context.SaveChangesAsync();
        return permissionsDict;
    }

    private static async Task<Dictionary<string, Role>> SeedRolesAsync(
        AppDbContext context,
        Dictionary<string, Permission> permissions)
    {
        var rolesDict = new Dictionary<string, Role>();

        // Define roles and their permissions
        var roleDefinitions = new Dictionary<string, (string Description, string[] Permissions)>
        {
            ["SuperAdmin"] = ("Full system access", permissions.Keys.ToArray()),
            ["Admin"] = ("Organization management", new[]
            {
                "users.view", "users.create", "users.edit", "users.delete",
                "trainings.view", "trainings.create", "trainings.edit", "trainings.delete",
                "checklists.view", "checklists.create", "checklists.edit", "checklists.delete",
                "assignments.view", "assignments.create", "assignments.delete",
                "content.view", "content.create", "content.edit", "content.delete"
            }),
            ["Trainee"] = ("Basic trainee access", new[]
            {
                "trainings.view",
                "checklists.view",
                "assignments.view",
                "content.view"
            })
        };

        foreach (var (roleName, (description, permissionNames)) in roleDefinitions)
        {
            var role = await context.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Name == roleName);

            if (role == null)
            {
                role = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = roleName,
                    Description = description,
                    IsActive = true
                };
                await context.Roles.AddAsync(role);
                await context.SaveChangesAsync();
            }

            // Add permissions to role if not already assigned
            var existingPermissionIds = role.RolePermissions?.Select(rp => rp.PermissionId).ToHashSet() ?? new HashSet<Guid>();
            var permissionsAdded = false;

            foreach (var permName in permissionNames)
            {
                if (permissions.TryGetValue(permName, out var permission) && !existingPermissionIds.Contains(permission.Id))
                {
                    var rolePermission = new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permission.Id
                    };
                    await context.RolePermissions.AddAsync(rolePermission);
                    permissionsAdded = true;
                }
            }

            if (permissionsAdded)
            {
                await context.SaveChangesAsync();
            }

            rolesDict[roleName] = role;
        }

        return rolesDict;
    }

    private static async Task SeedSuperAdminAsync(AppDbContext context, Role superAdminRole)
    {
        var superAdminExists = await context.Users
            .AnyAsync(u => u.Role.Name == "SuperAdmin");

        if (!superAdminExists)
        {
            var superAdmin = new User
            {
                Id = Guid.NewGuid(),
                Email = "superadmin@elearning.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("SuperAdmin@123"),
                FirstName = "Super",
                LastName = "Admin",
                RoleId = superAdminRole.Id,
                IsActive = true,
                OrganizationId = null
            };

            await context.Users.AddAsync(superAdmin);
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedCertificateTemplatesAsync(AppDbContext context)
    {
        // Check if certificate templates already exist
        if (await context.CertificateTemplates.AnyAsync())
            return;

        var passCertificateHtml = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        .certificate {
            width: 800px;
            min-height: 600px;
            padding: 40px;
            margin: 0 auto;
            border: 20px solid #0d6efd;
            background: linear-gradient(135deg, #f8f9fa 0%, #e9ecef 100%);
            font-family: 'Georgia', serif;
            text-align: center;
            position: relative;
        }
        .certificate::before {
            content: '';
            position: absolute;
            top: 10px;
            left: 10px;
            right: 10px;
            bottom: 10px;
            border: 2px solid #0d6efd;
            pointer-events: none;
        }
        .certificate-header {
            margin-bottom: 30px;
        }
        .certificate-title {
            font-size: 48px;
            color: #0d6efd;
            margin: 0;
            text-transform: uppercase;
            letter-spacing: 4px;
        }
        .certificate-subtitle {
            font-size: 24px;
            color: #6c757d;
            margin: 10px 0 0 0;
        }
        .certificate-body {
            margin: 40px 0;
        }
        .presented-to {
            font-size: 18px;
            color: #6c757d;
            margin-bottom: 10px;
        }
        .recipient-name {
            font-size: 36px;
            color: #212529;
            font-weight: bold;
            border-bottom: 2px solid #0d6efd;
            display: inline-block;
            padding: 0 40px 10px;
            margin-bottom: 30px;
        }
        .certificate-text {
            font-size: 18px;
            color: #495057;
            line-height: 1.8;
            max-width: 600px;
            margin: 0 auto;
        }
        .training-name {
            font-size: 24px;
            color: #0d6efd;
            font-weight: bold;
            margin: 20px 0;
        }
        .certificate-footer {
            margin-top: 50px;
            display: flex;
            justify-content: space-around;
        }
        .signature-block {
            text-align: center;
            min-width: 200px;
        }
        .signature-image {
            height: 60px;
            margin-bottom: 5px;
        }
        .signature-line {
            width: 200px;
            border-bottom: 2px solid #212529;
            margin-bottom: 10px;
        }
        .signature-label {
            font-size: 14px;
            color: #6c757d;
        }
        .date-value {
            font-size: 18px;
            font-weight: bold;
            color: #212529;
            margin-bottom: 10px;
            padding-bottom: 5px;
            border-bottom: 2px solid #212529;
            display: inline-block;
            min-width: 150px;
        }
        .certificate-date {
            margin-top: 30px;
            font-size: 16px;
            color: #6c757d;
        }
        .score-badge {
            display: inline-block;
            background: #198754;
            color: white;
            padding: 10px 30px;
            border-radius: 50px;
            font-size: 24px;
            font-weight: bold;
            margin: 20px 0;
        }
        .pass-stamp {
            position: absolute;
            top: 50%;
            right: 50px;
            transform: translateY(-50%) rotate(-15deg);
            font-size: 48px;
            color: rgba(25, 135, 84, 0.2);
            font-weight: bold;
            text-transform: uppercase;
            border: 4px solid rgba(25, 135, 84, 0.2);
            padding: 10px 20px;
            border-radius: 10px;
        }
    </style>
</head>
<body>
    <div class=""certificate"">
        <div class=""pass-stamp"">PASSED</div>
        <div class=""certificate-header"">
            <h1 class=""certificate-title"">Certificate</h1>
            <p class=""certificate-subtitle"">of Completion</p>
        </div>
        <div class=""certificate-body"">
            <p class=""presented-to"">This is to certify that</p>
            <p class=""recipient-name"">{{UserName}}</p>
            <p class=""certificate-text"">
                has successfully completed the training course
            </p>
            <p class=""training-name"">{{TrainingName}}</p>
            <div class=""score-badge"">Score: {{Score}}%</div>
            <p class=""certificate-text"">
                demonstrating proficiency and understanding of the course material.
            </p>
        </div>
        <div class=""certificate-footer"">
            <div class=""signature-block"">
                <img src=""{{SignatureImage}}"" alt=""Signature"" class=""signature-image"" onerror=""this.style.display='none'""/>
                <div class=""signature-line""></div>
                <p class=""signature-label"">Instructor Signature</p>
            </div>
            <div class=""signature-block"">
                <div class=""date-value"">{{CompletionDate}}</div>
                <p class=""signature-label"">Date</p>
            </div>
        </div>
    </div>
</body>
</html>";

        var failCertificateHtml = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        .certificate {
            width: 800px;
            min-height: 600px;
            padding: 40px;
            margin: 0 auto;
            border: 20px solid #dc3545;
            background: linear-gradient(135deg, #f8f9fa 0%, #e9ecef 100%);
            font-family: 'Georgia', serif;
            text-align: center;
            position: relative;
        }
        .certificate::before {
            content: '';
            position: absolute;
            top: 10px;
            left: 10px;
            right: 10px;
            bottom: 10px;
            border: 2px solid #dc3545;
            pointer-events: none;
        }
        .certificate-header {
            margin-bottom: 30px;
        }
        .certificate-title {
            font-size: 48px;
            color: #dc3545;
            margin: 0;
            text-transform: uppercase;
            letter-spacing: 4px;
        }
        .certificate-subtitle {
            font-size: 24px;
            color: #6c757d;
            margin: 10px 0 0 0;
        }
        .certificate-body {
            margin: 40px 0;
        }
        .presented-to {
            font-size: 18px;
            color: #6c757d;
            margin-bottom: 10px;
        }
        .recipient-name {
            font-size: 36px;
            color: #212529;
            font-weight: bold;
            border-bottom: 2px solid #dc3545;
            display: inline-block;
            padding: 0 40px 10px;
            margin-bottom: 30px;
        }
        .certificate-text {
            font-size: 18px;
            color: #495057;
            line-height: 1.8;
            max-width: 600px;
            margin: 0 auto;
        }
        .training-name {
            font-size: 24px;
            color: #dc3545;
            font-weight: bold;
            margin: 20px 0;
        }
        .certificate-footer {
            margin-top: 50px;
        }
        .certificate-date {
            margin-top: 30px;
            font-size: 16px;
            color: #6c757d;
        }
        .score-badge {
            display: inline-block;
            background: #dc3545;
            color: white;
            padding: 10px 30px;
            border-radius: 50px;
            font-size: 24px;
            font-weight: bold;
            margin: 20px 0;
        }
        .retry-message {
            background: #fff3cd;
            border: 1px solid #ffc107;
            padding: 20px;
            border-radius: 8px;
            margin: 30px auto;
            max-width: 500px;
        }
        .retry-message p {
            margin: 0;
            color: #856404;
            font-size: 16px;
        }
        .fail-stamp {
            position: absolute;
            top: 50%;
            right: 50px;
            transform: translateY(-50%) rotate(-15deg);
            font-size: 48px;
            color: rgba(220, 53, 69, 0.2);
            font-weight: bold;
            text-transform: uppercase;
            border: 4px solid rgba(220, 53, 69, 0.2);
            padding: 10px 20px;
            border-radius: 10px;
        }
    </style>
</head>
<body>
    <div class=""certificate"">
        <div class=""fail-stamp"">INCOMPLETE</div>
        <div class=""certificate-header"">
            <h1 class=""certificate-title"">Training Report</h1>
            <p class=""certificate-subtitle"">Completion Status</p>
        </div>
        <div class=""certificate-body"">
            <p class=""presented-to"">This document certifies that</p>
            <p class=""recipient-name"">{{UserName}}</p>
            <p class=""certificate-text"">
                has attempted the training course
            </p>
            <p class=""training-name"">{{TrainingName}}</p>
            <div class=""score-badge"">Score: {{Score}}%</div>
            <p class=""certificate-text"">
                The minimum passing score of {{PassingScore}}% was not achieved.
            </p>
            <div class=""retry-message"">
                <p>Please review the course materials and attempt the training again to earn your certificate of completion.</p>
            </div>
        </div>
        <div class=""certificate-footer"">
            <p class=""certificate-date"">Attempt Date: {{CompletionDate}}</p>
        </div>
    </div>
</body>
</html>";

        var certificateTemplates = new List<CertificateTemplate>
        {
            new CertificateTemplate
            {
                Id = Guid.NewGuid(),
                Name = "Default Pass Certificate",
                Type = CertificateTypes.Pass,
                HtmlContent = passCertificateHtml,
                Description = "Default certificate template for successful training completion",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },
            new CertificateTemplate
            {
                Id = Guid.NewGuid(),
                Name = "Default Fail Certificate",
                Type = CertificateTypes.Fail,
                HtmlContent = failCertificateHtml,
                Description = "Default certificate template for unsuccessful training attempts",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            }
        };

        await context.CertificateTemplates.AddRangeAsync(certificateTemplates);
        await context.SaveChangesAsync();
    }

    private static async Task SeedEmailTemplatesAsync(AppDbContext context)
    {
        // Get existing template names
        var existingTemplateNames = await context.EmailTemplates
            .Where(t => t.OrganizationId == null && t.IsDefault)
            .Select(t => t.Name)
            .ToListAsync();

        var existingSet = new HashSet<string>(existingTemplateNames);

        var emailTemplates = new List<EmailTemplate>
        {
            // Welcome Email
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "Welcome",
                Type = "Welcome",
                Subject = "Welcome to {{OrganizationName}} - Your Learning Journey Begins!",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .welcome-icon { font-size: 48px; margin-bottom: 20px; }
        .button { display: inline-block; background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .credentials { background: #f0f4ff; padding: 15px; border-radius: 5px; margin: 20px 0; }
        .credentials p { margin: 5px 0; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Welcome to {{OrganizationName}}!</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""welcome-icon"">🎉</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>Welcome aboard! We're thrilled to have you join our learning community. Your account has been successfully created and you're all set to begin your learning journey.</p>

            <div class=""credentials"">
                <p><strong>Your Login Details:</strong></p>
                <p>Email: {{UserEmail}}</p>
                <p>Temporary Password: {{TempPassword}}</p>
            </div>

            <p>Here's what you can do next:</p>
            <ul>
                <li>Log in to your account and change your password</li>
                <li>Complete your profile</li>
                <li>Explore available trainings and courses</li>
                <li>Start your first training module</li>
            </ul>

            <div style=""text-align: center;"">
                <a href=""{{LoginLink}}"" class=""button"">Get Started</a>
            </div>

            <p>If you have any questions, don't hesitate to reach out to our support team.</p>
            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
            <p>This email was sent to {{UserEmail}}</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent to new users when their account is created",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Password Reset
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "PasswordReset",
                Type = "PasswordReset",
                Subject = "Reset Your Password - {{OrganizationName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .warning { background: #fff3cd; border: 1px solid #ffc107; padding: 15px; border-radius: 5px; margin: 20px 0; }
        .lock-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Password Reset Request</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""lock-icon"">🔐</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>We received a request to reset the password for your account. If you made this request, click the button below to set a new password:</p>

            <div style=""text-align: center;"">
                <a href=""{{ResetLink}}"" class=""button"">Reset Password</a>
            </div>

            <div class=""warning"">
                <p><strong>⚠️ Important:</strong></p>
                <p>This link will expire in {{ExpiryHours}} hours for security reasons.</p>
                <p>If you didn't request a password reset, please ignore this email or contact support if you have concerns.</p>
            </div>

            <p>For security, this request was received from:</p>
            <ul>
                <li>IP Address: {{IpAddress}}</li>
                <li>Time: {{RequestTime}}</li>
            </ul>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user requests to reset their password",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Training Assignment
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "TrainingAssignment",
                Type = "TrainingAssignment",
                Subject = "New Training Assignment: {{TrainingTitle}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .training-card { background: #f0f4ff; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #667eea; }
        .training-card ul { margin: 10px 0; padding-left: 20px; }
        .training-card li { margin: 5px 0; }
        .due-date { background: #dc3545; color: white; padding: 5px 15px; border-radius: 20px; display: inline-block; }
        .book-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>New Training Assignment</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""book-icon"">📚</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>You have been assigned new training(s). Please review the details below and complete before the due date.</p>

            <div class=""training-card"">
                {{TrainingList}}
                <p><strong>Due Date:</strong> <span class=""due-date"">{{DueDate}}</span></p>
            </div>

            <div style=""text-align: center;"">
                <a href=""{{LoginLink}}"" class=""button"">Start Training</a>
            </div>

            <p><strong>Tips for success:</strong></p>
            <ul>
                <li>Find a quiet place to focus on your training</li>
                <li>Take notes on key concepts</li>
                <li>Complete all sections before the due date</li>
                <li>Reach out if you have any questions</li>
            </ul>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when training(s) are assigned to a user",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Folder Assignment
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "FolderAssignment",
                Type = "FolderAssignment",
                Subject = "New Training Folder Assignment: {{FolderTitle}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #667eea; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .folder-card { background: #f0f4ff; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #667eea; }
        .folder-card ul { margin: 10px 0; padding-left: 20px; }
        .folder-card li { margin: 5px 0; }
        .due-date { background: #dc3545; color: white; padding: 5px 15px; border-radius: 20px; display: inline-block; }
        .folder-icon { font-size: 48px; margin-bottom: 20px; }
        .training-count { background: #667eea; color: white; padding: 5px 15px; border-radius: 20px; display: inline-block; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>New Training Folder Assignment</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""folder-icon"">📁</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>You have been assigned new training folder(s). Please review the details below and complete all trainings before the due date.</p>

            <div class=""folder-card"">
                {{FolderList}}
                <p><strong>Total Trainings:</strong> <span class=""training-count"">{{TrainingCount}}</span></p>
                <p><strong>Due Date:</strong> <span class=""due-date"">{{DueDate}}</span></p>
            </div>

            <div style=""text-align: center;"">
                <a href=""{{LoginLink}}"" class=""button"">View Trainings</a>
            </div>

            <p><strong>Tips for success:</strong></p>
            <ul>
                <li>Plan your time to complete all trainings before the deadline</li>
                <li>Start with the trainings you find most challenging</li>
                <li>Track your progress regularly</li>
                <li>Reach out if you have any questions</li>
            </ul>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when folder(s) are assigned to a user",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Training Completion
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "TrainingCompletion",
                Type = "TrainingCompletion",
                Subject = "Congratulations! You've Completed {{TrainingName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #28a745 0%, #20c997 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #28a745; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .score-card { background: #d4edda; padding: 20px; border-radius: 8px; margin: 20px 0; text-align: center; }
        .score { font-size: 48px; font-weight: bold; color: #28a745; }
        .trophy-icon { font-size: 64px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>🎊 Congratulations!</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""trophy-icon"">🏆</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>Fantastic work! You have successfully completed the training course:</p>

            <h2 style=""text-align: center; color: #28a745;"">{{TrainingName}}</h2>

            <div class=""score-card"">
                <p>Your Score</p>
                <div class=""score"">{{Score}}%</div>
                <p>{{PassFailStatus}}</p>
            </div>

            <p>Completed on: <strong>{{CompletionDate}}</strong></p>

            <div style=""text-align: center;"">
                <a href=""{{CertificateLink}}"" class=""button"">View Certificate</a>
            </div>

            <p>Keep up the great work and continue your learning journey!</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user completes a training",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Training Reminder
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "TrainingReminder",
                Type = "TrainingReminder",
                Subject = "Reminder: {{TrainingName}} Due Soon",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #ffc107 0%, #ff8c00 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #ffc107; color: #333; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; font-weight: bold; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .reminder-box { background: #fff3cd; border: 1px solid #ffc107; padding: 20px; border-radius: 8px; margin: 20px 0; }
        .clock-icon { font-size: 48px; margin-bottom: 20px; }
        .countdown { font-size: 24px; font-weight: bold; color: #dc3545; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>⏰ Training Reminder</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""clock-icon"">⏰</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>This is a friendly reminder that you have an incomplete training that requires your attention.</p>

            <div class=""reminder-box"">
                <h3 style=""margin-top: 0;"">{{TrainingName}}</h3>
                <p class=""countdown"">Due in {{DaysRemaining}} days</p>
                <p><strong>Due Date:</strong> {{DueDate}}</p>
                <p><strong>Progress:</strong> {{Progress}}% complete</p>
            </div>

            <div style=""text-align: center;"">
                <a href=""{{TrainingLink}}"" class=""button"">Continue Training</a>
            </div>

            <p>Don't miss your deadline! Complete your training today.</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent as a reminder for pending trainings",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Checklist Assignment
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "ChecklistAssignment",
                Type = "ChecklistAssignment",
                Subject = "New Checklist Assigned: {{ChecklistName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #17a2b8 0%, #138496 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #17a2b8; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .checklist-card { background: #d1ecf1; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #17a2b8; }
        .clipboard-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>New Checklist Assigned</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""clipboard-icon"">📋</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>A new checklist has been assigned to you. Please complete all items as required.</p>

            <div class=""checklist-card"">
                <h3 style=""margin-top: 0; color: #17a2b8;"">{{ChecklistName}}</h3>
                <p>{{ChecklistDescription}}</p>
                <p><strong>Total Items:</strong> {{TotalItems}}</p>
                <p><strong>Due Date:</strong> {{DueDate}}</p>
            </div>

            <div style=""text-align: center;"">
                <a href=""{{ChecklistLink}}"" class=""button"">View Checklist</a>
            </div>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a checklist is assigned to a user",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Checklist Completion
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "ChecklistCompletion",
                Type = "ChecklistCompletion",
                Subject = "Checklist Completed: {{ChecklistName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #28a745 0%, #20c997 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #28a745; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .completion-card { background: #d4edda; padding: 20px; border-radius: 8px; margin: 20px 0; text-align: center; }
        .check-icon { font-size: 64px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>✅ Checklist Completed!</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""check-icon"">✅</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>Great job! You have successfully completed the following checklist:</p>

            <div class=""completion-card"">
                <h3 style=""color: #28a745;"">{{ChecklistName}}</h3>
                <p><strong>Items Completed:</strong> {{CompletedItems}} / {{TotalItems}}</p>
                <p><strong>Completion Date:</strong> {{CompletionDate}}</p>
            </div>

            <p>Thank you for your diligence in completing all required items.</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user completes a checklist",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Account Activation
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "AccountActivation",
                Type = "AccountActivation",
                Subject = "Your Account Has Been Activated - {{OrganizationName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #28a745 0%, #20c997 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #28a745; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .activate-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Account Activated!</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""activate-icon"">✨</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>Great news! Your account has been activated and you now have full access to the {{OrganizationName}} learning platform.</p>

            <p>You can now:</p>
            <ul>
                <li>Access all your assigned trainings</li>
                <li>Complete checklists</li>
                <li>Track your progress</li>
                <li>View your certificates</li>
            </ul>

            <div style=""text-align: center;"">
                <a href=""{{LoginLink}}"" class=""button"">Login Now</a>
            </div>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user account is activated",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Account Deactivation
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "AccountDeactivation",
                Type = "AccountDeactivation",
                Subject = "Your Account Has Been Deactivated - {{OrganizationName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #6c757d 0%, #495057 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .info-box { background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #6c757d; }
        .lock-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Account Deactivated</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""lock-icon"">🔒</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>We're writing to inform you that your account at {{OrganizationName}} has been deactivated.</p>

            <div class=""info-box"">
                <p><strong>What this means:</strong></p>
                <ul>
                    <li>You will no longer be able to log in to your account</li>
                    <li>Your training progress and records have been preserved</li>
                    <li>Any active sessions have been terminated</li>
                </ul>
            </div>

            <p>If you believe this was done in error or have questions, please contact your administrator or our support team.</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user account is deactivated",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Password Changed
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "PasswordChanged",
                Type = "PasswordChanged",
                Subject = "Password Changed Successfully - {{OrganizationName}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #28a745 0%, #20c997 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .button { display: inline-block; background: #28a745; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .success-box { background: #d4edda; border: 1px solid #c3e6cb; padding: 20px; border-radius: 8px; margin: 20px 0; }
        .warning-box { background: #fff3cd; border: 1px solid #ffc107; padding: 15px; border-radius: 5px; margin: 20px 0; }
        .shield-icon { font-size: 48px; margin-bottom: 20px; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Password Changed Successfully</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""shield-icon"">🔐</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>Your password has been successfully changed.</p>

            <div class=""success-box"">
                <p><strong>Password Changed:</strong> {{ChangedAt}}</p>
                <p><strong>Account:</strong> {{UserEmail}}</p>
            </div>

            <div class=""warning-box"">
                <p><strong>⚠️ Important Security Notice:</strong></p>
                <p>If you did not make this change, please contact your administrator immediately. Your account security may be compromised.</p>
            </div>

            <p>You can now use your new password to log in to your account.</p>

            <div style=""text-align: center;"">
                <a href=""{{LoginLink}}"" class=""button"">Login Now</a>
            </div>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
            <p>This is an automated security notification sent to {{UserEmail}}</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when a user successfully changes their password",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Training Unassignment
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "TrainingUnassignment",
                Type = "TrainingUnassignment",
                Subject = "Training Unassigned: {{TrainingTitle}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #6c757d 0%, #495057 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .training-card { background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #6c757d; }
        .training-card ul { margin: 10px 0; padding-left: 20px; }
        .training-card li { margin: 5px 0; }
        .info-icon { font-size: 48px; margin-bottom: 20px; }
        .info-box { background: #e2e3e5; border: 1px solid #d6d8db; padding: 15px; border-radius: 5px; margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Training Unassignment Notice</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""info-icon"">📋</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>This is to inform you that the following training(s) have been unassigned from your account:</p>

            <div class=""training-card"">
                {{TrainingList}}
            </div>

            <div class=""info-box"">
                <p><strong>ℹ️ What this means:</strong></p>
                <ul>
                    <li>You no longer need to complete these training(s)</li>
                    <li>Any progress made has been recorded</li>
                    <li>This may be due to role changes or administrative updates</li>
                </ul>
            </div>

            <p>If you believe this was done in error or have any questions, please contact your administrator.</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when training(s) are unassigned from a user",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            },

            // Folder Unassignment
            new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = "FolderUnassignment",
                Type = "FolderUnassignment",
                Subject = "Training Folder Unassigned: {{FolderTitle}}",
                Body = @"
<!DOCTYPE html>
<html>
<head>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; }
        .container { max-width: 600px; margin: 0 auto; padding: 20px; }
        .header { background: linear-gradient(135deg, #6c757d 0%, #495057 100%); padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }
        .header h1 { color: white; margin: 0; font-size: 28px; }
        .content { background: #ffffff; padding: 30px; border: 1px solid #e0e0e0; }
        .footer { background: #f8f9fa; padding: 20px; text-align: center; font-size: 12px; color: #666; border-radius: 0 0 8px 8px; }
        .folder-card { background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #6c757d; }
        .folder-card ul { margin: 10px 0; padding-left: 20px; }
        .folder-card li { margin: 5px 0; }
        .folder-icon { font-size: 48px; margin-bottom: 20px; }
        .info-box { background: #e2e3e5; border: 1px solid #d6d8db; padding: 15px; border-radius: 5px; margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>Training Folder Unassignment Notice</h1>
        </div>
        <div class=""content"">
            <div style=""text-align: center;"">
                <div class=""folder-icon"">📁</div>
            </div>
            <p>Dear <strong>{{UserName}}</strong>,</p>
            <p>This is to inform you that the following training folder(s) have been unassigned from your account:</p>

            <div class=""folder-card"">
                {{FolderList}}
            </div>

            <div class=""info-box"">
                <p><strong>ℹ️ What this means:</strong></p>
                <ul>
                    <li>You no longer need to complete the trainings in these folder(s)</li>
                    <li>Any progress made has been recorded</li>
                    <li>This may be due to role changes or administrative updates</li>
                </ul>
            </div>

            <p>If you believe this was done in error or have any questions, please contact your administrator.</p>

            <p>Best regards,<br>The {{OrganizationName}} Team</p>
        </div>
        <div class=""footer"">
            <p>&copy; {{Year}} {{OrganizationName}}. All rights reserved.</p>
        </div>
    </div>
</body>
</html>",
                Description = "Sent when training folder(s) are unassigned from a user",
                IsActive = true,
                IsDefault = true,
                OrganizationId = null
            }
        };

        // Only add templates that don't exist
        var templatesToAdd = emailTemplates.Where(t => !existingSet.Contains(t.Name)).ToList();

        if (templatesToAdd.Any())
        {
            await context.EmailTemplates.AddRangeAsync(templatesToAdd);
            await context.SaveChangesAsync();
        }
    }
}
