namespace ELearning.Application.DTOs.Training;

public class QuestionDto
{
    public Guid Id { get; set; }
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceQuestionId { get; set; } // Original question in Full Bank
    public Guid? OrganizationId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = string.Empty;
    public Guid? ParentQuestionId { get; set; }
    public Guid? ParentAnswerId { get; set; }
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool IsScoring { get; set; } = true;
    public List<AnswerDto> Answers { get; set; } = new();
    public List<QuestionDto> ChildQuestions { get; set; } = new();
}

public class CreateQuestionDto
{
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "SingleSelect";
    public Guid? ParentQuestionId { get; set; }
    public Guid? ParentAnswerId { get; set; }
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool IsScoring { get; set; } = true;
    public Guid? OrganizationId { get; set; }
    public List<CreateAnswerDto> Answers { get; set; } = new();
}

public class UpdateQuestionDto
{
    public string? QuestionText { get; set; }
    public string? QuestionType { get; set; }
    public int? OrderIndex { get; set; }
    public bool? IsMandatory { get; set; }
    public bool? IsScoring { get; set; }
    public Guid? SectionId { get; set; }
    public List<CreateAnswerDto>? Answers { get; set; }
}
