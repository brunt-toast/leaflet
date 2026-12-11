# brunt-toast/leaflet

![.Net](https://img.shields.io/badge/.NET-5C2D91?style=for-the-badge&logo=.net&logoColor=white)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=csharp&logoColor=white)
![SQLite](https://img.shields.io/badge/sqlite-%2307405e.svg?style=for-the-badge&logo=sqlite&logoColor=white)
![macOS](https://img.shields.io/badge/mac%20os-%23000000.svg?style=for-the-badge&logo=macos&logoColor=F0F0F0&logoSize=auto)
![Linux](https://img.shields.io/badge/Linux-%23FCC624.svg?style=for-the-badge&logo=linux&logoColor=black)
![Docker](https://img.shields.io/badge/docker-%230db7ed.svg?style=for-the-badge&logo=docker&logoColor=white)

Privacy-always messaging, architecturally incompatible with corporate-interest enshittification.

## 📋 Prerequisites

To get started, you'll need the .NET 6 SDK or higher. Run [script/dotnet-install.ps1](./script/dotnet-install.ps1) (Windows) or [script/dotnet-install.sh](./script/dotnet-install.sh) (MacOS, Linux) to get started.

## 🚀 Get started

* Get hooks using `git config core.hooksPath '$GIT_DIR/../hooks'`
* Restore tools using `dotnet tool restore`

For API development, start with `src/Api/Controllers` to discover core features.

For client development, reference `src/LibClient` and check out its public API surface.

## ▶️ Run

To run in development, use `dotnet run src/Api`.

## 🧪 Test

To run all tests, use `dotnet test`.

### 📊 Coverage

To generate a coverage report, use `dotnet test --collect:"XPlat Code Coverage"`.

To render the coverage report, use `dotnet reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html` (prerequisite: `dotnet tool restore`). This will generate a coverage report at [/coveragereport/index.html](./coveragereport/index.html).

### 📈 Benchmarks

No benchmarks exist for this project yet.

## 🛳️ Deploy

To deploy, use `docker compose up`.

## ⚖️ Licensing

This project is released under the GNU General Public License v3.0 (GPL3).

No third party notices are known to apply.

For more information, see [LICENSE.md](./LICENSE.md).
