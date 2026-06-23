using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public static class AwaitableUtilities
{
    public static Awaitable Completed => CompletedAwaitable.Awaitable;
    public static Awaitable<T> FromCompleted<T>(T value)
    {
        return CompletedAwaitable.FromCompleted(value);
    }

    private static class CompletedAwaitable
    {
        private static readonly Dictionary<Type, object> s_sources = new();
        private static readonly AwaitableCompletionSource s_voidSource = new();
        public static Awaitable Awaitable
        {
            get
            {
                s_voidSource.SetResult();
                var awaitable = s_voidSource.Awaitable;
                s_voidSource.Reset();
                return awaitable;
            }
        }
    
        public static Awaitable<T> FromCompleted<T>(T value)
        {
            Type type = typeof(T);
            if (!s_sources.TryGetValue(type, out var source))
            {
                source = new AwaitableCompletionSource<T>();
                s_sources.Add(type, source);
            }

            var concreteSource = (AwaitableCompletionSource<T>)source;
            concreteSource.Reset();
            concreteSource.SetResult(value);

            return concreteSource.Awaitable;
        }
    }

    // NOTE: If an Exception is thrown by one of the Awaitables, the others will continue to progress. This is unintended.
    public static Awaitable AwaitAll(CancellationToken token, params Awaitable[] awaitables)
    {
        if (awaitables.Length == 1) return awaitables[0];

        int completedNum = 0;
        var completionSource = new AwaitableCompletionSource();
        bool isCancelled = false;

        token.Register(cancelAll, true);
        void cancelAll()
        {
            isCancelled = true;
            _ = completionSource.TrySetCanceled();

            foreach (var awaitable in awaitables)
            {
                try
                {
                    awaitable.Cancel();
                }
                catch
                {
                    // Do nothing
                }
            }
        }

        void callback(Awaitable t)
        {
            if (isCancelled) return;

            // This callback will invoke even if the Awaitable is cancelled, so we need to check if the awaitable is cancelled or not.
            try
            {
                t.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
                cancelAll();
                return;
            }
            catch (Exception ex)
            {
                completionSource.SetException(ex);
                cancelAll(); // Cancel remaining Awaitables.
                return;
            }

            ++completedNum;
            if (completedNum < awaitables.Length) return;
            
            // Once all of our Awaitables have been resolved, mark the completion source
            // as completed.
            completionSource.SetResult();
        }
        
        foreach (var awaitable in awaitables)
        {
            awaitable.GetAwaiter().OnCompleted(() => callback(awaitable));
        }

        return completionSource.Awaitable;
    }
}