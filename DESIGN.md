# Photo Print Shop Service: Design

## Components

The service is one .NET 8 process. **The database is the queue**: the API saves orders in SQLite, and a background worker reads them from there. The API and the worker never call each other. Every order is saved in the database before the customer gets a response, so a restart cannot lose it.

```mermaid
flowchart LR
    Site(["Shop website"])

    subgraph Service["Print shop service"]
        direction LR
        Api["Orders API"]
        Db[("SQLite<br/>orders = the queue")]
        Fault["Fault flag<br/>in memory"]
        Worker["Printer worker<br/>one order at a time"]
    end

    Printer["Printer<br/>simulated delay"]

    Site <-->|"HTTP"| Api
    Api <-->|"save, read"| Db
    Db <-->|"next order, progress"| Worker
    Worker -->|"one copy"| Printer
    Api -.-|"read"| Fault
    Fault -.-|"set, clear"| Worker

    classDef outside fill:#f3f4f6,stroke:#6b7280,color:#111827
    classDef code fill:#dbeafe,stroke:#2563eb,color:#111827
    classDef data fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef memory fill:#fef3c7,stroke:#d97706,color:#111827
    class Site,Printer outside
    class Api,Worker code
    class Db data
    class Fault memory
    style Service fill:#ffffff,stroke:#9ca3af,color:#111827
```

- **Orders API** checks the request, saves the order as `Received` and answers at once. It never waits for the printer. An invalid order, for example with no photos, with `copies` of 0 or less, or with a file that is not an image (such as `notes.pdf`), gets 400 Bad Request with a clear message.
- **Printer worker** handles one order at a time: the unfinished order (`Received` or `Printing`) with the lowest `Id`. When there is no work, it waits for a short polling interval.
- **IPrinter** prints one copy. Here it is only a delay. Tests replace it with a fake.
- **Fault flag** remembers that the worker is failing right now. The worker sets it on an unexpected error. The worker clears it when a copy is printed, when an order becomes `Ready` or `Failed`, or when it finds no waiting orders. It is in memory because the database itself may be the problem.

The printing delay, the polling interval and `RetryDelay` (see below) are set in `appsettings.json`.

**Additions.** The assignment does not ask for the delay notice (with the fault flag and `DelayedByFault`) or for the customer retry. I added them for two reasons: the customer should know when a problem on our side delays the order, and should be able to try again if the order fails because of it.

## Data model

| Table | Fields |
|---|---|
| `Order` | `Id`, `RequestId` (unique), `CustomerName`, `Status`, `FailureReason?`, `CanRetry`, `Attempts`, `CreatedAt`, `StartedAt?`, `CompletedAt?`, `DelayedByFault` |
| `OrderPhoto` | `Id`, `OrderId`, `FileName`, `Size`, `Copies` |
| `PrintedCopy` | `Id`, `OrderPhotoId`, `CopyNumber`, `PrintedAt`; unique on (`OrderPhotoId`, `CopyNumber`) |

Relationships:

- `Order` 1 → many `OrderPhoto` (by `OrderId`): an order has one or more photos.
- `OrderPhoto` 1 → many `PrintedCopy` (by `OrderPhotoId`): a photo has one row for each copy that was already printed, so it starts with none.

Status: `Received` → `Printing` → `Ready` or `Failed`. The worker never moves it backwards. Only a customer retry moves an order from `Failed` back to `Received`.

## What happens when the printing of an order fails?

- **Bad file.** The worker looks for a photo named `corrupted`, with any image extension, before it prints the first copy, so a bad order is never half printed. Only the worker checks this. The API accepts the order, because a name such as `corrupted.jpg` is a valid image name, and the API does not get the file itself. The order becomes `Failed`, with a `failureReason` that the customer can see. Trying the same file again cannot help, so `canRetry` is false. The worker then takes the next order.
- **Unexpected error**, such as a printer or database error. The worker logs it, waits for `RetryDelay` (10 seconds by default) and tries the same order again. This gives a short fault time to pass. It continues from the first missing copy.
- **Repeated errors.** `Attempts` counts attempts in a row that printed nothing. It goes back to 0 with every printed copy. After 3 such attempts the order becomes `Failed` with `canRetry` true, so it cannot block the queue forever. If all the copies are already printed, the order becomes `Ready`, whatever the count is.

