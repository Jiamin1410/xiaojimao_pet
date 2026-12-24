using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        internal static void CheckAppFeatures(string file)
        {
            // 1. Save path resolution: AppData by default, portable when local save exists.
            string tempRoot = Path.Combine(Path.GetTempPath(), "xjm-storage-" + Guid.NewGuid().ToString("N"));
            string appDir = Path.Combine(tempRoot, "app");
            string appData = Path.Combine(tempRoot, "appdata");
            Directory.CreateDirectory(appDir);
            Directory.CreateDirectory(appData);
            try
            {
                string fresh = PetStorage.ResolveStatePath(appDir, appData);
                string expectedRoaming = Path.Combine(Path.Combine(appData, "XiaoJiMao"), "pet-state.txt");
                Tests.Check(string.Equals(fresh, expectedRoaming, StringComparison.OrdinalIgnoreCase), "fresh install uses AppData save path");
                var state = new PetAttributes { Affection = 42, AutoHideFullscreen = false };
                Tests.Check(state.Save(fresh) && File.Exists(fresh), "save auto-creates AppData directory");
                var loaded = PetAttributes.Load(fresh);
                Tests.Check(loaded.Affection == 42 && !loaded.AutoHideFullscreen, "AutoHideFullscreen persists");
                Tests.Check(string.Equals(PetStorage.CrashLogPath(fresh), Path.Combine(Path.GetDirectoryName(fresh), "crash.log"), StringComparison.OrdinalIgnoreCase),
                    "crash log sits beside resolved save");

                string localSave = Path.Combine(appDir, "pet-state.txt");
                File.WriteAllText(localSave, "Hunger=55");
                Tests.Check(string.Equals(PetStorage.ResolveStatePath(appDir, appData), localSave, StringComparison.OrdinalIgnoreCase),
                    "existing local save keeps portable mode");
                Tests.Check(PetAttributes.Load(localSave).AutoHideFullscreen, "legacy save defaults AutoHideFullscreen on");
                Tests.Check(string.Equals(PetStorage.ResolveStatePath(appDir, ""), localSave, StringComparison.OrdinalIgnoreCase),
                    "empty AppData falls back to app folder");
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }

            // 2. AutoStart command formatting and HKCU registry roundtrip on isolated test key.
            string fakeExe = @"C:\Program Files\XiaoJiMao\XiaoJiMao.exe";
            string cmd = AutoStart.FormatCommand(fakeExe);
            Tests.Check(cmd == "\"" + fakeExe + "\"", "startup command quotes path");
            Tests.Check(AutoStart.MatchesPath(cmd, fakeExe) && AutoStart.MatchesPath(fakeExe.ToLowerInvariant(), fakeExe) &&
                !AutoStart.MatchesPath(@"C:\Other\XiaoJiMao.exe", fakeExe), "startup path matching");
            string testKey = @"Software\XiaoJiMaoDesktopPet_Test_" + Guid.NewGuid().ToString("N");
            try
            {
                Tests.Check(!AutoStart.IsEnabled(fakeExe, testKey), "startup initially off");
                Tests.Check(AutoStart.SetEnabled(true, fakeExe, testKey) && AutoStart.IsEnabled(fakeExe, testKey), "startup enables");
                Tests.Check(!AutoStart.IsEnabled(@"D:\Moved\XiaoJiMao.exe", testKey), "moved executable is not treated as registered");
                Tests.Check(AutoStart.SetEnabled(false, fakeExe, testKey) && !AutoStart.IsEnabled(fakeExe, testKey), "startup disables");
            }
            finally
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(testKey, false); } catch { }
            }

            // 3. Fullscreen detection geometry and exclusions.
            Rect monitor = new Rect(0, 0, 1920, 1080);
            Tests.Check(FullscreenMonitor.CoversScreen(new Rect(0, 0, 1920, 1080), monitor, "UnrealWindow", false, false),
                "fullscreen app detected");
            Tests.Check(FullscreenMonitor.CoversScreen(new Rect(1, 1, 1918, 1078), monitor, "Chrome_WidgetWin_1", false, false),
                "borderless fullscreen within tolerance detected");
            Tests.Check(!FullscreenMonitor.CoversScreen(new Rect(0, 0, 1920, 1040), monitor, "Chrome_WidgetWin_1", false, false),
                "maximized window above taskbar is not fullscreen");
            Tests.Check(!FullscreenMonitor.CoversScreen(monitor, monitor, "WorkerW", false, false) &&
                !FullscreenMonitor.CoversScreen(monitor, monitor, "Progman", false, false) &&
                !FullscreenMonitor.CoversScreen(monitor, monitor, "Shell_TrayWnd", false, false),
                "desktop shell windows excluded from fullscreen");
            Tests.Check(!FullscreenMonitor.CoversScreen(monitor, monitor, "HwndWrapper", true, false) &&
                !FullscreenMonitor.CoversScreen(monitor, monitor, "SomeApp", false, true),
                "own process and shell handles excluded from fullscreen");

            // 4. Fullscreen hide/restore respects manual HidePet and bilingual menus expose new options.
            File.WriteAllText(file, "Hunger=60\nDesktopCalls=false\nAutoHideFullscreen=true");
            var pet = new PetWindow(file);
            try
            {
                pet.Show();
                Tests.Check(pet.IsVisible, "pet starts visible");
                pet.ApplyFullscreenState(true);
                Tests.Check(!pet.IsVisible && pet.fullscreenHidden && !pet.userHidden, "fullscreen hides pet");
                pet.ApplyFullscreenState(false);
                Tests.Check(pet.IsVisible && !pet.fullscreenHidden, "exiting fullscreen restores pet");

                pet.HidePet();
                Tests.Check(!pet.IsVisible && pet.userHidden, "manual hide sets userHidden");
                pet.ApplyFullscreenState(true);
                pet.ApplyFullscreenState(false);
                Tests.Check(!pet.IsVisible && pet.userHidden, "fullscreen exit does not override manual hide");

                var zhItems = pet.ContextMenu.Items.OfType<MenuItem>().Select(m => (string)m.Header).ToArray();
                Tests.Check(zhItems.Length == 10 &&
                    zhItems.Contains("性格档案") && zhItems.Contains("自主走动") &&
                    zhItems.Contains("自动跳窗") && zhItems.Contains("互动音效") &&
                    zhItems.Contains("全屏时自动隐藏") && zhItems.Contains("开机自启") &&
                    !zhItems.Contains("安静陪伴") && !zhItems.Contains("打开存档文件夹") &&
                    !zhItems.Contains("🍖 喂食") && !zhItems.Contains("🍲 小厨房") &&
                    !zhItems.Contains("跳到窗口顶上") && !zhItems.Contains("落回任务栏"),
                    "Chinese context menu has exact streamlined 10 items");
                pet.SwitchLanguage();
                var enItems = pet.ContextMenu.Items.OfType<MenuItem>().Select(m => (string)m.Header).ToArray();
                Tests.Check(enItems.Length == 10 &&
                    enItems.Contains("Personality") && enItems.Contains("Roam freely") &&
                    enItems.Contains("Auto window perch") && enItems.Contains("Sound effects") &&
                    enItems.Contains("Hide in fullscreen") && enItems.Contains("Start with Windows"),
                    "English context menu has exact streamlined 10 items");
            }
            finally
            {
                pet.Close();
                Lang.English = false;
            }

            // 5. Multi-monitor monitor selection (including negative/secondary and unplugged fallback).
            Rect primary = new Rect(0, 0, 1920, 1040);
            Rect rightMon = new Rect(1920, 0, 2560, 1400);
            Rect leftMon = new Rect(-1920, 0, 1920, 1040);
            Rect[] monitors = new[] { primary, rightMon, leftMon };
            Tests.Check(PetController.PickMonitor(new Point(2400, 500), monitors, primary) == rightMon, "selects right secondary monitor");
            Tests.Check(PetController.PickMonitor(new Point(-500, 400), monitors, primary) == leftMon, "selects negative-X left monitor");
            Tests.Check(PetController.PickMonitor(new Point(6000, 500), new[] { primary }, primary) == primary, "unplugged monitor falls back to nearest connected");
            Tests.Check(PetController.PickMonitor(new Point(100, 100), new Rect[0], primary) == primary, "empty monitor list uses fallback");

            // 6. Sound synthesis WAV integrity, audible peak, & SoundEnabled/WindowPerching persistence.
            foreach (SoundKind kind in Enum.GetValues(typeof(SoundKind)))
            {
                float[] samples = PetSound.BuildSamples(kind);
                float peak = samples.Max(s => Math.Abs(s));
                Tests.Check(samples.Length >= 44100 * 0.16 && peak >= 0.25f && peak <= 1.0f,
                    "audible non-clipping clip for " + kind);
                byte[] wav = PetSound.BuildWav(kind);
                Tests.Check(wav.Length > 44 && wav[0] == 'R' && wav[1] == 'I' && wav[2] == 'F' && wav[3] == 'F' &&
                    wav[8] == 'W' && wav[9] == 'A' && wav[10] == 'V' && wav[11] == 'E',
                    "valid synthesized WAV header for " + kind);
            }
            var prefs = new PetAttributes { SoundEnabled = false, WindowPerching = false };
            Tests.Check(prefs.Save(file) && !PetAttributes.Load(file).SoundEnabled && !PetAttributes.Load(file).WindowPerching,
                "SoundEnabled=false and WindowPerching=false persist");
            File.WriteAllText(file, "Hunger=70");
            var defaults = PetAttributes.Load(file);
            Tests.Check(defaults.SoundEnabled && defaults.WindowPerching, "legacy save defaults SoundEnabled and WindowPerching on");

            // 7. WindowScanner occlusion, drag-snap, and fall-through exclusion.
            var frontWin = new PerchTarget { Handle = new IntPtr(101), Title = "Front", Bounds = new Rect(200, 180, 500, 400) };
            var backWin = new PerchTarget { Handle = new IntPtr(102), Title = "Back", Bounds = new Rect(100, 300, 800, 500) };
            var zOrder = new System.Collections.Generic.List<PerchTarget> { frontWin, backWin };
            Tests.Check(!WindowScanner.IsOccluded(frontWin.Handle, 400, 180, zOrder), "front window top is unoccluded");
            Tests.Check(WindowScanner.IsOccluded(backWin.Handle, 400, 300, zOrder), "back window covered by front window is occluded");
            Tests.Check(!WindowScanner.IsOccluded(backWin.Handle, 800, 300, zOrder), "exposed wing of back window is unoccluded");
            Tests.Check(WindowScanner.FindSnapTarget(400, 195, 38, zOrder, 24) == frontWin, "drag near front window snaps");
            Tests.Check(WindowScanner.FindSnapTarget(400, 305, 38, zOrder, 24) == null, "occluded window edge does not snap");
            Tests.Check(WindowScanner.FindSnapTarget(800, 270, 38, zOrder, 60) == backWin, "drag snaps above the exposed part of a window");
            Tests.Check(WindowScanner.FindSnapTarget(800, 260, 38, zOrder, 60) == null, "release away from the edge misses the window");
            Tests.Check(WindowScanner.FindFallTarget(400, 180, 184, zOrder, 24, frontWin.Handle) == null, "ignoring departed window prevents immediate re-catch");
            Tests.Check(WindowScanner.FindFallTarget(800, 290, 310, zOrder, 24, frontWin.Handle) == backWin, "falling lands on unoccluded lower window");

            // 8. Autonomous random window selection avoids current perched window and occluded centers.
            var sideWin = new PerchTarget { Handle = new IntPtr(103), Title = "Side", Bounds = new Rect(900, 220, 400, 300) };
            var pickPool = new System.Collections.Generic.List<PerchTarget> { frontWin, backWin, sideWin };
            var rng = new Random(42);
            var area = new Rect(0, 0, 1920, 1040);
            var browser = WindowScanner.CreateTarget(new IntPtr(104), "Browser", area, area);
            var folder = WindowScanner.CreateTarget(backWin.Handle, "Folder", backWin.Bounds, area);
            var covered = new System.Collections.Generic.List<PerchTarget> { browser, folder };
            Tests.Check(WindowScanner.FindSnapTarget(400, 300, 38, covered, 60) == null, "drag cannot attach to a hidden folder");
            Tests.Check(PetController.PickRandomWindow(covered, IntPtr.Zero, rng) == null,
                "maximized browser blocks jumps to the folder behind it");
            Tests.Check(WindowScanner.FindSnapTarget(400, 0, 38, covered, 24) == null,
                "maximized browser cannot be a snap target");
            Tests.Check(WindowScanner.FindFallTarget(400, -5, 310, covered, 24, IntPtr.Zero) == null,
                "fall skips both the maximized browser and the covered folder");
            covered.Reverse();
            Tests.Check(PetController.PickRandomWindow(covered, IntPtr.Zero, rng) == folder,
                "folder brought to the front is available again");
            for (int i = 0; i < 20; i++)
            {
                PerchTarget picked = PetController.PickRandomWindow(pickPool, frontWin.Handle, rng);
                Tests.Check(picked != null && picked.Handle != frontWin.Handle && picked.Handle == sideWin.Handle,
                    "random window picker skips current perched window and center-occluded back window");
            }
        }
    }
}
