using System;
using System.IO;
using System.Linq;
using System.Net;
using UnityEngine;

namespace GullyVerse.Multiplayer
{
    internal sealed class LanRuntime : MonoBehaviour
    {
        private LanServer server;
        private float debt;
        private string stopFile;
        private float nextStopPoll, quitAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var motor = FindFirstObjectByType<CharacterMotor>();
            var pitch = FindObjectsByType<NeighbourhoodSite>(FindObjectsSortMode.None)
                .FirstOrDefault(site => site.Id == "neem-gali.cricket.street-01");
            if (motor == null || pitch == null) return;
            string[] args = Environment.GetCommandLineArgs();
            var root = new GameObject("Neem Gali LAN");
            if (!args.Contains("-gullyServer"))
            {
                root.AddComponent<LanClient>().Initialize(motor,pitch,args);
                return;
            }
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.enabled = false;
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) listener.enabled = false;
            foreach (var audio in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) audio.enabled = false;
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None)) animator.enabled = false;
            motor.enabled = false;
            motor.GetComponent<CharacterInput>().enabled = false;
            motor.GetComponent<CharacterController>().enabled = false;
            motor.GetComponent<NeighbourhoodGuide>().enabled = false;
            int.TryParse(Arg(args,"-gullyPort",LanProtocol.Port.ToString()),out int port);
            if (!IPAddress.TryParse(Arg(args,"-gullyBind","127.0.0.1"),out var address) || !LanProtocol.TrustedAddress(address) || port < 1 || port > 65535)
            {
                Debug.LogError("Invalid GullyVerse LAN listen address or port.");
                Application.Quit(2);
                return;
            }
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            try
            {
                var runtime = root.AddComponent<LanRuntime>();
                runtime.stopFile = Arg(args,"-gullyStopFile","");
                runtime.server = new LanServer(address,port,motor.GetComponent<CharacterController>(),pitch);
            }
            catch (System.Net.Sockets.SocketException error)
            {
                Debug.LogError($"GullyVerse server could not listen: {error.Message}");
                Application.Quit(2);
            }
        }

        internal static string Arg(string[] args,string name,string fallback)
        {
            int index = Array.IndexOf(args,name);
            return index >= 0 && index+1 < args.Length ? args[index+1] : fallback;
        }

        private void Update()
        {
            if (server == null) return;
            float now = Time.unscaledTime;
            if (quitAt > 0)
            {
                if (now >= quitAt)
                {
                    Debug.Log("LAN shutdown complete");
                    Application.Quit();
                }
                return;
            }
            if (!string.IsNullOrEmpty(stopFile) && now >= nextStopPoll)
            {
                nextStopPoll = now+.25f;
                if (File.Exists(stopFile))
                {
                    server.BeginShutdown();
                    quitAt = now+.35f;
                    return;
                }
            }
            const float step = 1f/LanProtocol.TickRate;
            debt = Mathf.Min(debt+Time.unscaledDeltaTime,step*6);
            while (debt >= step)
            {
                debt -= step;
                server.Step();
            }
        }

        private void OnDestroy() => server?.Dispose();
    }
}
