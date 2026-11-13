using RimWorld;
using Verse;
using Verse.AI;

namespace Therapy
{
    public class WorkGiver_Therapist : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

        public override bool Prioritized => true;

        public override bool HasJobOnThing(Pawn pawn, Thing targetPawn, bool forced = false)
        {
            return TryFindPatientAndChair(pawn, targetPawn, forced, out _, out _);
        }

        public override Job JobOnThing(Pawn pawn, Thing targetPawn, bool forced = false)
        {
            // Retain the exact patient being evaluated, including on the second
            // cell of a rotated couch or when another pawn shares the tile.
            return TryFindPatientAndChair(pawn, targetPawn, forced, out var patient, out var chair)
                ? JobMaker.MakeJob(MainUtility.therapistJobDef, chair, patient)
                : null;
        }

        private static bool TryFindPatientAndChair(Pawn pawn, Thing targetPawn, bool forced,
            out Pawn patient, out Thing chair)
        {
            patient = targetPawn as Pawn;
            chair = null;
            if (patient == null || patient == pawn || !patient.Spawned || patient.Map != pawn.Map ||
                patient.Dead || patient.Downed || patient.InMentalState) return false;
            if (!(patient.jobs.curDriver is JobDriver_ReceiveTherapy)) return false;

            var couch = patient.CurrentCouch();
            if (couch == null || !pawn.CanReserve(patient, 1, -1, null, forced)) return false;

            // The therapist walks onto the chair. Skip forbidden, reserved, or
            // unreachable chairs and keep looking for another nearby seat.
            return couch.TryFindChairNearCouch(out chair, candidate =>
                !candidate.IsForbidden(pawn) &&
                pawn.CanReserveAndReach(candidate, PathEndMode.OnCell, Danger.None, 1, -1, null, forced));
        }

        public override float GetPriority(Pawn pawn, TargetInfo t)
        {
            // A Thing target identifies the patient even when several pawns share a cell.
            var patient = t.Thing as Pawn;
            if (patient?.needs.mood == null) return 0;
            return (1 - patient.needs.mood.CurLevelPercentage)*10;
            //return t.Thing.GetStatValue(StatDefOf.SocialImpact);
        }
    }
}
