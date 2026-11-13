using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Therapy
{
    public partial class JobDriver_ReceiveTherapy : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed);
        }

        public override string GetReport()
        {
            if (CurrentTreatedMemory == null) return base.GetReport();
            return "ReceiveTherapyReport".Translate();
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            // End the job before the movement/lay-down toils access a removed couch.
            this.EndOnDespawnedOrNull(TargetIndex.A);
            CurrentTreatedMemory = null;
            CurrentHealAmount = 0;
            bool hasCouch = pawn.CurJob.GetTarget(TargetIndex.A).HasThing;
            //Log.Message("has couch? "+hasCouch +": "+pawn.CurJob.GetTarget(TargetIndex.A).Thing.LabelCap);
            if (!hasCouch) yield break;

            //yield return Toils_Reserve.Reserve(TargetIndex.A, 1, 0);
            yield return GotoCouch(TargetIndex.A);
            Toil wait = Toils_LayDownCouch.LayDown(TargetIndex.A, true); // depends on being therapized?


            //Toil wait = Toils_General.Wait(CurJob.def.joyDuration);
            wait.FailOnCouchNoLongerUsable(TargetIndex.A);
            wait.FailOn(() => pawn.GetRoom() == null); // || TherapistNotActive);
            wait.FailOnTimeTable();

            yield return wait;
        }

        public static Toil GotoCouch(TargetIndex couchIndex)
        {
            Toil gotoCouch = new Toil();
            gotoCouch.initAction = delegate {
                Pawn actor = gotoCouch.actor;
                Building_Couch couch = (Building_Couch) actor.CurJob.GetTarget(couchIndex).Thing;
                IntVec3 slotPos = couch.GetRestingSlotPos();
                if (actor.Position == slotPos)
                {
                    actor.jobs.curDriver.ReadyForNextToil();
                    //Log.Message(actor.NameStringShort + ": is at couch");
                }
                else
                {
                    actor.pather.StartPath(couch.GetRestingSlotPos(), PathEndMode.OnCell);
                }
            };
            // Losing the resting slot should end this attempt, not restart the
            // same path and emit a diagnostic message every tick.
            gotoCouch.FailOn(() => {
                Pawn actor = gotoCouch.actor;
                var couch = actor.CurJob.GetTarget(couchIndex).Thing as Building_Couch;
                Pawn occupant = couch?.CurOccupant;
                return occupant != null && occupant != actor;
            });
            //gotoCouch.AddFinishAction(delegate { Log.Message(gotoCouch.actor.NameStringShort + ": arrived at couch"); });

            gotoCouch.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            gotoCouch.FailOnCouchNoLongerUsable(couchIndex);
            return gotoCouch;
        }

    }
}
