using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using TOEIC.Authorization;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams;

[AbpAuthorize(PermissionNames.Pages_Exams_Statistics)]
public class ExamStatisticsAppService : ApplicationService
{
    private readonly IRepository<Exam, long> _examRepo;
    private readonly IRepository<ExamAttempt, long> _attemptRepo;
    private readonly IRepository<AttemptAnswer, long> _answerRepo;

    public ExamStatisticsAppService(
        IRepository<Exam, long> examRepo,
        IRepository<ExamAttempt, long> attemptRepo,
        IRepository<AttemptAnswer, long> answerRepo)
    {
        _examRepo = examRepo;
        _attemptRepo = attemptRepo;
        _answerRepo = answerRepo;
    }

    public async Task<ExamStatisticsOverviewDto> GetOverviewAsync(long? examId = null)
    {
        var exams = await _examRepo.GetAll().OrderByDescending(e => e.CreationTime).ToListAsync();

        var completedAttemptsQuery = _attemptRepo.GetAll()
            .Where(a => a.Status != AttemptStatus.InProgress);

        if (examId.HasValue)
        {
            completedAttemptsQuery = completedAttemptsQuery.Where(a => a.ExamId == examId.Value);
        }

        var attempts = await completedAttemptsQuery.ToListAsync();

        var examStats = exams.Select(e =>
        {
            var eAttempts = attempts.Where(a => a.ExamId == e.Id).ToList();
            return new ExamStatItemDto
            {
                ExamId = e.Id,
                Title = e.Title,
                Status = e.Status,
                AttemptCount = eAttempts.Count,
                AverageScore = eAttempts.Any() ? Math.Round(eAttempts.Average(a => a.Score), 1) : 0,
                AverageCorrect = eAttempts.Any() ? Math.Round(eAttempts.Average(a => a.CorrectCount), 1) : 0,
                MaxScore = e.MaxScore
            };
        }).ToList();

        // Top 10 most-wrong questions
        var answersQuery = _answerRepo.GetAll()
            .Include(a => a.Question)
                .ThenInclude(q => q.ExamPart)
            .Include(a => a.Question)
                .ThenInclude(q => q.Exam)
            .Where(a => a.ExamAttempt.Status != AttemptStatus.InProgress);

        if (examId.HasValue)
        {
            answersQuery = answersQuery.Where(a => a.ExamAttempt.ExamId == examId.Value);
        }

        var topWrong = await answersQuery
            .GroupBy(a => new
            {
                a.QuestionId,
                a.Question.ExamId,
                ExamTitle = a.Question.Exam.Title,
                a.Question.ExamPart.PartNumber,
                a.Question.QuestionNumber,
                a.Question.Content
            })
            .Select(g => new
            {
                g.Key.QuestionId,
                g.Key.ExamId,
                g.Key.ExamTitle,
                g.Key.PartNumber,
                g.Key.QuestionNumber,
                g.Key.Content,
                Total = g.Count(),
                Wrong = g.Count(x => !x.IsCorrect)
            })
            .Where(x => x.Wrong > 0)
            .OrderByDescending(x => x.Wrong)
            .ThenByDescending(x => (double)x.Wrong / x.Total)
            .Take(10)
            .ToListAsync();

        var topWrongDtos = topWrong.Select(x => new TopWrongQuestionDto
        {
            QuestionId = x.QuestionId,
            ExamId = x.ExamId,
            ExamTitle = x.ExamTitle,
            PartNumber = x.PartNumber,
            QuestionNumber = x.QuestionNumber,
            QuestionContent = string.IsNullOrWhiteSpace(x.Content) ? $"Part {x.PartNumber} - Câu {x.QuestionNumber}" : x.Content,
            TotalAttempts = x.Total,
            WrongCount = x.Wrong,
            WrongRatePercent = x.Total > 0 ? Math.Round(x.Wrong * 100.0 / x.Total, 1) : 0
        }).ToList();

        // Score distribution buckets (thang 100)
        var buckets = new List<ScoreBucketDto>
        {
            new() { Label = "0 - 19", Count = attempts.Count(a => a.Score < 20) },
            new() { Label = "20 - 39", Count = attempts.Count(a => a.Score >= 20 && a.Score < 40) },
            new() { Label = "40 - 59", Count = attempts.Count(a => a.Score >= 40 && a.Score < 60) },
            new() { Label = "60 - 79", Count = attempts.Count(a => a.Score >= 60 && a.Score < 80) },
            new() { Label = "80 - 100", Count = attempts.Count(a => a.Score >= 80) }
        };

        return new ExamStatisticsOverviewDto
        {
            TotalExams = exams.Count,
            PublishedExams = exams.Count(e => e.Status == ExamStatus.Published),
            TotalAttempts = attempts.Count,
            OverallAverageScore = attempts.Any() ? Math.Round(attempts.Average(a => a.Score), 1) : 0,
            ExamStats = examStats,
            TopWrongQuestions = topWrongDtos,
            ScoreDistribution = buckets
        };
    }
}
