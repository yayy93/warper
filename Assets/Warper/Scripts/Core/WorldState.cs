using Warper.Data;

namespace Warper.Core
{
    /// <summary>Where and when the player currently is.</summary>
    public static class WorldState
    {
        public static bool InStation = true;
        public static SiteDef Site;
        public static EraId Era = EraId.Present;
        public static LayerDef Layer;
        public static string SiteId => Site?.Id;
    }
}
