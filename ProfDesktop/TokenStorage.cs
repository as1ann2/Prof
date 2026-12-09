using System;
using System.IO;

namespace ProfDesktop;

public static class TokenStorage
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ToirProf", "token.txt");

    public static void Save(string token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, token);
    }

    public static string? Load()
    {
        if (!File.Exists(FilePath)) return null;
        return File.ReadAllText(FilePath);
    }

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}