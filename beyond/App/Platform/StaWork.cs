namespace Studio.App.Platform;

internal static class StaWork
{
    internal static Task<T> Run<T>(Func<T> work) => Task.Run(work);
}
