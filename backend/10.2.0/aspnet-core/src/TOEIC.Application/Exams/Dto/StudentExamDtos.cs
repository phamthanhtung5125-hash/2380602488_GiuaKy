using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;
using TOEIC.Exams;

namespace TOEIC.Exams.Dto;

public class PublishedExamListDto : EntityDto<long>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public int MaxScore { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int MyAttemptCount { get; set; }
    public int? BestScore { get; set; }
}

public class StartExamOutput
{
    public long AttemptId { get; set; }
    public long ExamId { get; set; }
    public string ExamTitle { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public int MaxScore { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public int RemainingSeconds { get; set; }
    public List<StudentPassageDto> Passages { get; set; } = new();
    public List<StudentQuestionDto> Questions { get; set; } = new();
}

public class StudentPassageDto
{
    public long PassageGroupId { get; set; }
    public int PartNumber { get; set; }
    public int GroupOrder { get; set; }
    public string Title { get; set; }
    public string ContentText { get; set; }
    public List<string> ImageUrls { get; set; } = new();
}

public class StudentQuestionDto
{
    public long QuestionId { get; set; }
    public int DisplayOrder { get; set; }
    public int DisplayQuestionNumber { get; set; }
    public int PartNumber { get; set; }
    public long? PassageGroupId { get; set; }
    public string Content { get; set; }
    public long? SelectedOptionId { get; set; }
    public string SelectedDisplayKey { get; set; }
    public List<StudentOptionDto> Options { get; set; } = new();
}

public class StudentOptionDto
{
    public long OptionId { get; set; }
    public string DisplayKey { get; set; }
    public string Content { get; set; }
}

public class SaveAnswerInput
{
    public long AttemptId { get; set; }
    public long QuestionId { get; set; }
    public long? SelectedOptionId { get; set; }
}

public class SubmitExamAnswerItem
{
    public long QuestionId { get; set; }
    public long? SelectedOptionId { get; set; }
}

public class SubmitExamInput
{
    public long AttemptId { get; set; }
    public bool IsAutoSubmitted { get; set; }
    public int TimeSpentSeconds { get; set; }
    public List<SubmitExamAnswerItem> Answers { get; set; } = new();
}

public class ExamResultDto
{
    public long AttemptId { get; set; }
    public long ExamId { get; set; }
    public string ExamTitle { get; set; }
    public AttemptStatus Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public int TimeSpentSeconds { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int SkippedCount { get; set; }
    public int Score { get; set; }
    public int MaxScore { get; set; }
    public List<QuestionResultDetailDto> Details { get; set; } = new();
}

public class QuestionResultDetailDto
{
    public long QuestionId { get; set; }
    public int DisplayQuestionNumber { get; set; }
    public int PartNumber { get; set; }
    public string QuestionContent { get; set; }
    public string SelectedDisplayKey { get; set; }
    public string CorrectDisplayKey { get; set; }
    public string CorrectOptionContent { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsSkipped { get; set; }
    public string Hint { get; set; }
}

public class MyAttemptSummaryDto
{
    public long AttemptId { get; set; }
    public long ExamId { get; set; }
    public string ExamTitle { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public AttemptStatus Status { get; set; }
    public int CorrectCount { get; set; }
    public int TotalQuestions { get; set; }
    public int Score { get; set; }
    public int MaxScore { get; set; }
}
