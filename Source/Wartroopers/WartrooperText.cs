using Verse;

namespace Wartroopers
{
    public static class WartrooperText
    {
        public static string Category(WartrooperAddonCategory category) => ("WT_Category_" + category).Translate();
        public static string Paint(WartrooperColorChannel channel) => ("WT_Paint_" + channel).Translate();
    }
}
