using RimWorld;
using Verse;
using Verse.AI;

namespace Therapy
{
    public static class Toils_LayDownCouch
    {
        private const int GetUpOrStartJobWhileOnCouchCheckInterval = 211;
        private const int MinLayDownTicks = 8000;

        public static Toil LayDown(TargetIndex couchIndex, bool lookForOtherJobs)
        {
            Toil layDown = new Toil();
            layDown.initAction = delegate 
            {
                Pawn actor = layDown.actor;
                actor.pather.StopDead();
                JobDriver curDriver = actor.jobs.curDriver;

                {
                    var t = actor.CurJob.GetTarget(couchIndex).Thing as Building_Couch;
                    // A changed target/slot is an ordinary failed job. Only the
                    // exact resting cell is recognized by therapy and rendering.
                    if (t == null || !t.Spawned || t.Map != actor.Map || actor.Position != t.GetRestingSlotPos() ||
                        (t.CurOccupant != null && t.CurOccupant != actor))
                    {
                        actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                        return;
                    }
                    actor.jobs.posture = PawnPosture.LayingOnGroundFaceUp;
                }
                curDriver.asleep = false;
                //actor.mindState.awokeVoluntarily = false;
            };
            layDown.tickAction = delegate {
                Pawn actor = layDown.actor;
                actor.GainComfortFromCellIfPossible(1);

                var driver = actor.jobs.curDriver;
                if (driver is JobDriver_ReceiveTherapy receive && receive.CurrentTreatedMemory != null) return; // being treated

                if (Find.TickManager.TicksGame - actor.CurJob.startTick > MinLayDownTicks)
                    if (lookForOtherJobs && actor.IsHashIntervalTick(GetUpOrStartJobWhileOnCouchCheckInterval))
                    {
                        //actor.mindState.awokeVoluntarily = true;
                        actor.jobs.CheckForJobOverride();
                        //actor.mindState.awokeVoluntarily = false;
                    }
            };
            layDown.defaultCompleteMode = ToilCompleteMode.Never;
            
            layDown.FailOnCouchNoLongerUsable(couchIndex);
            
            layDown.AddFinishAction(delegate 
            {
                Pawn actor = layDown.actor;
                JobDriver curDriver = actor.jobs.curDriver;
                //if (!actor.mindState.awokeVoluntarily && curDriver.asleep && !actor.Dead && actor.needs.rest != null
                //    && actor.needs.rest.CurLevel < RestUtility.FallAsleepMaxLevel(actor) && actor.needs.mood != null)
                //{
                //    actor.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.SleepDisturbed, null);
                //}
                curDriver.asleep = false;
            });
            return layDown;
        }
    }
}
