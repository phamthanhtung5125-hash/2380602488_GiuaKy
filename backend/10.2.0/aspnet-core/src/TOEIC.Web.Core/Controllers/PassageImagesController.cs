using System.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TOEIC.Exams;

namespace TOEIC.Controllers
{
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class PassageImagesController : TOEICControllerBase
    {
        [HttpGet("{folder}/{fileName}")]
        public IActionResult Get(string folder, string fileName)
        {
            if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(fileName) ||
                folder.Contains("..") || fileName.Contains(".."))
            {
                return BadRequest();
            }

            var path = Path.Combine(ExamStoragePaths.GetPassageImagesRoot(), folder, fileName);
            if (!System.IO.File.Exists(path))
            {
                return NotFound();
            }

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            var contentType = ext == ".jpg" || ext == ".jpeg" ? "image/jpeg"
                : ext == ".gif" ? "image/gif"
                : ext == ".webp" ? "image/webp"
                : "image/png";

            return PhysicalFile(path, contentType);
        }
    }
}
