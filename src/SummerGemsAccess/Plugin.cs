using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    [BepInPlugin(Id, Title, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "shaysters.summergems.access";
        public const string Title = "Summer Gems Access";
        public const string Version = "0.9.1";

        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            PrismOutput.Start(Path.GetDirectoryName(typeof(Plugin).Assembly.Location));
#if DEV_TOOLS
            Dev.Sandbox.Start();   // before anything reads the settings
#endif
            // The mod's parts live on an object of their own, so a scene change can't take them away.
            var host = new GameObject("SummerGemsAccess") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
#if DEV_TOOLS
            if (Dev.Sandbox.On) host.AddComponent<Dev.DevServer>();
#endif
            Settings.Load();
            host.AddComponent<Story>();   // first: it notices new scenes for the others
            host.AddComponent<Controls>(); host.AddComponent<Sounds>(); host.AddComponent<SettingsMenu>(); host.AddComponent<Menus>(); host.AddComponent<Keys>();
            host.AddComponent<Scanner>(); host.AddComponent<Guide>(); host.AddComponent<Walk>(); host.AddComponent<Updates>(); host.AddComponent<HeldKeys>();
            SafePatch.All(new Harmony(Id), typeof(Plugin).Assembly, Log);
            Log.LogInfo(Title + " " + Version + " loaded, Unity " + Application.unityVersion + ".");
        }
    }

}
