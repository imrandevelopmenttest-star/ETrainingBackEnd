namespace ELearning.Application.DTOs.Training;

public class AnswerDto
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
}

public class CreateAnswerDto
{
    public string AnswerText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
    public List<CreateBranchQuestionDto> BranchQuestions { get; set; } = new();
}

public class CreateBranchQuestionDto
{
    public string QuestionText { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool IsScoring { get; set; } = true;
    public List<CreateBranchAnswerDto> Answers { get; set; } = new();
}

public class CreateBranchAnswerDto
{
    public string AnswerText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
}

public class UpdateAnswerDto
{
    public string? AnswerText { get; set; }
    public bool? IsCorrect { get; set; }
    public int? OrderIndex { get; set; }
}
