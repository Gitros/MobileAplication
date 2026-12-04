# Supplement Store

Sklep z suplementami: REST API w .NET 10 zbudowane w Clean Architecture oraz aplikacja mobilna w React Native, która z niego korzysta.

## Backend

- **Clean Architecture:** warstwy Domain, Application, Infrastructure i API
- **CQRS z MediatR:** komendy i zapytania pogrupowane według funkcji (`Features/Products`, `Features/Orders` itd.)
- **Walidacja:** FluentValidation podpięte w pipeline MediatR (`ValidationBehavior`)
- **Obsługa błędów:** globalny `ExceptionHandlingMiddleware`
- **Dane:** EF Core + PostgreSQL, repozytoria i Unit of Work, mapowanie przez AutoMapper
- **Start aplikacji:** migracje i seed danych wykonują się automatycznie
- **Dokumentacja API:** OpenAPI + Scalar
- **Docker:** Dockerfile dla API i docker-compose z bazą PostgreSQL

Moduły: produkty, kategorie, marki, tagi, klienci i ich adresy, zamówienia ze statusami, opinie o produktach.

## Aplikacja mobilna

React Native 0.85, React Navigation (zakładki + stos ekranów), TanStack Query i axios do komunikacji z API, react-hook-form + zod do formularzy, zustand do stanu.

Ekrany: lista i szczegóły produktów, zamówienia, klienci i adresy, opinie oraz panel administratora (kategorie, marki, tagi).

## Struktura

```
SolutionOrdersMobile.Domain/          encje, enumy, interfejsy repozytoriów
SolutionOrdersMobile.Application/     komendy, zapytania, DTO, walidacja, mapowanie
SolutionOrdersMobile.Infrastructure/  DbContext, konfiguracje EF, repozytoria, migracje, seed
SolutionOrdersMobile.API/             kontrolery, middleware, konfiguracja
SolutionOrdersMobile/                 aplikacja React Native
```

## Uruchomienie

### API w Dockerze (najprościej)

Utwórz w katalogu głównym plik `.env`:

```env
DB_USER=supplementuser
DB_PASSWORD=twoje_haslo
```

A potem:

```bash
docker compose up --build
```

API wystartuje na `http://localhost:8080`, a migracje i dane startowe wgrają się same. Dokumentacja API jest pod `/scalar`.

### API bez Dockera

Wymagania: .NET 10 SDK i PostgreSQL.

1. **Baza danych:** utwórz bazę i użytkownika zgodnie z connection stringiem w `SolutionOrdersMobile.API/appsettings.json` albo podaj własny:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=SupplementStore;Username=...;Password=..." --project SolutionOrdersMobile.API
   ```
2. **API:**
   ```bash
   dotnet run --project SolutionOrdersMobile.API
   ```
   Migracje i dane startowe wgrają się same. Dokumentacja API jest pod `/scalar`.
### Aplikacja mobilna

Wymagania: Node.js, pnpm i Android Studio (emulator albo telefon).

Ustaw adres API w `SolutionOrdersMobile/src/api/client.ts`, a potem:

```bash
cd SolutionOrdersMobile
pnpm install
pnpm android
```
