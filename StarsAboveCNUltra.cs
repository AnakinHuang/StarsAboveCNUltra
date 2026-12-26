using Terraria.ModLoader;

namespace StarsAboveCNUltra;

public sealed class StarsAboveCNUltra : Mod
{
    public override void Load()
    {
        if (ModLoader.TryGetMod("StarsAbove", out Mod original))
            LiteralOverlay.Install(this, original);
    }
}
