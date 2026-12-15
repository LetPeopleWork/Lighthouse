namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
#pragma warning disable S1694 // The three variants share a record base so each compares by value, which an interface cannot give them.
    public abstract record OverTimeAnswer<T>
#pragma warning restore S1694
    {
        public abstract TResult Match<TResult>(Func<OverTimeRefusal, TResult> refused, Func<TResult> noSuchUnit, Func<T, TResult> series);
    }

    public sealed record Refused<T>(OverTimeRefusal Reason) : OverTimeAnswer<T>
    {
        public override TResult Match<TResult>(Func<OverTimeRefusal, TResult> refused, Func<TResult> noSuchUnit, Func<T, TResult> series) => refused(Reason);
    }

    public sealed record NoSuchUnit<T> : OverTimeAnswer<T>
    {
        public override TResult Match<TResult>(Func<OverTimeRefusal, TResult> refused, Func<TResult> noSuchUnit, Func<T, TResult> series) => noSuchUnit();
    }

    public sealed record Series<T>(T RecordedDays) : OverTimeAnswer<T>
    {
        public override TResult Match<TResult>(Func<OverTimeRefusal, TResult> refused, Func<TResult> noSuchUnit, Func<T, TResult> series) => series(RecordedDays);
    }
}
