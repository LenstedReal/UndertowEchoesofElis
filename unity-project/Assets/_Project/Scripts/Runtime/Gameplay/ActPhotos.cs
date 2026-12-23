using System;
using System.IO;
using UnityEngine;

namespace Undertow
{
    /// <summary>Opt-in record of actual play. Never changes the camera, controls or achievement profile.</summary>
    public sealed class ActPhotos : MonoBehaviour
    {
        ActRuntime act;
        string room, firstRoom;
        Vector3 first;
        float stable, delay;
        int taken;

        void Awake() => act = GetComponent<ActRuntime>();

        void LateUpdate()
        {
            if (taken >= 2 || !act || !act.Started || Game.Act != act || !Game.Settings.CaptureActPhotos ||
                !act.Player || act.Room == null || act.Player.InputLocked || Game.Paused || Game.UI.Cinematic ||
                Game.UI.ScreenCount > 0 || Game.Flow.Busy || act.Finishing || !Application.isFocused ||
                act.Player.Hidden || JumpScare.Running || KeeperAI.Dying)
            {
                stable = 0;
                return;
            }
            if (room != act.Room.Id) { room = act.Room.Id; stable = 0; }
            stable += Time.deltaTime;
            delay -= Time.deltaTime;
            if (stable < 1.7f || delay > 0 || room == firstRoom ||
                (taken == 1 && Vector3.Distance(first, act.Player.Feet) < 7f)) return;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath,"ActPhotos");
                Directory.CreateDirectory(dir);
                string name = $"Act{act.Act.Id}_{taken+1}_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.png";
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,name),1);
                first = act.Player.Feet;
                firstRoom = room;
                ++taken;
                delay = 12f;
            }
            catch (Exception ex)
            {
                Game.Warn("Chapter photo: "+ex.Message);
                enabled = false;
            }
        }
    }
}
