## Player Wallet API

A wallet API that creates transactions for a specific player, calculates the player's current balance and returns the player's transactions ordered by their timestamp (descending order, newest to oldest).

The API is an ASP.NET Core API that uses in-memory storage. The reason for the in-memory storage was simplicity. Application uses locks to ensure that no concurrent threads would add transactions or modify the balance at the same time. Project follows the Clean Architecture design philosophy.

Solution is divided into multiple projects:
- `Domain` - contains the domain models and validations
- `Application` - contains the interfaces, the wallet service that implements the business flows and a domain to DTO mapper
- `Infrastructure` - contains the repository, handles data storage (in-memory)
- `Contracts` - common project that contains DTOs, request/response models, error codes and messages, `Result` classes (project uses the `Result` pattern for validations)
- `Tests` - contains unit and repository tests
- `Api` - contains the controller, result to status code mapper and configuration settings 

Requirements:
- .NET 10

How to run:
1. Clone the repo to the local disk
2. Go to the `PlayerWalletApi` in the `Player Wallet API` folder
3. Open the solution in Visual Studio or any .NET IDE and start the solution from there
- Alternatively, use the following command:

```dotnet run --launch-profile https --project PlayerWalletApi```


The server listens on `localhost:7288`. Afterwards, open the following link in a web browser: `https://localhost:7288/swagger`

The Swagger UI will be open which shows all endpoints the API supports. Currently, there is no authentication added, so the endpoints can be freely tested.

How to run the tests:
After cloning the repository, in the `PlayerWalletApi` folder simply run `dotnet test`
