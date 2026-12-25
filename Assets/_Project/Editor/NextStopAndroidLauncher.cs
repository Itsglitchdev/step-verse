using System.IO;
using UnityEditor.Android;

namespace StepVerse.Editor
{
    public sealed class NextStopAndroidLauncher : IPostGenerateGradleAndroidProject
    {
        private const string IconPath = "Assets/_Project/Art/NextStop/Launcher Icon.png";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string launcher = Path.Combine(Directory.GetParent(path).FullName, "launcher", "src", "main", "res");
            if (!File.Exists(IconPath))
            {
                throw new FileNotFoundException("The Next Stop launcher icon is missing.", IconPath);
            }

            string mipmap = Path.Combine(launcher, "mipmap-mdpi");
            Directory.CreateDirectory(mipmap);
            File.Copy(IconPath, Path.Combine(mipmap, "app_icon.png"), true);
            File.Copy(IconPath, Path.Combine(mipmap, "ic_launcher_foreground.png"), true);
            File.Copy(IconPath, Path.Combine(mipmap, "ic_launcher_background.png"), true);
        }
    }
}
