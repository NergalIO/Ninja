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
        Music_Stealth = 101,
        Music_Chasing = 102,

        // SFX
        Sfx_Footstep = 300,
        Sfx_GuardAlert = 301,
        Sfx_DoorOpen = 302,
        Sfx_DoorClose = 303,
        Sfx_LockerInteraction = 304,
    }
}