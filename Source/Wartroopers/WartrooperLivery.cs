using UnityEngine;
using Verse;

namespace Wartroopers
{
    public sealed class CompProperties_WartrooperLivery : CompProperties
    {
        public CompProperties_WartrooperLivery() { compClass = typeof(CompWartrooperLivery); }
    }

    // Paint belongs to the physical chassis, never to a pilot or an installed module.
    public sealed class CompWartrooperLivery : ThingComp
    {
        private Color primary = Color.white;
        private Color secondary = Color.white;
        private Color visor = Color.white;
        private bool initialized;

        public Color Primary => primary;
        public Color Secondary => secondary;
        public Color Visor => visor;
        public WartrooperChassisVisualExtension Defaults => parent.def.GetModExtension<WartrooperChassisVisualExtension>();

        public override void PostPostMake()
        {
            base.PostPostMake();
            if (!initialized) ResetColors();
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!initialized) ResetColors();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref primary, "wartrooperPaintPrimary", Defaults?.defaultPrimary ?? Color.white);
            Scribe_Values.Look(ref secondary, "wartrooperPaintSecondary", Defaults?.defaultSecondary ?? Color.white);
            Scribe_Values.Look(ref visor, "wartrooperPaintVisor", Defaults?.defaultVisor ?? Color.white);
            // Existing debug saves already own their paint fields. Missing
            // initialization metadata on load must never reset customized paint.
            Scribe_Values.Look(ref initialized, "wartrooperPaintInitialized", true);
        }

        public void SetColors(Color newPrimary, Color newSecondary) => SetColors(newPrimary, newSecondary, visor);

        public void ResetColors() => SetColors(Defaults?.defaultPrimary ?? Color.white,
            Defaults?.defaultSecondary ?? Color.white, Defaults?.defaultVisor ?? Color.white);

        public void SetColors(Color newPrimary, Color newSecondary, Color newVisor)
        {
            initialized = true;
            newPrimary = (Color32)newPrimary;
            newSecondary = (Color32)newSecondary;
            newVisor = (Color32)newVisor;
            if (((Color32)primary).Equals((Color32)newPrimary) &&
                ((Color32)secondary).Equals((Color32)newSecondary) &&
                ((Color32)visor).Equals((Color32)newVisor)) return;
            primary = newPrimary;
            secondary = newSecondary;
            visor = newVisor;
            ((WartrooperPawn)parent).Drawer?.renderer?.SetAllGraphicsDirty();
        }

    }
}
