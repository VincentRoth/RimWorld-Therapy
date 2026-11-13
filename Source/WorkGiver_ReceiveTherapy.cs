using RimWorld;
using Verse;
using Verse.AI;

namespace Therapy
{
    public class WorkGiver_ReceiveTherapy : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForDef(MainUtility.couchThingDef);

        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            // This work giver is for player orders. Check each selected couch in
            // HasJobOnThing instead of choosing an unrelated couch (and consuming RNG).
            return !forced;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            // The validated couch must be the same one JobOnThing will target.
            return t is Building_Couch couch && couch.Faction == pawn.Faction &&
                   couch.CanUse(pawn, true, MaxPathDanger(pawn), forced) &&
                   !couch.CouchNoLongerUsable(pawn);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return HasJobOnThing(pawn, t, forced) ? JobMaker.MakeJob(MainUtility.patientJobDef, t) : null;
        }
    }
}
