using System;
using System.Collections.Generic;
using Abp.Application.Services.Dto;
using TOEIC.Exams;

namespace TOEIC.Exams.Dto;

public class ExamListDto : EntityDto<long>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public int MaxScore { get; set; }
    public ExamStatus Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreationTime { get; set; }
    public string SourceFileName { get; set; }
    public int AttemptCount { get; set; }
}

public class ExamDetailDto : EntityDto<long>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public int MaxScore { get; set; }
    public ExamStatus Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string SourceFileName { get; set; }
    public List<ExamPartDto> Parts { get; set; } = new();
}

public class ExamPartDto : EntityDto<long>
{
    public int PartNumber { get; set; }
    public string Title { get; set; }
    public string Directions { get; set; }
    public List<PassageGroupDto> PassageGroups { get; set; } = new();
    public List<QuestionDto> StandaloneQuestions { get; set; } = new();
}

public class PassageGroupDto : EntityDto<long>
{
    public int GroupOrder { get; set; }
    public string Title { get; set; }
    public string ContentText { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public List<QuestionDto> Questions { get; set; } = new();
}

public class QuestionDto : EntityDto<long>
{
    public int QuestionNumber { get; set; }
    public int PartNumber { get; set; }
    public string Content { get; set; }
    public string CorrectOptionKey { get; set; }
    public string Hint { get; set; }
    public bool AllowShuffleQuestion { get; set; }
    public bool AllowShuffleAnswer { get; set; }
    public List<QuestionOptionDto> Options { get; set; } = new();
}

public class QuestionOptionDto : EntityDto<long>
{
    public string OptionKey { get; set; }
    public string Content { get; set; }
    public bool IsCorrect { get; set; }
}

public class ImportValidationErrorDto
{
    public string Location { get; set; }
    public string ErrorType { get; set; }
    public string Message { get; set; }
    public string Suggestion { get; set; }
}

public class ImportExamResultDto
{
    public bool Success { get; set; }
    public long? ExamId { get; set; }
    public string Message { get; set; }
    public List<ImportValidationErrorDto> Errors { get; set; } = new();
}

public class UpdateQuestionInput : EntityDto<long>
{
    public string Content { get; set; }
    public string CorrectOptionKey { get; set; }
    public string Hint { get; set; }
    public bool AllowShuffleQuestion { get; set; }
    public bool AllowShuffleAnswer { get; set; }
    public List<UpdateQuestionOptionInput> Options { get; set; } = new();
}

public class UpdateQuestionOptionInput : EntityDto<long>
{
    public string OptionKey { get; set; }
    public string Content { get; set; }
}

public class UpdatePassageGroupInput : EntityDto<long>
{
    public string Title { get; set; }
    public string ContentText { get; set; }
}

public class ImportDocxBytesInput
{
    public byte[] FileBytes { get; set; }
    public string FileName { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public int DurationMinutes { get; set; } = 75;
    public int MaxScore { get; set; } = 100;
}

public class UpdateExamMetaInput : EntityDto<long>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int DurationMinutes { get; set; }
    public int MaxScore { get; set; }
}
