namespace ELearning.Application.DTOs.User;

public class ImportUserResultDto
{
    public List<ImportedUserDto> SuccessfulUsers { get; set; } = new();
    public List<FailedImportUserDto> FailedUsers { get; set; } = new();
    public int TotalProcessed { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
}

public class ImportedUserDto
{
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class FailedImportUserDto
{
    public int RowNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
