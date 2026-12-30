# HealthTrack

HealthTrack is a website where clients log workouts, meals, and measurements, and share them with a trainer. Trainers write plans and give feedback, and administrators manage the accounts. It is a student project and does not give medical advice.

It is built with ASP.NET Core MVC on .NET 8, Entity Framework Core 8, and SQL Server LocalDB.

## Requirements

- Windows
- Visual Studio 2022 (17.8 or later) with the "ASP.NET and web development" workload
- SQL Server Express LocalDB, which can be added in the Visual Studio Installer
- Internet access for the first build, to download the NuGet packages
- Node.js 20 or later, only for the end-to-end checks

## Starting

1. Open `HealthTrack.sln` in Visual Studio and wait for the package restore.
2. Choose the `https` profile and press F5. Accept the development certificate if asked.
3. The site opens at `https://localhost:7180`.

Without Visual Studio, run this from the `HealthTrack` folder and open the same address:

```
cd HealthTrack.Web
dotnet run
```

The first start creates the database `HealthTrackDb` on `(localdb)\MSSQLLocalDB` and adds the demo data. To start again with fresh data, stop the site, delete that database in SQL Server Object Explorer, and start the site again.

`database/create-database.sql` creates the same tables by hand. It is optional, and has to be run against an empty database called `HealthTrackDb`.

Settings are in `HealthTrack.Web/appsettings.json`.

## Demo accounts

The password is `HealthTrack#2026` for all of them.

| Email | Role |
|---|---|
| `admin@healthtrack.demo` | Administrator |
| `ruwan@healthtrack.demo` | Personal trainer |
| `elena@healthtrack.demo` | Personal trainer (running) |
| `kavya@healthtrack.demo` | Dietitian |
| `joel@healthtrack.demo` | Physiotherapist, waiting for approval |
| `amaya@healthtrack.demo` | Client |
| `dinesh@healthtrack.demo` | Client |
| `tharushi@healthtrack.demo` | Client |
| `malik@healthtrack.demo` | Client, quiet for more than a week |
| `sofia@healthtrack.demo` | Client |
| `nuwan@healthtrack.demo` | Client, new and without a trainer |

## End-to-end checks

The 46 checks use the running website and the demo accounts. Start the site with the `http` profile and a higher sign-in limit, because the checks sign in more often than the normal 20 times a minute:

```
cd HealthTrack.Web
dotnet run --launch-profile http -- --Security:SignInAttemptsPerMinute=200
```

Then open a second terminal in the `HealthTrack` folder:

```
node tests/end-to-end.mjs
```

Each check prints PASS or FAIL, and the last line gives the total. The checks add test users and appointments to the database. They can be run again without clearing it. To test another address, set the `HEALTHTRACK_URL` environment variable.

## Folders

```
HealthTrack.sln
database/                  SQL script for the tables
tests/                     end-to-end checks
HealthTrack.Web/
  Controllers/             handle requests and choose the page
  Services/                business rules, reminders, and reports
  Models/Entities/         classes stored in the database
  Models/ViewModels/       data and validation for forms and pages
  Data/                    database context, migrations, and demo data
  Infrastructure/          encryption, validation, and other helpers
  ViewComponents/          the notification bell
  Views/                   Razor pages
  wwwroot/                 CSS, JavaScript, and local libraries
```
