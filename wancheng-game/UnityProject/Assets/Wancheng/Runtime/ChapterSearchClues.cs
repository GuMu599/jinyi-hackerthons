namespace Wancheng
{
    internal enum ChapterSearchCall
    {
        None,
        Interrupted,
        Full
    }

    internal sealed class ChapterSearchClues
    {
        internal const float MinimumLookTime = 7.5f;
        internal const float WrongFlagRange = 3.8f;
        internal const float FirstStallAfter = 11.5f;
        internal const float RecoveryAfter = 17f;

        private const float NearbyCompanyRange = 13f;
        private const float LongSearchAfter = 22f;
        private const float ProgressStep = 1.4f;
        private const float ReminderDuration = 5f;

        private float bestDistance;
        private float progressAt;
        private float nextCallAt;
        private float nextReminderAt;
        private float reminderEndsAt;
        private bool hasInterruptedCall;

        internal void Reset(float distance)
        {
            bestDistance = distance;
            progressAt = 0f;
            nextCallAt = MinimumLookTime;
            nextReminderAt = RecoveryAfter;
            reminderEndsAt = 0f;
            hasInterruptedCall = false;
        }

        internal void ObserveDistance(float elapsed, float distance)
        {
            if (distance > bestDistance - ProgressStep)
                return;

            bestDistance = distance;
            progressAt = elapsed;
            reminderEndsAt = 0f;
        }

        internal ChapterSearchCall TakeCompanyCall(float elapsed, float distance)
        {
            if (elapsed < nextCallAt)
                return ChapterSearchCall.None;

            bool stalled = elapsed - progressAt >= FirstStallAfter;
            bool searchingLong = elapsed >= LongSearchAfter;
            if (!hasInterruptedCall && (distance <= NearbyCompanyRange || stalled || searchingLong))
            {
                hasInterruptedCall = true;
                nextCallAt = elapsed + 7.5f;
                return ChapterSearchCall.Interrupted;
            }

            if (hasInterruptedCall && (stalled || searchingLong))
            {
                nextCallAt = elapsed + 13f;
                return ChapterSearchCall.Full;
            }

            return ChapterSearchCall.None;
        }

        internal void NoteWrongFlagCorrection(float elapsed)
        {
            if (nextCallAt < elapsed + 5.25f)
                nextCallAt = elapsed + 5.25f;
        }

        internal bool ShowRecoveryHint(float elapsed)
        {
            if (elapsed >= nextReminderAt && elapsed - progressAt >= RecoveryAfter)
            {
                reminderEndsAt = elapsed + ReminderDuration;
                nextReminderAt = elapsed + 17f;
            }

            return elapsed < reminderEndsAt;
        }
    }
}