**Customer retry.** The website can show a "Try again" button when `canRetry` is true. It calls `POST /orders/{id}/retry`, which puts the same order back in the queue with `Attempts` = 0. Copies that were already printed are not printed again.

While a fault on our side delays an unfinished order, the response includes a `notice` that says we are sorry for the delay. Internal error details go only to the log.

## What happens when the same order is sent twice?

`RequestId` has a unique index, and this is the real guarantee. Checking before the insert is not enough, because parallel requests can all pass the check. The API tries to insert. If SQLite reports that the `RequestId` already exists, the API loads the existing order and returns it with 200 (a new order gets 201). If the second request has a different body, the original order is still returned.

## What happens to orders if the service restarts?

- **Waiting orders** are in the database, so the worker finds them again.
- **The order being printed** stays in `Printing`. There is only one worker, so an order that it finds in `Printing` was interrupted. The worker skips copies that have a `PrintedCopy` row and prints only the missing ones. A crash and a normal stop work the same way.
- **`Attempts`** is saved in the database, so a restart does not reset it. An order that crashes the service again and again also ends as `Failed`.
- **The customer** sees the `notice`: at startup, if an order was interrupted, all unfinished orders are marked `DelayedByFault`.

## Known limits

- **With a real printer, a copy could still be printed twice**, if the service stops or the save fails after the paper comes out and before the row is saved. To close this gap, we would send each copy with a unique job id (`OrderPhotoId` + `CopyNumber`) and ask the printer whether that job was completed. In this simulation, a copy counts as printed when its row is saved.
- **A long printer fault can still fail orders**, about 2 per minute. One problematic order can hold the queue for about 30 seconds.
- **Only one instance of the service may run.** Two workers would take the same order.
- **While the service is down it cannot answer**, so the website must show its own message.

## Two hardest decisions

### Decision 1: What to do when printing fails

**What I decided:** The service tries again by itself, but not forever. It waits 10 seconds between attempts, and after 3 failed attempts in a row the order becomes `Failed`. Until then, the customer sees a notice that we are sorry for the delay and are working on the problem. After that, the customer sees a clear message and can choose to try again. A corrupted file fails immediately, because trying again cannot fix it.

**Alternatives I considered, and why I did not choose them:** One option was to tell the customer about every failure immediately. I did not want to involve customers in problems that we may be able to solve ourselves. The other option was to keep trying until it works, but then the customer might wait without knowing what is happening. I chose a middle way.

**What I had to learn in order to decide, and where I learned it:** I learned about the Retry pattern. The main idea is to separate two kinds of failures. A temporary failure, such as a printer that does not respond for a moment, may pass, so it makes sense to wait and try again. A permanent failure, such as a corrupted file, will not pass, so trying again only wastes time. I also learned that retries need a limit and a delay between them. Without a limit, one order can block the queue forever, and without a delay, all the attempts end before the problem has time to pass. I learned this from an article in the Microsoft documentation: [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).

### Decision 2: What to do with an order that was interrupted by a restart

**What I decided:** The service continues the order from the first copy that is still missing. A customer can ask for several copies of the same photo (the `copies` field), so it is not enough to know which photo was being printed. It was important to me that after a restart the service continues from the exact copy where it stopped. For this I added a `PrintedCopy` table, which saves the number of each printed copy. I wanted customers to enjoy the service and get exactly what they ordered, without extra prints that they did not expect.

**One alternative I considered, and why I did not choose it:** My first idea was to print the whole order again from the beginning, because it is the simplest solution. I did not choose it because the customer could get the same copies twice. I also thought about marking the order as `Failed`, but I did not want the customer to suffer from a problem on our side.

**What I had to learn in order to decide, and where I learned it:** While making this decision, I looked for a way to continue an interrupted order from the exact point where it stopped, so the customer does not get the same copies twice. This is how I learned about checkpointing: a long task saves its progress after each step, so after a failure it continues from the last saved point. In my design, each `PrintedCopy` row is a checkpoint. For example, if a customer ordered 5 copies and copies 1 to 3 are saved, only copies 4 and 5 are printed after a restart. I also learned that this has a limit: with a real printer, the service could stop after the paper comes out and before the row is saved, and then that copy would be printed again. I read about checkpointing in Microsoft's ["Background jobs"](https://learn.microsoft.com/en-us/azure/architecture/best-practices/background-jobs) article, and discussed the edge cases with AI tools.
