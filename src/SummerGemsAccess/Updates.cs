using System;
using System.Text.RegularExpressions;
using SummerGemsAccess.Speech;
using UnityEngine;
using UnityEngine.Networking;

namespace SummerGemsAccess
{
    // Once per start, asks GitHub for the newest version's number, and says so on the title screen when it's newer
    // than this one. Nothing about the player is sent.
    internal class Updates : MonoBehaviour
    {
        private const string ManifestUrl = "https://github.com/shaysters/summer-gems-access/releases/latest/download/loadstone-release.json";
        private static readonly Regex VersionField = new Regex(@"""version""\s*:\s*""v?([0-9]+(?:\.[0-9]+){1,3})""");
        private UnityWebRequest _request;
        private string _newer;
        private float _menuSince = -1;

        private void Start()
        {
#if DEV_TOOLS
            if (Dev.Sandbox.On) { enabled = false; return; }   // tests hand in an answer of their own
#endif
            if (!Settings.UpdateCheck.On) { enabled = false; return; }
            Ask(ManifestUrl);
        }

        internal void Ask(string url)
        {
            enabled = true;
            _request = UnityWebRequest.Get(url);
            _request.timeout = 15;
            _request.SendWebRequest();
        }

        // The version in the answer, if it's newer than the one given.
        internal static string Newer(string json, string mine)
        {
            Match m = VersionField.Match(json ?? "");
            return m.Success && new Version(m.Groups[1].Value) > new Version(mine) ? m.Groups[1].Value : null;
        }

        internal void Answer(string json) { _newer = Newer(json, Plugin.Version); enabled = _newer != null; }

        private void Update()
        {
            try
            {
                if (_request != null)
                {
                    if (!_request.isDone) return;
                    if (_request.result != UnityWebRequest.Result.Success) { Plugin.Log.LogInfo("Update check skipped: " + _request.error); enabled = false; }
                    else Answer(_request.downloadHandler.text);
                    _request.Dispose(); _request = null;
                    return;
                }
                if (!Menus.OnTitle) { _menuSince = -1; return; }
                if (_menuSince < 0) _menuSince = Time.unscaledTime;
                if (Time.unscaledTime - _menuSince < 3f) return;
                Tell.Queue(Plugin.Title + " " + _newer + " is available; you have " + Plugin.Version + ". Close the game and open the installer you already have: it finds the update by itself.");
                enabled = false;
            }
            catch (Exception e) { Plugin.Log.LogInfo("Update check failed: " + e.Message); enabled = false; }
        }
    }
}
