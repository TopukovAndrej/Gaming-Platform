## Kafka streaming

The following folder contains a markdown file, `kafka_pseudocode.md`, which explains a design approach (with pseudocode) for an event streaming solution with one producer (`PaymentService`) and one consumer (`AccountingService`). The approach takes into consideration not processing duplicate events on the consumer side. The transactional inbox (consumer) / outbox (producer) pattern is used to ensure at-least-once sending and effectively-once processing (idempotency). Partition key is `PlayerId`, since it is assumed that the accounting service generates reports per player.
