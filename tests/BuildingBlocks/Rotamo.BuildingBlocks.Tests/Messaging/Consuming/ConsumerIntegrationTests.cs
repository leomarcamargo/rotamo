using System.Diagnostics;
using RabbitMQ.Client;
using Rotamo.BuildingBlocks.Tests.Messaging.Fakes;
using Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Consuming;

public sealed class ConsumerIntegrationTests(MessagingFixture messagingFixture) : IClassFixture<MessagingFixture>
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task Consume_ShouldHandleEachMessageInItsOwnScope()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript();
        await using var runningService = await StartAsync(handlerScript, new RecordingDeadLetterWriter());

        await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-1"), cancellationToken);
        await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-2"), cancellationToken);

        await Poll.UntilAsync(() => handlerScript.Handled.Count == 2, _timeout);
        handlerScript.Handled[0].HandlerId.ShouldNotBe(handlerScript.Handled[1].HandlerId);
    }

    [Fact]
    public async Task Consume_WhenTheHandlerFailsTransiently_ShouldRedeliverAfterTheDelayWithTheAttemptCounter()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript
        {
            Failure = message => message.Attempt == 0 ? new InvalidOperationException("The database is restarting.") : null,
        };
        var deadLetterWriter = new RecordingDeadLetterWriter();
        await using var runningService = await StartAsync(handlerScript, deadLetterWriter);

        await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-1"), cancellationToken);

        // The first delay queue holds the message for 10 seconds.
        await Poll.UntilAsync(() => handlerScript.Handled.Count == 2, TimeSpan.FromSeconds(40));
        handlerScript.Handled[0].Message.Attempt.ShouldBe(0);
        handlerScript.Handled[1].Message.Attempt.ShouldBe(1);
        handlerScript.Handled[1].Message.Envelope.Id.ShouldBe(handlerScript.Handled[0].Message.Envelope.Id);
        deadLetterWriter.Written.ShouldBeEmpty();
    }

    [Fact]
    public async Task Consume_WhenTheHandlerThrowsAPermanentError_ShouldParkTheMessageWithoutRetrying()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript { Failure = _ => new PermanentMessageException("The vehicle does not exist.") };
        var deadLetterWriter = new RecordingDeadLetterWriter();
        await using var runningService = await StartAsync(handlerScript, deadLetterWriter);

        await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-1"), cancellationToken);

        await Poll.UntilAsync(() => deadLetterWriter.Written.Count == 1, _timeout);
        var parked = deadLetterWriter.Written[0];
        parked.Queue.ShouldBe(QueueNames.FleetRidesEvents);
        parked.Envelope.ShouldNotBeNull();
        parked.Error.ShouldContain("The vehicle does not exist.");
        handlerScript.Handled.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Consume_WhenTheEnvelopeIsMalformed_ShouldParkTheBodyWithoutCallingTheHandler()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript();
        var deadLetterWriter = new RecordingDeadLetterWriter();
        await using var runningService = await StartAsync(handlerScript, deadLetterWriter);

        await using (var channel = await messagingFixture.Connection.CreateChannelAsync(cancellationToken: cancellationToken))
        {
            await channel.BasicPublishAsync(
                ExchangeNames.Rides,
                "ride.requested.v1",
                mandatory: true,
                new BasicProperties(),
                "{ not json"u8.ToArray(),
                cancellationToken);
        }

        await Poll.UntilAsync(() => deadLetterWriter.Written.Count == 1, _timeout);
        var parked = deadLetterWriter.Written[0];
        parked.Envelope.ShouldBeNull();
        parked.Body.ToArray().ShouldBe("{ not json"u8.ToArray());
        handlerScript.Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task Consume_WhenTheDeadLetterWriteFails_ShouldReturnTheMessageToTheQueue()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var handlerScript = new HandlerScript { Failure = _ => new PermanentMessageException("Refused.") };
        var deadLetterWriter = new RecordingDeadLetterWriter();
        deadLetterWriter.FailNext(1);
        await using var runningService = await StartAsync(handlerScript, deadLetterWriter);

        await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-1"), cancellationToken);

        await Poll.UntilAsync(() => deadLetterWriter.Written.Count == 1, _timeout);
        handlerScript.Handled.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Consume_ShouldContinueTheTraceOfThePublisher()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await messagingFixture.PurgeAsync(cancellationToken);
        var finished = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is MessagingDiagnostics.ActivitySourceName or "test.trace",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                lock (finished)
                    finished.Add(activity);
            },
        };
        ActivitySource.AddActivityListener(listener);
        using var testSource = new ActivitySource("test.trace");
        var handlerScript = new HandlerScript();
        await using var runningService = await StartAsync(handlerScript, new RecordingDeadLetterWriter());

        string traceId;
        using (var request = testSource.StartActivity("request"))
        {
            traceId = request!.TraceId.ToString();
            await runningService.EventPublisher.PublishAsync(Create(runningService, "ride-1"), cancellationToken);
        }

        await Poll.UntilAsync(() => Snapshot(finished).Any(activity => activity.Kind == ActivityKind.Consumer), _timeout);
        var spans = Snapshot(finished);
        var producer = spans.Single(activity => activity.Kind == ActivityKind.Producer);
        var consumer = spans.Single(activity => activity.Kind == ActivityKind.Consumer);
        producer.TraceId.ToString().ShouldBe(traceId);
        consumer.TraceId.ToString().ShouldBe(traceId);
        consumer.ParentSpanId.ShouldBe(producer.SpanId);
    }

    private static List<Activity> Snapshot(List<Activity> activities)
    {
        lock (activities)
            return [.. activities];
    }

    private static OutgoingMessage Create(
        RunningService runningService,
        string subject) =>
        runningService.OutgoingMessageFactory.Create(
            new RideRequested(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)),
            subject,
            1);

    private Task<RunningService> StartAsync(
        HandlerScript handlerScript,
        RecordingDeadLetterWriter deadLetterWriter) =>
        messagingFixture.StartServiceAsync(
            QueueNames.FleetRidesEvents,
            handlerScript,
            deadLetterWriter,
            TestContext.Current.CancellationToken);
}
