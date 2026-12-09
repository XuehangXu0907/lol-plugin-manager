// Later tasks use static state (Log, Strings); parallel test classes would trip over it.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
