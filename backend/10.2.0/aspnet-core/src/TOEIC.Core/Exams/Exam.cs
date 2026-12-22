using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities.Auditing;

namespace TOEIC.Exams;

public enum ExamStatus
{
    Draft = 0,
    Published = 1
}

public class Exam : FullAuditedEntity<long>
{
    public const int MaxTitleLength = 256;
    public const int MaxDescriptionLength = 1000;
    public const int MaxFileNameLength = 256;

    [Required]
    [MaxLength(MaxTitleLength)]
    public string Title { get; set; }

    [MaxLength(MaxDescriptionLength)]
    public string Description { get; set; }

    public int DurationMinutes { get; set; } = 75;

    public int TotalQuestions { get; set; } = 100;

    public int MaxScore { get; set; } = 100;

    public ExamStatus Status { get; set; } = ExamStatus.Draft;

    public DateTime? PublishedAt { get; set; }

    [MaxLength(MaxFileNameLength)]
    public string SourceFileName { get; set; }

    public ICollection<ExamPart> Parts { get; set; } = new List<ExamPart>();
    public ICollection<PublishedExamVersion> PublishedVersions { get; set; } = new List<PublishedExamVersion>();
    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}
