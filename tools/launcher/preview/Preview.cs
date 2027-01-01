using System;
using System.Drawing;
using System.IO;
using ArpgGameLauncher;

/// <summary>Draws the launcher's window in each of its states into PNG files, without Windows: scripts/launcher_preview.sh.</summary>
internal static class Preview
{
    private static string _assets, _out;

    private static void Main(string[] args)
    {
        _assets = args[0];
        _out = args[1];
        foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
        {
            Shot($"ready_{scale * 100:0}", scale, 4f, Ready);
        }

        Shot("hover", 1f, 6f, v =>
        {
            Ready(v);
            v.HoverPlay = v.HoverClose = v.HoverFolder = true;
        });
        Shot("checking", 1f, 3f, v => v.Detail = "Installed v0.1.213");
        Shot("downloading", 1f, 8f, v => Set(v, LauncherPhase.Downloading, "Updating from v0.1.213 to v0.1.214", 0.43, "Installed v0.1.213"));
        Shot("choose", 1f, 5f, v =>
        {
            Set(v, LauncherPhase.ChooseFolder, @"Install to: C:\Users\Somebody\AppData\Local\A folder with a long name\Games\ArpgGame", 0, "Not installed yet, 48.2 GB free");
            v.ChangeVisible = v.HoverChange = true;
        });
        Shot("choose_cyrillic", 1f, 5f, v =>
        {
            Set(v, LauncherPhase.ChooseFolder, @"Install to: D:\Игры\ArpgGame", 0, "Not installed yet, 48.2 GB free");
            v.ChangeVisible = true;
        });
        Shot("denied", 1.5f, 7f, v =>
        {
            Set(v, LauncherPhase.ChooseFolder, "No permission to write there, pick another folder", 0, "Not installed yet, 48.2 GB free");
            v.ChangeVisible = v.StatusIsError = true;
        });
        Shot("failed", 1f, 7f, v => Set(v, LauncherPhase.Failed, "Couldn't replace the game files. Is the game still running? The process cannot access the file.", 0, "Installed v0.1.213"));
    }

    private static void Ready(LauncherView v)
    {
        Set(v, LauncherPhase.Ready, "Ready to play, you have the latest version", 1, "Version v0.1.214");
        v.CanPlay = true;
    }

    private static void Set(LauncherView v, LauncherPhase phase, string status, double progress, string detail)
    {
        v.Phase = phase;
        v.Status = status;
        v.Progress = progress;
        v.Detail = detail;
    }

    private static void Shot(string name, float scale, float seconds, Action<LauncherView> set)
    {
        using (Image art = Image.FromFile(Path.Combine(_assets, "background.png")))
        using (Stream letters = File.OpenRead(Path.Combine(_assets, "letters.png")))
        using (Stream index = File.OpenRead(Path.Combine(_assets, "letters.txt")))
        using (var view = new LauncherView(art, letters, index))
        using (var picture = new Bitmap((int)(LauncherView.Width * scale), (int)(LauncherView.Height * scale)))
        using (Graphics g = Graphics.FromImage(picture))
        {
            set(view);
            for (float t = 0f; t < seconds; t += 1f / 30f)
            {
                view.Tick(1f / 30f);
            }

            view.Paint(g, scale);
            picture.Save(Path.Combine(_out, name + ".png"));
        }
    }
}
