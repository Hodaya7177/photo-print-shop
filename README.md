# Photo Print Shop Service

A small .NET 8 Web API for a photo print shop. Customers send print orders, a background worker prints them one by one, and customers check when each order is ready.

The design, the diagram and the two hardest decisions are in [DESIGN.md](DESIGN.md).

## Run the service

You need the .NET 8 SDK. Run this from the main folder:

```
dotnet run --project src/PrintShop.Api
```

Then open Swagger at http://localhost:5010/swagger. The example order is already filled in. The SQLite database is created at the first start.

| Endpoint | Purpose |
|---|---|
| `POST /orders` | Creates an order and returns it immediately, with its id and status (201). A repeated `requestId` returns the existing order (200). |
| `GET /orders/{id}` | Returns one order and its current status. |
| `GET /orders?status=Ready` | Returns all orders. The status filter is optional. |
| `POST /orders/{id}/retry` | Puts an order that failed because of a technical problem back in the queue. |

## Run the React page (optional)

You need Node.js 20 or newer. Keep the service running, and run this in a second terminal:

```
cd web
npm install
npm run dev
```

Then open http://localhost:5173.

## Run the tests

```
dotnet test
```

On Windows, stop the service first, because a running service locks its files.

The tests cover the three cases from the assignment: a valid order, a corrupted photo, and 20 identical requests in parallel. They also cover a restart in the middle of an order, a temporary printer fault, a customer retry, a normal stop, and the file type check.

## Check the restart by hand

1. Start the service. In Swagger, send an order with one photo and 10 copies. Each copy takes 2 seconds.
2. After a few seconds, `GET /orders/{id}` shows `Printing`. Stop the service with Ctrl+C. To simulate a crash on Windows, run this in another terminal instead:

   ```
   Stop-Process -Name PrintShop.Api -Force
   ```

3. Start the service again. The order is still `Printing`, and now it has a `notice` about the delay.
4. The order becomes `Ready`, and the notice disappears. Only the missing copies were printed: the `PrintedCopies` table in `src/PrintShop.Api/printshop.db` has exactly one row for each of the 10 copies.

## Check a printer fault by hand

A negative printing time makes every print fail. These settings are only for this run:

```
dotnet run --project src/PrintShop.Api -- --Printer:PrintDelay=-00:00:05 --Printer:RetryDelay=00:00:03
```

Send an order. It gets the delay notice, and after 3 attempts (about 9 seconds) it becomes `Failed` with `canRetry: true`. Then start the service in the normal way, and send `POST /orders/{id}/retry`. The order becomes `Ready`.

## What changed from the design, and why

- **File type check.** The API also rejects a file that is not an image, such as `notes.pdf`, with 400. It is better to tell the customer immediately than to accept an order that cannot be printed.
- **Corrupted photos.** The design looks for `corrupted.jpg`. The code looks for the name `corrupted` with any image extension, because the image type should not matter.
- **React page.** The design does not include a page. I added one to show the whole flow: sending an order, following its status, the delay notice and "Try again".

## What I would do with more time

- **Users and roles.** Customers would see only their own orders. A manager would see all the orders and the logs, and could manage the queue.
- **Real photo upload.** The customer would upload a photo instead of typing a file name.
- **A check of the file itself.** The service would open the photo to see if it is really damaged. Now it checks only the name.

## Skipped on purpose

- **Login, payments, real image files, deployment and external queues** are out of scope in the assignment.
- **More than one instance of the service.** One printer worker is enough here. Two workers would need a way to lock an order, so that they do not print the same one.
- **Automated tests for the React page.** The page is optional, so I tested the service, where the important logic is.

## Where I used AI tools

Claude helped me plan the work and word the documents, and Claude Code wrote code with me.
