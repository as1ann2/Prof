using System;
using System.IO;

namespace ProfDesktop;

public static class Logger
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ToirProf", "log.txt");

    public static void Error(string message, Exception? ex = null)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + message
                          + (ex != null ? " | " + ex : "") + Environment.NewLine;
            File.AppendAllText(FilePath, line);
        }
        catch
        {
            
        }
    }
}