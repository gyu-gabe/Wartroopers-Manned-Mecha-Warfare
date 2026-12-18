using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Wartroopers
{
    public sealed class WartrooperVisualSet
    {
        public string south;
        public string sides;
        public string north;

        public string PathFor(Rot4 facing)
        {
            switch (WartrooperVisualDirection.SourceFor(facing.AsInt))
            {
                case WartrooperVisualSource.South: return south;
                case WartrooperVisualSource.North: return north;
                default: return sides;
            }
        }
    }

    public sealed class WartrooperChassisVisualExtension : DefModExtension
    {
        public WartrooperVisualSet torso;
        public WartrooperVisualSet head;
        public WartrooperVisualSet torsoVisor;
        public WartrooperVisualSet headVisor;
        public Color defaultPrimary = Color.white;
        public Color defaultSecondary = Color.white;
        public Color defaultVisor = Color.white;
        public float worldDrawSize = 3.5f;
        public string visualFamily;
        public float portraitZoom = 0.43f;
    }

    public sealed class WartrooperModuleVisualExtension : DefModExtension
    {
        public WartrooperVisualSet visual;
        public WartrooperVisualSet visor;
    }

    public enum WartrooperVisualPart
    {
        Torso,
        Head,
        Helmet,
        Shoulder
    }

    public enum WartrooperHeadVisualState
    {
        Present,
        Missing
    }

    public static class WartrooperVisualRules
    {
        public static WartrooperHeadVisualState HeadState(WartrooperPawn wartrooper) =>
            WartrooperDamageRules.IsPartDestroyed(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperHeadAssembly)
                ? WartrooperHeadVisualState.Missing : WartrooperHeadVisualState.Present;

        public static Thing PhysicalModule(WartrooperPawn wartrooper, WartrooperVisualPart part)
        {
            if (part == WartrooperVisualPart.Helmet) return wartrooper?.Loadout?.InstalledHead;
            if (part == WartrooperVisualPart.Shoulder) return wartrooper?.Loadout?.InstalledShoulder;
            return null;
        }

        public static WartrooperVisualSet Source(WartrooperPawn wartrooper, WartrooperVisualPart part, bool visor = false)
        {
            if (wartrooper == null) return null;
            WartrooperChassisVisualExtension chassis = wartrooper.def.GetModExtension<WartrooperChassisVisualExtension>();
            if (part == WartrooperVisualPart.Torso) return visor ? chassis?.torsoVisor : chassis?.torso;
            if (part == WartrooperVisualPart.Head) return visor ? chassis?.headVisor : chassis?.head;
            WartrooperModuleVisualExtension module = PhysicalModule(wartrooper, part)?.def.GetModExtension<WartrooperModuleVisualExtension>();
            return visor ? module?.visor : module?.visual;
        }

        public static bool Visible(WartrooperPawn wartrooper, WartrooperVisualPart part, bool visor = false)
        {
            if (wartrooper == null || Source(wartrooper, part, visor) == null) return false;
            if (part == WartrooperVisualPart.Torso) return true;
            if (part == WartrooperVisualPart.Head) return HeadState(wartrooper) == WartrooperHeadVisualState.Present;
            Thing module = PhysicalModule(wartrooper, part);
            if (module == null || module.Destroyed || wartrooper.Loadout == null || !wartrooper.Loadout.IsMountValid(module))
                return false;
            return part != WartrooperVisualPart.Helmet || HeadState(wartrooper) == WartrooperHeadVisualState.Present;
        }
    }

    public sealed class WartrooperRenderNodeProperties : PawnRenderNodeProperties
    {
        public WartrooperVisualPart visualPart;
        public bool visorOverlay;

        public WartrooperRenderNodeProperties()
        {
            nodeClass = typeof(WartrooperRenderNode);
            workerClass = typeof(WartrooperRenderNodeWorker);
            pawnType = RenderNodePawnType.NonHumanlikeOnly;
            overrideMeshSize = Vector2.one;
        }
    }

    public sealed class WartrooperRenderNode : PawnRenderNode
    {
        private Thing cachedModule;
        private bool cachedVisible;
        private WartrooperVisualSet loadedVisualSet;
        private Graphic southGraphic;
        private Graphic sidesGraphic;
        private Graphic northGraphic;
        private Color loadedPrimary;
        private Color loadedSecondary;
        private Color loadedVisor;

        public WartrooperVisualPart Part => ((WartrooperRenderNodeProperties)Props).visualPart;
        public bool VisorOverlay => ((WartrooperRenderNodeProperties)Props).visorOverlay;

        public WartrooperRenderNode(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
            : base(pawn, props, tree) { }

        public override bool RecacheRequested => base.RecacheRequested ||
            !ReferenceEquals(cachedModule, WartrooperVisualRules.PhysicalModule(tree.pawn as WartrooperPawn, Part)) ||
            cachedVisible != WartrooperVisualRules.Visible(tree.pawn as WartrooperPawn, Part, VisorOverlay);

        protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
        {
            WartrooperPawn wartrooper = pawn as WartrooperPawn;
            cachedModule = WartrooperVisualRules.PhysicalModule(wartrooper, Part);
            cachedVisible = WartrooperVisualRules.Visible(wartrooper, Part, VisorOverlay);
            RefreshGraphics();
            if (southGraphic != null) yield return southGraphic;
            if (sidesGraphic != null) yield return sidesGraphic;
            if (northGraphic != null) yield return northGraphic;
        }

        private static Graphic Load(string path, Color primary, Color secondary) => path.NullOrEmpty() ? null :
            GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.CutoutComplex, Vector2.one, primary, secondary);

        private static Graphic LoadVisor(string path, Color visor) => path.NullOrEmpty() ? null :
            GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Cutout, Vector2.one, visor);

        private void RefreshGraphics()
        {
            WartrooperPawn wartrooper = tree.pawn as WartrooperPawn;
            WartrooperVisualSet source = WartrooperVisualRules.Source(wartrooper, Part, VisorOverlay);
            Color primary = wartrooper?.Livery?.Primary ?? Color.white;
            Color secondary = wartrooper?.Livery?.Secondary ?? Color.white;
            Color visor = wartrooper?.Livery?.Visor ?? Color.white;
            if (ReferenceEquals(source, loadedVisualSet) && loadedPrimary == primary &&
                loadedSecondary == secondary && loadedVisor == visor) return;
            loadedVisualSet = source;
            loadedPrimary = primary;
            loadedSecondary = secondary;
            loadedVisor = visor;
            southGraphic = VisorOverlay ? LoadVisor(source?.south, visor) : Load(source?.south, primary, secondary);
            sidesGraphic = VisorOverlay ? LoadVisor(source?.sides, visor) : Load(source?.sides, primary, secondary);
            northGraphic = VisorOverlay ? LoadVisor(source?.north, visor) : Load(source?.north, primary, secondary);
        }

        public Graphic GraphicAt(Rot4 facing)
        {
            // Service may change the physical Thing between graph initialization and draw.
            // GraphicDatabase reuses loaded materials; this does not decode PNGs per draw.
            RefreshGraphics();
            switch (WartrooperVisualDirection.SourceFor(facing.AsInt))
            {
                case WartrooperVisualSource.South: return southGraphic;
                case WartrooperVisualSource.North: return northGraphic;
                default: return sidesGraphic;
            }
        }

        // GraphicMeshSet already supplies a horizontally flipped West mesh.
        // Toggling FlipGraphic again cancels that mesh's UV mirror.
        public override bool FlipGraphic(PawnDrawParms parms) => base.FlipGraphic(parms);
    }

    public sealed class WartrooperRenderNodeWorker : PawnRenderNodeWorker_Body
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms) =>
            base.CanDrawNow(node, parms) &&
            WartrooperVisualRules.Visible(parms.pawn as WartrooperPawn, ((WartrooperRenderNode)node).Part,
                ((WartrooperRenderNode)node).VisorOverlay);

        protected override Graphic GetGraphic(PawnRenderNode node, PawnDrawParms parms) =>
            ((WartrooperRenderNode)node).GraphicAt(parms.facing);

        public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
        {
            Vector3 scale = base.ScaleFor(node, parms);
            float size = parms.pawn.def.GetModExtension<WartrooperChassisVisualExtension>()?.worldDrawSize ?? 3.5f;
            scale.x *= size;
            scale.z *= size;
            return scale;
        }
    }
}
