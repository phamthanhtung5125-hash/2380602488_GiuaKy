using System.Collections.Generic;

namespace TOEIC.Exams.Dto;

public class ExamStatisticsOverviewDto
{
    public int TotalExams { get; set; }
    public int PublishedExams { get; set; }
    public int TotalAttempts { get; set; }
    public double OverallAverageScore { get; set; }
    public List<ExamStatItemDto> ExamStats { get; set; } = new();
    public List<TopWrongQuestionDto> TopWrongQuestions { get; set; } = new();
    public List<ScoreBucketDto> ScoreDistribution { get; set; } = new();
}

public class ExamStatItemDto
{
    public long ExamId { get; set; }
    public string Title { get; set; }
    public ExamStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public double AverageScore { get; set; }
    public double AverageCorrect { get; set; }
    public int MaxScore { get; set; }
}

public class TopWrongQuestionDto
{
    public long QuestionId { get; set; }
    public long ExamId { get; set; }
    public string ExamTitle { get; set; }
    public int PartNumber { get; set; }
    public int QuestionNumber { get; set; }
    public string QuestionContent { get; set; }
    public int TotalAttempts { get; set; }
    public int WrongCount { get; set; }
    public double WrongRatePercent { get; set; }
}

public class ScoreBucketDto
{
    public string Label { get; set; }
    public int Count { get; set; }
}
