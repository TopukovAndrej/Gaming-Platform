The following file contains pseudocode / design explanation for a Kafka streaming solution with one producer service and one consumer service. Please note that the code written here is C#-like pseudocode, it is not a runnable code.

For completness, the following two services need to communicate with each other:

1. `PaymentService` - after a successful payment, it publishes a `PaymentCompleted` event
2. `AccountingService` - processes the `PaymentCompleted` events, updates its internal read models and ensures that no same payment is processed twice

A `Payment` object is defined with the following properties: `PaymentId`, `PlayerId`, `Amount`, `Currency`, `Timestamp`. Therefore for the purposes of this event streaming solution, we will create the following `record`:

```
public record PaymentCompleted(Guid EventId, Guid PaymentId, Guid PlayerId, decimal Amount, string Currency, DateTime Timestamp)
```

The record represents the `PaymentCompleted` event that is sent from the `PaymentService`. Now, we will focus on the event dispatch itself (the producer side).

The `PaymentService` just dispatches a `PaymentCompleted` event after a payment is successful. This means that, when a payment is processed, if it is successfully processed, the event is dispatched, else nothing is dispatched. For this case, I would use the transaction outbox pattern. This pattern will ensure that the `PaymentService` does not lose any `PaymentCompleted` events. For this to work, we will need an outbox table that will hold all events that are successfully processed by the service. The outbox table should be queried by a background worker (time between querying is configurable, usually it is 1 second, shouldn't bottleneck the database) and the worker will send the messages to Kafka, which will deliver them to the `AccountService`. The outbox pattern guarantees at-least-once delivery, it does not guarantee that duplicate events will not be sent, since the background worker may crash or Kafka may not acknowledge the event as sent, so the outbox table may not mark a payment as processed and resend it again. Once the worker processes an event, the outbox table marks it as processed. Afterwards, the event is usually kept for some time then deleted from the outbox table. If Kafka doesn't acknowledge that the event was sent, the outbox table will not mark it as processed. One thing that needs to be taken into consideration here is that a payment can be a partial one, i.e. multiple payments may occur. This may be possible if processing one payment resolves to multiple `PaymentCompleted` events to be dispatched. Assuming we have a `PaymentProcessingCommand`, the following pseudocode should handle the producer side:

```
public class PaymentProcessingCommandHandler
{
  public Result Handle(PaymentRequest request, CancellationToken ct)
  {
    bool isRequestValid = ValidatePaymentRequest(request);

    if (isRequestValid)
    {
      bool isProcessSuccess = await _paymentRepository.ProcessPayment(request);

      return isProcessSuccess ? Result.Success() : Result.Failed("Failed to process payment");
    }
    else
    {
      return Result.Failed("Invalid payment request");
    }
  }
}
```

The `ProcessPayment()` method may call a SQL stored procedure where the payment is processed (data is written in the database). As mentioned previously, the write in the database and in the outbox table must be done in the same transaction, to prevent false events or missing events. The stored procedure should look something like this:

```
CREATE OR ALTER PROCEDURE ProcessPayment

...

BEGIN TRANSACTION

/* process payment logic */

INSERT INTO ProcessedPayments -- outbox table
(
  VALUES(`EventId` (NEWGUID()), `PaymentId`, `PlayerId`, `Amount`, `Currency`, `Timestamp`),
  VALUES(`EventId` (NEWGUID()), `PaymentId`, `PlayerId`, `Amount`, `Currency`, `Timestamp`), // For partial payments, if multiple events occur
   ...
)

...

COMMIT
```

If one payment creates multiple `PaymentCompleted` events, we will need a surrogate `EventId` key, which will be different for all `PaymentCompleted` events to guarantee deduplication of events. The producer must send this, so that the consumer will know what is duplicate what is not. If each payment dispatches a single `PaymentCompleted` event, the `PaymentId` key of the payment is enough for that purpose. Next step is to configure the worker that would query the outbox table for the events:

```
public class BackgroundWorker
{
  public async Task ProcessEvents(CancellationToken ct)
  {
    while (!ct.IsCancellationRequested && timer.ShouldQueryOutboxTable)
    {
      IReadOnlyList<PaymentCompleted> events = await _outboxRepository.ReadEvents();

      var eventMessages = events.Select(x => new EventMessage(Key: x.PlayerId, Value: Serialize(x), Headers: { event-type: "payment-completed", ... })).ToList();

      for (int i = 0; i < eventMessages.Count; i++)
      {
        await _producer.Produce("payments-completed-topic", eventMessages[i]);

        _logger.LogInformation("Payment dispatched with event ID: {EventId} for payment ID: {PaymentId}", eventMessages[i].EventId, events[i].PaymentId);

        _outboxRepository.MarkSent(events[i].EventId); // Mark the event as process in the outbox table
      }
    }
  }
}
```

The worker, as mentioned previously, queries the events from the outbox table, maps them properly (serialization, adding event metadata, setting the partition key, etc.). Here, the PlayerId has been chosen as the partition key, as the `AccountingService` generates reports, so it likely generates those reports per player.

Moving on to the consumer side. The consumer side implements the transactional inbox pattern, which ensures that duplicate events are not processed. On each successful processing of a `PaymentCompleted` event, within the same transaction, the consumer write the event in an inbox table. Prior to processing an event, the consumer queries the inbox table (in our case by the `EventId` key) to ensure that the same event wasn't already processed. The inbox table is key for idempotency here. The consumer would look like the following:

```
public class EventConsumer
{
  private const int MaxAttempts = 3;

  public async Task ProcessMessage(CancellationToken ct)
  {
    while(!ct.IsCancellationRequested)
    {
      var message = _consumer.Consume(ct);
    
      for (int attempt = 1; attempt <= MaxAttempts; attempt++)
      {
        try
        {
          /* optional check for already processed in the inbox table */
          var deserializedMessage = JsonSerializer.Deserialize<PaymentCompleted>(message.Message.Value); // can be wrapped in a try/catch with immediate DLQ if JSON body is malformed for example
      
          bool isAlreadyProcessed = _inboxRepository.CheckIfEventIsProcessedByEventId(deserializedMessage.EventId);

          if (isAlreadyProcessed)
          {
            _consumer.Commit(message); // Discard if duplicate

            _logger.LogWarning("Duplicate message received");

            break; // exit the for, go for another message, this one is a duplicate
          }
        
          await _eventProcessor.ProcessAsync(deserializedMessage);

          _consumer.Commit(message);

          _logger.LogInformation("Message successfully processed for event ID: {EventId}, payment ID: {PaymentId} and player ID: {playerId}", deserializedMessage.EventId, deserializedMessage.PaymentId, deserializedMessage.PlayerId);

          break;
        }
        catch (TransientException ex) when (attempt < MaxAttempts) // API crash, database crash, ... - usually consumer related failures; retry if more attempts allowed
        {
          await Task.Delay(backoff); // Retry processing the message again later

          _logger.LogError(ex, "Failed to process message for event ID: ...", [params]);
        }
        catch (PermanentException | TransientException ex) // permanent exceptions: malformed message JSON, invalid partition key, invalid metadata, ... - usually message related failure or last attempt with a TransientException
        {
          await SendToDlq(message); // DLQ immediately

          _consumer.Commit(message);

          _logger.LogError(ex, "Failed to process message. Message is relayed to the DLQ. ...", [params]);

          break;
        }
      }
    }
  }
}
```

Analogously to the producer side, the `ProcessAsync()` method would use a SQL stored procedure where the event process and the inbox table write will be in a single transaction. For example, `ProcessAsync()` would call a SQL procedure similar to this:

```
CREATE OR ALTER PROCEDURE ProcessMessage

...

BEGIN TRANSACTION

INSERT INTO ProcessedEvents -- inbox table
VALUES (...) -- primary key would be `EventId` (deduplication key), also the entire event message would be stored here alongside timestamp of when it was received
ON CONFLICT (EventId) DO NOTHING

IF @@ROWCOUNT = 1
BEGIN
  /* process payment completed consumer logic */ -- process logic only if event successfully inserted in the inbox table
END

COMMIT

...
```

It is important to note that the maximum number of retry attempts for a message are configurable, we can set this event to anything we want. After all attempts are exhausted, the message is sent to the DLQ (which is a different topic, example `processed-payments-completed-dlq`) with its ID, the message body and the exception message. In the DLQ, the failed events can be reviewed for the reason of failure.
