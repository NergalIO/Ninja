using System;

namespace Ninja.Core.Audio.Models
{
    public enum AudioId
    {
        None = 0,

        // UI
        Ui_Click = 1,
        Ui_Back = 2,

        // Music
        Music_Menu = 100,

        // Ambience
        Ambience_Room = 200,
        Ambience_Stealth = 201,
        Ambience_Alarm = 202,

        // SFX
        Sfx_Footstep = 300,
        Sfx_GuardAlert = 301,
        Sfx_UnlockDoor = 302,
        Sfx_Thunder = 303,
        Sfx_Rain = 304,
    }
}