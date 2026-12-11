## BonusService

The `BonusService.cs` was a service that returned the active bonuses for a specific player from an external API. The code contained several issues and best practices problems. A markdown file, `issues.md` contains explanation of the issues and best practice violations discovered while reviewing the code. Fixes and improvements were made and are contained within the `BonusServiceFixed.cs` class.

The solution uses implicit `usings` and requires `Microsoft.Extensions.Logging.Abstractions` to run.

Key design decisions:
- `BadGateway` status code is set and an exception is thrown if the external API response contains `"null"` or malformed JSON body.
- `Bonus` (`BonusFixed`) class changed to be a record for data immutability with `required` keyword set for `Id` and `Amount`, since a bonus is meaningless if we get partial data for it (only `Id` or only `Amount`). The `IsActive` property is defaulted to `true`, since external API contract states it should return active bonuses only.
