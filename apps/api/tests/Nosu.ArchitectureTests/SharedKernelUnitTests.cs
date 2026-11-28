using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.ArchitectureTests;

public sealed class SharedKernelUnitTests
{
    [Fact]
    public void HouseholdId_New_GeneratesUuidVersion7()
    {
        var id = HouseholdId.New();

        id.Value.ShouldNotBe(Guid.Empty);
        id.Value.Version.ShouldBe(7);
    }

    [Fact]
    public void Result_SuccessAndFailure_PreserveExpectedInvariants()
    {
        var ok = Result.Success("nosu");
        ok.IsSuccess.ShouldBeTrue();
        ok.IsFailure.ShouldBeFalse();
        ok.Value.ShouldBe("nosu");

        var error = Error.NotFound("Chores.NotFound", "Chore was not found.");
        var failure = Result.Failure<string>(error);
        failure.IsFailure.ShouldBeTrue();
        failure.Error.ShouldBe(error);
        Should.Throw<InvalidOperationException>(() => _ = failure.Value);
    }

    [Fact]
    public void AggregateRoot_RaiseAndClearDomainEvents_TracksEventsProperly()
    {
        var aggregate = new SampleAggregate(Guid.CreateVersion7());
        var occurredAt = DateTimeOffset.UtcNow;

        aggregate.RecordSampleEvent(occurredAt);

        aggregate.DomainEvents.Count.ShouldBe(1);
        aggregate.DomainEvents[0].OccurredOnUtc.ShouldBe(occurredAt);

        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    private sealed record SampleDomainEvent(DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);

    private sealed class SampleAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void RecordSampleEvent(DateTimeOffset occurredAt) =>
            RaiseDomainEvent(new SampleDomainEvent(occurredAt));
    }
}
