using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Wartroopers
{
    public static class WartrooperAuthoringContract
    {
        private static readonly string[] Anchors =
            { "WT_WartrooperTorso", "WT_WartrooperCore", "WT_WartrooperCockpit", "WT_WartrooperHeadAssembly" };

        public static IEnumerable<string> Errors(ThingDef chassis)
        {
            if (chassis?.thingClass == null || !typeof(WartrooperPawn).IsAssignableFrom(chassis.thingClass))
                yield return "WARTROOPERS chassis currently requires the retained WartrooperPawn lifecycle subclass.";
            BodyDef body = chassis?.race?.body;
            if (body == null) { yield return "WARTROOPERS chassis must declare a BodyDef."; yield break; }
            foreach (string anchor in Anchors)
                if (body.AllParts.Count(part => part.def.defName == anchor) != 1)
                    yield return "WARTROOPERS BodyDef requires exactly one structural anchor: " + anchor;
            if (body.corePart?.def?.defName != "WT_WartrooperTorso")
                yield return "WARTROOPERS BodyDef corePart must be the structural Torso.";
            if (chassis.GetCompProperties<CompProperties_PilotableWartrooper>() == null)
                yield return "WARTROOPERS chassis must have the cockpit identity comp.";
            WartrooperChassisVisualExtension visual = chassis.GetModExtension<WartrooperChassisVisualExtension>();
            if (visual != null && string.IsNullOrEmpty(visual.visualFamily))
                yield return "WARTROOPERS modular chassis visuals require a visualFamily.";
            if (visual != null && (visual.worldDrawSize <= 0f || visual.portraitZoom <= 0f))
                yield return "WARTROOPERS chassis draw size and portrait zoom must be positive.";
            CompProperties_WartrooperLoadout slots = chassis.GetCompProperties<CompProperties_WartrooperLoadout>();
            if (slots == null) yield break;
            foreach (ThingDef module in new[] { slots.defaultWeapon, slots.defaultUtility, slots.defaultPower,
                slots.defaultHead, slots.defaultShoulder, slots.defaultOffhand }.Where(def => def != null))
            {
                WartrooperAddonExtension addon = module.GetModExtension<WartrooperAddonExtension>();
                if (addon == null) { yield return "WARTROOPERS default module is not marked: " + module.defName; continue; }
                if (!WartrooperAuthoringPolicy.AllowsFamily(visual?.visualFamily, addon.allowedChassisFamilies,
                    module.GetModExtension<WartrooperModuleVisualExtension>() != null))
                    yield return "WARTROOPERS default module visual family mismatch: " + module.defName;
                if (addon.mountGroup != null && !body.AllParts.Any(part => part.groups.Contains(addon.mountGroup)))
                    yield return "WARTROOPERS BodyDef has no default module mount: " + addon.mountGroup.defName;
            }
        }
    }
}
