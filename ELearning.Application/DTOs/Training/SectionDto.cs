using ELearning.Application.DTOs.Video;
using ELearning.Application.DTOs.Document;

namespace ELearning.Application.DTOs.Training;

public class SectionDto
{
    public Guid Id { get; set; }
    public Guid TrainingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int OrderIndex { get; set; }
    public int QuestionCount { get; set; }
    public bool IsMandatory { get; set; }
    public bool RandomQuestions { get; set; }
    public int? RandomQuestionsCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Audit fields
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }
}

public class CreateSectionDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool RandomQuestions { get; set; } = false;
    public int? RandomQuestionsCount { get; set; }

    // Audit - set by service from authenticated user
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
}

public class UpdateSectionDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? OrderIndex { get; set; }
    public bool? IsMandatory { get; set; }
    public bool? RandomQuestions { get; set; }
    public int? RandomQuestionsCount { get; set; }

    // Audit - set by service from authenticated user
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }
}

public class SectionDetailDto : SectionDto
{
    public List<QuestionDto> Questions { get; set; } = new();
    public List<SectionVideoDto> Videos { get; set; } = new();
    public List<SectionDocumentDto> Documents { get; set; } = new();
}

public class SectionVideoDto
{
    public Guid Id { get; set; }
    public int OrderIndex { get; set; }
    public VideoDto Video { get; set; } = null!;
}

public class SectionDocumentDto
{
    public Guid Id { get; set; }
    public int OrderIndex { get; set; }
    public DocumentDto Document { get; set; } = null!;
}
