# Velocity HR v2

This is the hiring slice of an HR app: apply, review, interview, select or reject.
this is the design and the empty structure. The one-page design is in [docs/DESIGN.md](docs/DESIGN.md).

| Folder | What is in it |
|---|---|
| `src/VelocityHR.Api` | Starts the app and switches the modules on |
| `src/VelocityHR.Jobs` | Jobs module |
| `src/VelocityHR.Hiring` | Hiring module, the core |
| `src/VelocityHR.Notifications` | Emails module |
| `src/VelocityHR.Contracts` | The only things modules share: one interface and the events |
| `tests/VelocityHR.Tests` | Checks that the app starts and that no module uses another one |

Each module will have four folders: `Domain` (the rules), `Application` (what the app can do), `Infrastructure`
(the database) and `Endpoints` (HTTP).

Run it, then open http://localhost:5249/health:

    dotnet run --project src/VelocityHR.Api
