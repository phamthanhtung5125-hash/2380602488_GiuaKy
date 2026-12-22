using System.IO;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TOEIC.Authorization;
using TOEIC.Controllers;
using TOEIC.Exams;
using TOEIC.Exams.Dto;

namespace TOEIC.Web.Controllers;

[AbpMvcAuthorize(PermissionNames.Pages_Exams)]
public class ExamsController : TOEICControllerBase
{
    private readonly ExamAppService _examAppService;
    private readonly ExamStatisticsAppService _statisticsAppService;

    public ExamsController(
        ExamAppService examAppService,
        ExamStatisticsAppService statisticsAppService)
    {
        _examAppService = examAppService;
        _statisticsAppService = statisticsAppService;
    }

    public async Task<IActionResult> Index()
    {
        var exams = await _examAppService.GetAllAsync();
        return View(exams);
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Import)]
    public async Task<IActionResult> Import(
        IFormFile file,
        string title,
        string description,
        int durationMinutes = 75,
        int maxScore = 100)
    {
        if (file == null || file.Length == 0)
        {
            return Json(new ImportExamResultDto
            {
                Success = false,
                Message = "Vui lòng chọn file .docx để tải lên."
            });
        }

        if (!Path.GetExtension(file.FileName).Equals(".docx", System.StringComparison.OrdinalIgnoreCase))
        {
            return Json(new ImportExamResultDto
            {
                Success = false,
                Message = "Chỉ hỗ trợ định dạng file Word (.docx)."
            });
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var result = await _examAppService.ImportFromDocxBytesAsync(new ImportDocxBytesInput
        {
            FileBytes = ms.ToArray(),
            FileName = file.FileName,
            Title = title,
            Description = description,
            DurationMinutes = durationMinutes,
            MaxScore = maxScore
        });

        return Json(result);
    }

    public async Task<IActionResult> Preview(long id)
    {
        var detail = await _examAppService.GetDetailAsync(id);
        return View(detail);
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task<IActionResult> UpdateMeta([FromBody] UpdateExamMetaInput input)
    {
        await _examAppService.UpdateExamMetaAsync(input);
        return Json(new { success = true, message = "Đã cập nhật thông tin đề thi." });
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task<IActionResult> UpdatePassage([FromBody] UpdatePassageGroupInput input)
    {
        await _examAppService.UpdatePassageGroupAsync(input);
        return Json(new { success = true, message = "Đã cập nhật bài đọc." });
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task<IActionResult> UpdateQuestion([FromBody] UpdateQuestionInput input)
    {
        await _examAppService.UpdateQuestionAsync(input);
        return Json(new { success = true, message = "Đã cập nhật câu hỏi." });
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Publish)]
    public async Task<IActionResult> Publish(long id)
    {
        await _examAppService.PublishAsync(id);
        return Json(new { success = true, message = "Xuất bản đề thi thành công! Đã trộn đề và mở cho sinh viên." });
    }

    [HttpPost]
    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task<IActionResult> Delete(long id)
    {
        await _examAppService.DeleteAsync(id);
        return Json(new { success = true, message = "Đã xóa đề thi." });
    }

    [AbpMvcAuthorize(PermissionNames.Pages_Exams_Statistics)]
    public async Task<IActionResult> Statistics(long? examId = null)
    {
        var overview = await _statisticsAppService.GetOverviewAsync(examId);
        ViewBag.SelectedExamId = examId;
        return View(overview);
    }
}
