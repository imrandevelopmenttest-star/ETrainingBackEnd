using ELearning.Application.DTOs.Training;

namespace ELearning.Application.DTOs.Checklist;

public class ChecklistDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TrainingCount { get; set; }
}

public class CreateChecklistDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Guid> TrainingIds { get; set; } = new();
}

public class UpdateChecklistDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

public class ChecklistDetailDto : ChecklistDto
{
    public List<TrainingDto> Trainings { get; set; } = new();
}

public class AddTrainingsToChecklistDto
{
    public List<Guid> TrainingIds { get; set; } = new();
}
