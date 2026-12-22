using Abp.AspNetCore.Mvc.Authorization;
using TOEIC.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace TOEIC.Web.Controllers;

[AbpMvcAuthorize]
public class HomeController : TOEICControllerBase
{
    // Trang chủ của web giảng viên chính là trang Quản lý đề thi (bỏ dashboard mẫu của template).
    public ActionResult Index()
    {
        return RedirectToAction("Index", "Exams");
    }
}