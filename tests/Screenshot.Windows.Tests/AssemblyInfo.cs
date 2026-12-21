using Xunit;

// The tests share one desktop, one clipboard and the global hotkey table.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
