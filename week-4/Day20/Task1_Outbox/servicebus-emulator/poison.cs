#:package Azure.Messaging.ServiceBus@7.21.0
#:package Azure.Identity@1.21.0

// Sends one broken message, then shows it in the dead-letter queues. The API must be running.
// Emulator: dotnet run poison.cs
// Azure:    dotnet run poison.cs -- <name>.servicebus.windows.net   (logs in with your az login, no key)
using Azure.Identity;
using Azure.Messaging.ServiceBus;

const string Topic = "quote-created";
const string Emulator =
    "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;";
await using var client = args.Length > 0
    ? new ServiceBusClient(args[0], new DefaultAzureCredential())
    : new ServiceBusClient(Emulator);

var id = $"poison-{DateTime.Now:HHmmss}";
await client.CreateSender(Topic).SendMessageAsync(new ServiceBusMessage("this is not JSON") { MessageId = id });
Console.WriteLine($"Sent {id}. Waiting for the workers to fail 3 times...");
await Task.Delay(TimeSpan.FromSeconds(5));

foreach (var subscription in new[] { "email", "audit" })
{
    var deadLetters = client.CreateReceiver(Topic, subscription, new() { SubQueue = SubQueue.DeadLetter });

    // Peek only looks. The messages stay in the dead-letter queue.
    foreach (var m in await deadLetters.PeekMessagesAsync(maxMessages: 50))
        Console.WriteLine($"[{subscription} DLQ] {m.MessageId} | reason: {m.DeadLetterReason} | body: {m.Body}");
}
