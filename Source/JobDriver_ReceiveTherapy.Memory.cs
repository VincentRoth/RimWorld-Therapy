using RimWorld;
using UnityEngine;
using Verse.AI;

namespace Therapy;

// Keep treatment logic separate from movement so it can be regression-tested independently.
public partial class JobDriver_ReceiveTherapy
{
    private const float MoodBoostSpeed = 1f / 50000;
    private ThoughtDef thoughtDefRelieved;
    public Thought_Memory CurrentTreatedMemory { get; private set; }
    public int CurrentHealAmount { get; private set; }

    public void HealMemories(int amount)
    {
        if (amount < 0)
        {
            CurrentTreatedMemory = null;
            CurrentHealAmount = 0;
            return;
        }

        var handler = pawn.needs?.mood?.thoughts.memories;
        if (handler == null)
        {
            Dismiss();
            return;
        }

        // Other game effects can remove a memory during counseling. Never keep
        // healing an orphaned object just because its mood properties still qualify.
        if (!handler.Memories.Contains(CurrentTreatedMemory) || !IsSuitable(CurrentTreatedMemory))
        {
            CurrentTreatedMemory = null;
            float strongest = 0;
            // One pass avoids allocating a filtered array whenever treatment switches.
            foreach (var memory in handler.Memories)
            {
                if (!IsSuitable(memory)) continue;
                float strength = -memory.MoodOffset();
                if (strength <= strongest) continue;
                strongest = strength;
                CurrentTreatedMemory = memory;
            }
        }

        if (CurrentTreatedMemory == null)
        {
            Dismiss();
            return;
        }

        CurrentHealAmount = amount;
        CurrentTreatedMemory.age += amount;
        pawn.InvalidateTherapyNeed();
        MoodBoost(amount);
    }

    private void MoodBoost(int amount)
    {
        thoughtDefRelieved ??= ThoughtDef.Named("TherapyRelieved");
        var handler = pawn.needs.mood.thoughts.memories;
        var thoughtMemory = (Thought_Memory)ThoughtMaker.MakeThought(thoughtDefRelieved);
        thoughtMemory.moodPowerFactor = 0;
        handler.TryGainMemory(thoughtMemory);

        // The game may reject this thought. Memory treatment still succeeds,
        // but there is no relief bonus to update when no memory was accepted.
        thoughtMemory = handler.GetFirstMemoryOfDef(thoughtDefRelieved);
        if (thoughtMemory == null) return;
        thoughtMemory.moodPowerFactor = Mathf.Clamp01(thoughtMemory.moodPowerFactor + MoodBoostSpeed * amount);
    }

    private static bool IsSuitable(Thought_Memory memory)
    {
        return memory != null && memory.def.IsMemory && memory.VisibleInNeedsTab &&
               memory.MoodOffset() < 0 && memory.def.durationDays > 0;
    }

    public void Dismiss()
    {
        CurrentTreatedMemory = null;
        CurrentHealAmount = 0;
        pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
    }
}
