//

using AutoHitCounter.Interfaces;
using static AutoHitCounter.Games.DS.DSOffsets;

namespace AutoHitCounter.Games.DS;

public class DSSettingsService(IMemoryService memoryService)
{
    public void ToggleNoLogo(bool isEnabled) =>
        memoryService.WriteBytes(Patches.NoLogo,
            isEnabled ? [0x90, 0x90, 0x90, 0x90, 0x90, 0x90] : [0x89, 0x90, 0x0C, 0x01, 0x00, 0x00]);
}
