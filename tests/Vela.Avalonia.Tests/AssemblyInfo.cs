using Xunit;

// Several unit tests instantiate Avalonia themes and controls without an Avalonia.Headless UI thread.
// Avalonia 12's Transitions collection enforces Dispatcher.UIThread.VerifyAccess() on Add, so running
// Avalonia-touching test classes concurrently across arbitrary thread-pool threads causes cross-thread failures.
[assembly: CollectionBehavior(CollectionBehavior.CollectionPerAssembly, DisableTestParallelization = true)]
