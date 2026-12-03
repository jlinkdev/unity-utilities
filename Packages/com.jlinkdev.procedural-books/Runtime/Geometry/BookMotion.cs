using UnityEngine;

namespace JLink.Books
{
    /// <summary>Presentation actions; no music or UI ownership is implied.</summary>
    public enum BookAction { Idle, Opening, Closing, Turning }

    /// <summary>Deterministic book clock shared by runtime and editor preview.</summary>
    public sealed class BookMotion
    {
        public const int MaxSheets = 5;
        public BookAction Action { get; private set; }
        public float Openness { get; private set; }
        public float Position { get; private set; }
        public float StartPosition { get; private set; }
        public float TargetPosition { get; private set; }
        public int SheetCount { get; private set; }
        public float Elapsed { get; private set; }
        public float Duration { get; private set; }
        public bool Busy => Action != BookAction.Idle;
        private float startOpen, targetOpen, pageDuration, stagger;

        public BookMotion(float openness, float position) => Reset(openness, position);

        /// <summary>Cancel without completion and restore a deterministic pose.</summary>
        public void Reset(float openness, float position)
        {
            Openness = Mathf.Clamp01(openness); Position = Mathf.Clamp01(position);
            StartPosition = TargetPosition = Position;
            Action = BookAction.Idle; SheetCount = 0; Elapsed = Duration = 0;
        }

        /// <summary>Busy or already-at-target requests are rejected without replacing the active action.</summary>
        public bool TrySetOpen(bool open, float duration)
        {
            if (!float.IsFinite(duration) || Busy || Mathf.Approximately(Openness, open ? 1 : 0)) return false;
            startOpen = Openness; targetOpen = open ? 1 : 0;
            Duration = Mathf.Max(.01f, duration) * Mathf.Abs(targetOpen - startOpen);
            Elapsed = 0; Action = open ? BookAction.Opening : BookAction.Closing;
            return true;
        }

        /// <summary>Turn only an open idle book; clamp targets and reject unchanged boundary requests.</summary>
        public bool TryTurn(float target, int sheets, float seconds, float spacing)
        {
            if (float.IsNaN(target) || float.IsInfinity(target) || float.IsNaN(seconds) || float.IsInfinity(seconds)
                || float.IsNaN(spacing) || float.IsInfinity(spacing)) return false;
            target = Mathf.Clamp01(target);
            if (Busy || Openness < .999f || Mathf.Approximately(target, Position)) return false;
            StartPosition = Position; TargetPosition = target;
            SheetCount = Mathf.Clamp(sheets, 1, MaxSheets);
            pageDuration = Mathf.Max(.01f, seconds); stagger = Mathf.Clamp(spacing, .15f, .8f) * pageDuration;
            Elapsed = 0; Duration = pageDuration + (SheetCount - 1) * stagger;
            Action = BookAction.Turning;
            return true;
        }

        /// <summary>Advance once; true means one previously active action just completed.</summary>
        public bool Advance(float seconds)
        {
            if (!Busy || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return false;
            Elapsed = Mathf.Min(Duration, Elapsed + seconds);
            if (Action == BookAction.Turning)
            {
                float sum = 0;
                for (int i = 0; i < SheetCount; i++) sum += Mathf.SmoothStep(0, 1, SheetProgress(i));
                Position = Mathf.Lerp(StartPosition, TargetPosition, sum / SheetCount);
            }
            else Openness = Mathf.Lerp(startOpen, targetOpen, Mathf.SmoothStep(0, 1, Elapsed / Duration));
            if (Elapsed < Duration) return false;
            if (Action == BookAction.Turning) Position = TargetPosition;
            else Openness = targetOpen;
            Action = BookAction.Idle;
            return true;
        }

        public float SheetProgress(int sheet) => Mathf.Clamp01((Elapsed - sheet * stagger) / pageDuration);
        public float SheetStart(int sheet) => Mathf.Lerp(StartPosition, TargetPosition, (float)sheet / SheetCount);
        public float SheetEnd(int sheet) => Mathf.Lerp(StartPosition, TargetPosition, (float)(sheet + 1) / SheetCount);

        /// <summary>Conserve paper across stationary stacks and in-flight represented leaves.</summary>
        public void StackFractions(BookRecipe settings, out float left, out float right)
        {
            left = settings.LeftFraction(Busy && Action == BookAction.Turning ? StartPosition : Position);
            right = 1 - left;
            if (Action != BookAction.Turning) return;
            float amount = .95f * Mathf.Abs(TargetPosition - StartPosition) / SheetCount;
            for (int i = 0; i < SheetCount; i++)
            {
                float t = SheetProgress(i);
                float departed = Mathf.SmoothStep(0, 1, t / .14f) * amount;
                float arrived = Mathf.SmoothStep(0, 1, (t - .82f) / .18f) * amount;
                if (TargetPosition > StartPosition) { right -= departed; left += arrived; }
                else { left -= departed; right += arrived; }
            }
        }
    }
}
