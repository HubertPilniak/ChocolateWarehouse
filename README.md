
# ChocolateWarehouse

Aplikacja internetowa do zarządzania stanami magazynowymi i zamówieniami w firmie produkującej oraz sprzedającej wyroby czekoladowe.

## Technologie

- C# / .NET 10
- ASP.NET Core Razor Pages
- Entity Framework Core 10
- SQLite
- Bootstrap
- xUnit
- Playwright
- NBomber

## Funkcjonalności

- Zarządzanie produktami i magazynem centralnym.
- Rejestrowanie przyjęć produkcji.
- Obsługa wielu sklepów i ich niezależnych stanów magazynowych.
- Składanie i anulowanie zamówień.
- Historia operacji magazynowych.
- Indywidualne minimalne stany produktów dla sklepów.
- Uwierzytelnianie i podział uprawnień na role Warehouse i Store.

## Uruchomienie

Wymagany jest .NET 10 SDK.

W katalogu głównym rozwiązania:

```powershell
dotnet restore .\ChocolateWarehouse.slnx
dotnet run --project .\ChocolateWarehouse\ChocolateWarehouse.csproj
```

## Konta demonstracyjne

| Rola | Login | Hasło |
|---|---|---|
| Magazyn | magazyn | magazyn123 |
| Sklep Warszawa | warszawa | sklep123 |

Konta i hasła są przeznaczone wyłącznie do demonstracji projektu.

## Testy

Testy xUnit:

```powershell
dotnet test .\ChocolateWarehouse.Tests\ChocolateWarehouse.Tests.csproj
```

Testy E2E Playwright:

```powershell
dotnet test .\ChocolateWarehouse.E2E.Tests\ChocolateWarehouse.E2E.Tests.csproj
```

Test wydajnościowy NBomber:

```powershell
dotnet run -c Release --project .\ChocolateWarehouse.LoadTests\ChocolateWarehouse.LoadTests.csproj
```

## Wyniki testów

Weryfikacja z 12.12.2026:

- xUnit: 52 zaliczone, 0 błędów.
- Playwright E2E: 2 zaliczone, 0 błędów.
- NBomber: 600 żądań, 600 poprawnych odpowiedzi, 0 błędów.
- Obciążenie NBomber: 5 żądań/s przez 2 minuty.
- p95 czasu odpowiedzi: 3,63 ms.

Wyniki wydajnościowe dotyczą lokalnego środowiska testowego.

## Scenariusze BDD

Scenariusze Given–When–Then znajdują się w `ChocolateWarehouse/BDD/scenarios.feature`. Są dokumentacją scenariuszy akceptacyjnych, nie są obecnie automatycznie wykonywane.

## Raporty i dokumentacja

Raporty NBomber znajdują się w katalogu `reports`.
