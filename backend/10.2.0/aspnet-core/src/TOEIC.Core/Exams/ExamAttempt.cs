using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;
using TOEIC.Authorization.Users;

namespace TOEIC.Exams;

public enum AttemptStatus
{
    InProgress = 0,
    Submitted = 1,
    AutoSubmitted = 2
}

public class ExamAttempt : Entity<long>
{
    public long ExamId { get; set; }
    public Exam Exam { get; set; }

    public long PublishedExamVersionId { get; set; }
    public PublishedExamVersion PublishedExamVersion { get; set; }

    public long UserId { get; set; }
    public User User { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public int TimeSpentSeconds { get; set; }

    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;

    public int CorrectCount { get; set; }

    public int WrongCount { get; set; }

    public int SkippedCount { get; set; }

    public int Score { get; set; }

    public ICollection<AttemptAnswer> Answers { get; set; } = new List<AttemptAnswer>();
}

public class AttemptAnswer : Entity<long>
{
    public long ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; }

    public long QuestionId { get; set; }
    public Question Question { get; set; }

    public long? SelectedOptionId { get; set; }
    public QuestionOption SelectedOption { get; set; }

    [MaxLength(1)]
    public string SelectedDisplayKey { get; set; }

    public bool IsCorrect { get; set; }
}
