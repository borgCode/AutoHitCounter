//

namespace AutoHitCounter.Games.DS;

public static class DSOffsets
{
    public static class WorldChrMan
    {
        public static nint Base;

        public const int PlayerIns = 0x3C;
    }

    public static class GameDataMan
    {
        public static nint Base;

        public const int Igt = 0x68;
    }

    public static class EventFlagMan
    {
        public static nint Base;
    }

    public static class Hooks
    {
        public static nint ProcessHit;
        public static nint ApplySpEffectAndProcessStatus;
        public static nint FallDamage;
        public static nint FallHeight;
        public static nint EnvDamage;
        public static nint SpEffectHpCheck;
        public static nint KillBox;
        public static nint SetEvent;
        public static nint EmevdSetEvent;
        public static nint StartNewGame;
    }

    public static class Functions
    {
        public static nint ProcessHit;
        public static nint ApplySpEffectAndProcessStatus;
        public static nint FallDamage;
        public static nint ApplyHpDelta;
        public static nint SetHp;
        public static nint KillBox;
    }

    public static class Patches
    {
        public static nint NoLogo;
    }

    public static void Initialize(nint moduleBase)
    {
        WorldChrMan.Base = moduleBase + 0xF7D644;
        GameDataMan.Base = moduleBase + 0xF78700;
        EventFlagMan.Base = moduleBase + 0xF7D7D4;

        Hooks.ProcessHit = moduleBase + 0xA80662;
        Hooks.ApplySpEffectAndProcessStatus = moduleBase + 0xA7EA70;
        Hooks.FallDamage = moduleBase + 0xA8004D;
        Hooks.FallHeight = moduleBase + 0xA3A83F;
        Hooks.EnvDamage = moduleBase + 0xA6C063;
        Hooks.SpEffectHpCheck = moduleBase + 0xA72EF4;
        Hooks.KillBox = moduleBase + 0xAC27B3;
        Hooks.SetEvent = moduleBase + 0x938CB0;
        Hooks.EmevdSetEvent = moduleBase + 0x7BEEC4;
        Hooks.StartNewGame = moduleBase + 0xAECA90;

        Functions.ProcessHit = moduleBase + 0xA7FC80;
        Functions.ApplySpEffectAndProcessStatus = moduleBase + 0xA6B320;
        Functions.FallDamage = moduleBase + 0xA7FEF0;
        Functions.ApplyHpDelta = moduleBase + 0xA6A390;
        Functions.SetHp = moduleBase + 0xA688E0;
        Functions.KillBox = moduleBase + 0xA68CB0;

        Patches.NoLogo = moduleBase + 0xAE5919;
    }
}
