// Integration tests share external infrastructure (KurrentDB, RabbitMQ), so they
// must not run in parallel — concurrent tests would cross-contaminate streams and
// exchange traffic.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
