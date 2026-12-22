using System;
using System.IO;

namespace TOEIC.Exams;

public static class ExamStoragePaths
{
    public static string GetPassageImagesRoot()
    {
        // Shared across Web.Mvc and Web.Host regardless of which app starts
        var baseDir = AppContext.BaseDirectory;
        var root = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "App_Data", "PassageImages"));
        if (!Directory.Exists(root))
        {
            Directory.CreateDirectory(root);
        }
        return root;
    }
}
