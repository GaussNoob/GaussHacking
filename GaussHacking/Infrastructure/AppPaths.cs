using System;
using System.IO;

namespace GaussHacking.Infrastructure
{
    /// <summary>Localiza as pastas usadas pelo app dentro do perfil do usuário.</summary>
    public static class AppPaths
    {
        private const string FolderName = "GaussHacking";

        public static string RootDirectory { get; } = EnsureDirectory(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                FolderName));

        public static string IconsDirectory { get; } = EnsureDirectory(
            Path.Combine(RootDirectory, "icons"));

        public static string DatabaseFile { get; } = Path.Combine(RootDirectory, "gausshacking.db");

        public static string LogFile { get; } = Path.Combine(RootDirectory, "gausshacking.log");

        private static string EnsureDirectory(string path)
        {
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
