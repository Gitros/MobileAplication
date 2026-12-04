# Supplement Store

[![CI](https://github.com/Gitros/supplement-store/actions/workflows/ci.yml/badge.svg)](https://github.com/Gitros/supplement-store/actions/workflows/ci.yml)

Sklep z suplementami: REST API w .NET 10 zbudowane w Clean Architecture oraz aplikacja mobilna w React Native, która z niego korzysta. Poza CRUD-em katalogu API pilnuje reguł biznesowych: stanu magazynowego, cyklu życia zamówienia i uprawnień użytkowników.

## Logika biznesowa

### Magazyn

- Złożenie zamówienia sprawdza, czy każdy produkt istnieje, jest aktywny i ma wystarczający stan, a potem rezerwuje towar (`Product.DecreaseStock`).
- Zmniejszony stan i nowe zamówienie zapisują się w jednym `SaveChanges`, czyli w jednej transakcji: albo zapisuje się wszystko, albo nic.
- Produkty z zamówienia są pobierane jednym zapytaniem (`GetByIdsAsync`), nie w pętli. Ten sam produkt podany kilka razy jest łączony w jedną pozycję.
- Cena pozycji jest zapamiętywana w chwili złożenia zamówienia, więc późniejsza zmiana ceny produktu jej nie zmienia.
- Adres dostawy musi należeć do klienta, który składa zamówienie.
- Anulowanie zamówienia zwraca towar na stan. Usunąć można tylko zamówienie anulowane, żeby nie „zgubić” zarezerwowanego towaru.
- **Współbieżność:** `Product` ma token współbieżności zmapowany na systemową kolumnę `xmin` w PostgreSQL. Jeśli dwa żądania odczytają ten sam stan i oba spróbują go zmienić, drugie dostaje `409 Conflict` z czytelnym komunikatem zamiast nadpisać stan. Dodatkowo constraint `CHECK ("StockQuantity" >= 0)` w bazie jest ostatnią linią obrony.

### Statusy zamówienia

Zmiana statusu jest zamknięta w encji `Order` (metody `MarkAsPaid`, `Ship`, `Deliver`, `Cancel`), która zna dozwolone przejścia:

```
Pending ──► Paid ──► Shipped ──► Delivered
   │          │
   └──────────┴──► Cancelled   (tylko przed wysyłką, zwraca towar na stan)
```

- Niedozwolone przejście rzuca `InvalidOrderStatusTransitionException`, a API odpowiada `409` z komunikatem, np. *Cannot change order status from Pending to Shipped. Allowed next statuses: Paid, Cancelled.*
- `OrderDto` zawiera listę `allowedStatusTransitions`, więc aplikacja mobilna pokazuje tylko przyciski, które mają sens.

### Role i uprawnienia

Logowanie JWT z rolami **Admin** i **Customer**. Hasła są hashowane przez `PasswordHasher` z ASP.NET Core Identity (PBKDF2 z solą). Rejestracja tworzy profil klienta i konto z rolą Customer.

| Zasób | Bez logowania | Customer | Admin |
| --- | --- | --- | --- |
| Produkty, kategorie, marki, tagi | odczyt | odczyt | pełny CRUD |
| Zamówienia | — | własne: podgląd, składanie, anulowanie przed wysyłką | wszystkie, zmiana statusu, usuwanie anulowanych |
| Klienci i adresy | — | własny profil i własne adresy | wszyscy |
| Opinie | odczyt | dodawanie (raz na produkt), edycja i usuwanie własnych | usuwanie |

Domyślnie każdy endpoint wymaga zalogowania (fallback policy), a publiczne są oznaczone jawnie przez `[AllowAnonymous]`. Sprawdzanie, czy zasób należy do użytkownika, odbywa się w handlerach, więc da się je testować bez HTTP. Identyfikator klienta przy składaniu zamówienia i dodawaniu opinii pochodzi z tokena, nie z treści żądania.

### Obsługa błędów

`ExceptionHandlingMiddleware` zamienia wyjątki na spójne odpowiedzi `{ "message": "...", "errors": [...] }`:

| Wyjątek | Kod |
| --- | --- |
| `ValidationException` (FluentValidation), `DomainException` | 400 |
| `AuthenticationFailedException` | 401 |
| `ForbiddenAccessException` | 403 |
| `NotFoundException` | 404 |
| `DomainConflictException` (brak towaru, niedozwolone przejście statusu), `ConcurrencyConflictException` | 409 |

## Backend

- **Clean Architecture:** warstwy Domain, Application, Infrastructure i API. Reguły biznesowe żyją w encjach domenowych (`Order`, `Product`), a nie w kontrolerach.
- **CQRS z MediatR:** komendy i zapytania pogrupowane według funkcji (`Features/Orders`, `Features/Auth` itd.)
- **Walidacja:** FluentValidation podpięte w pipeline MediatR (`ValidationBehavior`)
- **Dane:** EF Core + PostgreSQL, repozytoria i Unit of Work, mapowanie przez AutoMapper
- **Bezpieczeństwo:** JWT Bearer, role, hashowanie haseł, sekrety poza repozytorium (user-secrets albo `.env`)
- **Start aplikacji:** migracje i seed danych (katalog i konto admina) wykonują się automatycznie
- **Dokumentacja API:** OpenAPI + Scalar z obsługą tokena Bearer
- **Docker:** Dockerfile dla API i docker-compose z bazą PostgreSQL

## Aplikacja mobilna

React Native 0.85, React Navigation (zakładki + stos ekranów), TanStack Query i axios do komunikacji z API, react-hook-form + zod do formularzy, zustand do stanu.

- Ekrany logowania i rejestracji. Token jest trzymany w bezpiecznym magazynie systemu (`react-native-keychain`: Keychain na iOS, Keystore na Androidzie).
- Interceptor axios dokleja token do każdego żądania, a przy odpowiedzi 401 czyści sesję i cache zapytań, po czym wraca do ekranu logowania.
- Widoki zależą od roli: panel admina i lista klientów są widoczne tylko dla administratora, a klient składa zamówienia na swoje adresy, może je anulować przed wysyłką i dodaje opinie.
- Komunikaty błędów z API (np. brak towaru) są pokazywane użytkownikowi.

## Testy

```bash
dotnet test
```

- **`SolutionOrdersMobile.UnitTests`** (xUnit + NSubstitute): przejścia statusów w `Order` (wszystkie dozwolone i niedozwolone pary), rezerwacja i zwrot stanu w `Product`, handlery: zmniejszenie stanu, jedno zapytanie o produkty, brak towaru, cudzy adres, nieznany produkt, anulowanie przez właściciela i przez innego klienta, rejestracja i logowanie.
- **`SolutionOrdersMobile.IntegrationTests`** (WebApplicationFactory + Testcontainers z PostgreSQL): pełne żądania HTTP na prawdziwej bazie z migracjami. Sprawdzają uprawnienia (401 i 403), widoczność cudzych zamówień, zmianę stanu po zamówieniu i anulowaniu, 409 przy braku towaru i złym przejściu statusu, wyścig ośmiu klientów o ostatnią sztukę (przechodzi dokładnie jedno zamówienie) oraz wykrycie nieaktualnego `xmin`.

Testy integracyjne wymagają działającego Dockera.

**CI:** GitHub Actions (`.github/workflows/ci.yml`) przy każdym pushu buduje rozwiązanie, uruchamia wszystkie testy, a dla aplikacji mobilnej wykonuje `pnpm lint` i `pnpm typecheck`.

## Struktura

```
SolutionOrdersMobile.Domain/             encje z regułami biznesowymi, enumy, wyjątki domenowe, interfejsy repozytoriów
SolutionOrdersMobile.Application/        komendy, zapytania, DTO, walidacja, mapowanie, interfejsy (bieżący użytkownik, tokeny, hasła)
SolutionOrdersMobile.Infrastructure/     DbContext, konfiguracje EF, repozytoria, migracje, seed, JWT i hashowanie haseł
SolutionOrdersMobile.API/                kontrolery, middleware, autoryzacja, konfiguracja
SolutionOrdersMobile.UnitTests/          testy domeny i handlerów
SolutionOrdersMobile.IntegrationTests/   testy API na PostgreSQL w kontenerze
SolutionOrdersMobile/                    aplikacja React Native
```

## Uruchomienie

### API w Dockerze (najprościej)

Skopiuj przykładową konfigurację. Zawiera gotowe wartości **tylko do lokalnych testów** (hasło do bazy, klucz JWT, konto admina):

```bash
cp .env.example .env          # PowerShell: Copy-Item .env.example .env
docker compose up --build
```

API wystartuje na `http://localhost:8080`, a migracje, dane startowe i konto administratora utworzą się same. Dokumentacja API jest pod `http://localhost:8080/scalar`.

Konto administratora do testów (z `.env.example`): `admin@example.com` / `Admin123!dev`. Konto klienta załóż przez `POST /api/auth/register` albo w aplikacji mobilnej.

Zmienne w `.env`:

| Zmienna | Opis |
| --- | --- |
| `DB_USER`, `DB_PASSWORD` | dane do bazy PostgreSQL w kontenerze |
| `JWT_KEY` | klucz do podpisywania tokenów, co najmniej 32 znaki (wymagany) |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | konto administratora tworzone przy pierwszym starcie (opcjonalne) |

### API bez Dockera

Wymagania: .NET 10 SDK i PostgreSQL.

1. **Baza danych:** `appsettings.Development.json` zawiera connection string do lokalnej bazy z testowym hasłem. Utwórz taką bazę albo podaj własny connection string:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SupplementStore;Username=...;Password=..." --project SolutionOrdersMobile.API
   ```
2. **Klucz JWT i konto admina** (user-secrets, poza repozytorium):
   ```bash
   dotnet user-secrets set "Jwt:Key" "<co najmniej 32 losowe znaki>" --project SolutionOrdersMobile.API
   dotnet user-secrets set "AdminAccount:Email" "admin@example.com" --project SolutionOrdersMobile.API
   dotnet user-secrets set "AdminAccount:Password" "<hasło admina>" --project SolutionOrdersMobile.API
   ```
   Bez `Jwt:Key` API nie wystartuje i powie, czego brakuje. Bez danych admina API działa, ale konto administratora nie zostanie utworzone.
3. **API:**
   ```bash
   dotnet run --project SolutionOrdersMobile.API -- --environment Development
   ```
   Bez profilu uruchomieniowego API nasłuchuje na `http://localhost:5000`, a dokumentacja jest pod `/scalar`.

Nowe migracje tworzy się narzędziem z manifestu w repozytorium:

```bash
dotnet tool restore
dotnet ef migrations add NazwaMigracji -p SolutionOrdersMobile.Infrastructure -s SolutionOrdersMobile.API
```

### Aplikacja mobilna

Wymagania: Node.js (22.11+), pnpm i Android Studio (emulator albo telefon).

Ustaw adres API w `SolutionOrdersMobile/src/api/client.ts`, a potem:

```bash
cd SolutionOrdersMobile
pnpm install
pnpm android
```

`react-native-keychain` to moduł natywny, więc po instalacji zależności aplikację trzeba przebudować (`pnpm android` robi to automatycznie; na iOS dodatkowo `pod install` w katalogu `ios`).

Kontrola jakości: `pnpm lint` i `pnpm typecheck`.
