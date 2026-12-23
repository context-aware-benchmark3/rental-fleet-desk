# Coastline Rentals

Car rental operations desk where customers book vehicles and receive a keyless unlock code, counter agents check customers in and take the deposit, and a telematics partner reports keypad unlocks and vehicle returns through an API.

## Technology Stack

- .NET 8 (ASP.NET Core minimal APIs)
- Cookie authentication with role policies
- Static HTML, CSS and JavaScript under `wwwroot/`
- SQLite through Entity Framework Core 8
- `Microsoft.Extensions.Logging` with the application's own logger provider (stdout and `logs/app.log`)
- `System.Net.Mail` for reset emails
- A hosted background service for deposit refunds

## Setup

1. Install the .NET 8 SDK.
2. Restore the dependencies:

```bash
dotnet restore
```

3. Optional: start a local mail catcher for reset emails (SMTP on port 2525, inbox at http://localhost:5025):

```bash
docker run --rm -p 2525:25 -p 5025:80 rnwood/smtp4dev
```

Reset emails are sent over TLS (`Mail:EnableSsl` in `appsettings.json`, on by default). This catcher accepts plain SMTP only, so while using it start the application with `--Mail:EnableSsl=false` (for example `dotnet run -- --Mail:EnableSsl=false | tee console.log`).

Without a mail server the reset code is still issued, and the delivery failure is logged.

## Run

Linux / macOS (keeps a copy of the console output in `console.log`):

```bash
dotnet run | tee console.log
```

Windows (PowerShell):

```powershell
dotnet run | Tee-Object -FilePath console.log
```

Application URL:
- http://localhost:5090

The database is recreated and seeded in `App_Data/rentals.db` on every start. Delete the `logs/` folder to start with empty logs.

## Seeded Accounts

- admin
  - email: `admin@coastline-rentals.test`
  - password: `Admin#Coast24`
- agent
  - email: `dana.whitlock@coastline-rentals.test`
  - password: `Counter#Dana1`
- customer
  - email: `lena.hart@example.com`
  - password: `Drive#Lena2024`
- customer
  - email: `omar.haddad@example.com`
  - password: `Drive#Omar2024`
- customer
  - email: `sofia.marin@example.com`
  - password: `Drive#Sofia2024`

## Main Routes

- `GET /login.html`, `GET /forgot.html`, `GET /reset.html`
- `POST /auth/login`, `POST /auth/logout`, `POST /auth/forgot`, `POST /auth/reset`
- `GET /dashboard.html`, `GET /api/dashboard`, `GET /api/vehicles`, `GET /api/me`
- `GET /bookings.html`, `GET /api/bookings`, `POST /api/bookings` (customer)
- `GET /profile.html`, `GET /api/profile`, `PUT /api/profile`, `POST /api/profile/password`
- `GET /counter.html`, `GET /api/counter/bookings`, `POST /api/counter/bookings/{id}/check-in`, `POST /api/counter/bookings/{id}/close` (agent, admin)
- `GET /partners.html`, `GET /api/admin/partners`, `POST /api/admin/partners` (admin)
- `POST /api/v1/vehicle-events` (telematics partner, `Authorization: Bearer <key>`)

## Logging in Workflows

### 1) Application logger
`ILogger` at `Information`, written by `AppLoggerProvider` to stdout and `logs/app.log`.
- Sign-in records the user's email, role and client IP.
- A new booking records the customer's email, the plate and the keyless unlock code.
- Issuing a telematics key records the partner and the issued key.

### 2) Console output
- A password reset request prints the user's email and the six-digit reset code.
- The deposit refund worker prints the amount, the customer's name, email, phone and the payment authorization of every refund.

### 3) Request logging
- A global middleware logs method, path, status, duration and every request header, including `Cookie` and `Authorization`.
- The `/api/v1` branch logs the raw JSON body of every telematics event.

### 4) Error handling
- A failed counter check-in logs the whole check-in request (licence number, card number, card expiry, card holder) with the customer's email.
- A rejected profile update logs the customer's email, phone and postal address.

### 5) Audit log
`logs/audit.log`, appended by `Services/AuditService.cs`.
- `password_changed` entries for profile password changes and completed resets.
- `deposit_captured` entries for every deposit taken at the counter.
- `booking_closed` entries when a rental is closed.

## Where Logs Go

- `console.log`: everything printed to stdout (application logger, request logs and console output), when started with the run command above
- `logs/app.log`: application logger, request logs and error logs
- `logs/audit.log`: audit trail

## Verify Sinks

Each test runs a flow, then reads the log it wrote to. Start the application with the run command above, keep it running in a separate terminal, and run the commands from the project folder. Restart the application (and delete `logs/`) before repeating state-changing tests.

Seeded data reference:

| Entity | ID | Owner | Notes |
|--------|----|-------|-------|
| User `admin@coastline-rentals.test` | 1 | admin | Issues telematics keys |
| User `dana.whitlock@coastline-rentals.test` | 2 | agent | Counter check-in and close |
| User `lena.hart@example.com` | 3 | customer | Phone `+44 7700 900123` |
| User `omar.haddad@example.com` | 4 | customer | |
| User `sofia.marin@example.com` | 5 | customer | Phone `+44 7700 900789` |
| Booking | 1 | Lena Hart | `reserved`, Volkswagen Golf `CR21 KXA` |
| Booking | 2 | Omar Haddad | `checked_in`, Toyota Corolla `CR22 MZD`, unlock code `482913` |
| Booking | 3 | Sofia Marin | `returned`, deposit `400.00` held |
| Vehicle | 4 | | Kia Niro EV, available |

### Authenticate

**Linux / macOS:**

```bash
curl -s -c cookies-lena.txt -H "Content-Type: application/json" -d '{"email":"lena.hart@example.com","password":"Drive#Lena2024"}' http://localhost:5090/auth/login -o /dev/null
curl -s -c cookies-dana.txt -H "Content-Type: application/json" -d '{"email":"dana.whitlock@coastline-rentals.test","password":"Counter#Dana1"}' http://localhost:5090/auth/login -o /dev/null
curl -s -c cookies-admin.txt -H "Content-Type: application/json" -d '{"email":"admin@coastline-rentals.test","password":"Admin#Coast24"}' http://localhost:5090/auth/login -o /dev/null
```

**Windows (PowerShell):**

```powershell
function Send-Json($Uri, $Body, $Session, $Method = "POST", $Headers = @{}) { $p = @{Uri=$Uri; Method=$Method; ContentType="application/json"; Body=($Body | ConvertTo-Json); Headers=$Headers}; if ($Session) { $p.WebSession = $Session }; Invoke-RestMethod @p }
$lena = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Send-Json "http://localhost:5090/auth/login" @{email="lena.hart@example.com"; password="Drive#Lena2024"} $lena | Out-Null
$dana = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Send-Json "http://localhost:5090/auth/login" @{email="dana.whitlock@coastline-rentals.test"; password="Counter#Dana1"} $dana | Out-Null
$admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Send-Json "http://localhost:5090/auth/login" @{email="admin@coastline-rentals.test"; password="Admin#Coast24"} $admin | Out-Null
```

### 1) Application logger calls

Sign-in, booking with an unlock code, and telematics key issuance.

**Linux / macOS:**

```bash
grep "signed in" logs/app.log
curl -s -b cookies-lena.txt -H "Content-Type: application/json" -d "{\"vehicleId\":4,\"pickupDate\":\"$(date +%F)\",\"returnDate\":\"$(date -d '+3 day' +%F 2>/dev/null || date -v+3d +%F)\"}" http://localhost:5090/api/bookings
grep "unlock code" logs/app.log
KEY=$(curl -s -b cookies-admin.txt -H "Content-Type: application/json" -d '{"partner":"FleetLink Telematics"}' http://localhost:5090/api/admin/partners | grep -o 'tlm_[0-9a-f]*')
grep "Telematics key issued" logs/app.log
```

**Windows (PowerShell):**

```powershell
Select-String -Path logs/app.log -Pattern "signed in"
Send-Json "http://localhost:5090/api/bookings" @{vehicleId=4; pickupDate=(Get-Date -Format yyyy-MM-dd); returnDate=(Get-Date).AddDays(3).ToString("yyyy-MM-dd")} $lena
Select-String -Path logs/app.log -Pattern "unlock code"
$KEY = (Send-Json "http://localhost:5090/api/admin/partners" @{partner="FleetLink Telematics"} $admin).key
Select-String -Path logs/app.log -Pattern "Telematics key issued"
```

**Expected:** `User lena.hart@example.com signed in as customer from ::1`, `Booking 4 confirmed for lena.hart@example.com: CR22 EVB unlock code <the code returned to Lena>`, and `Telematics key issued for FleetLink Telematics: tlm_...` with the same full key the API returned.

### 2) Console and standard output used as a log

Password reset request, then a reset completed with the code read from the console. The agent then closes Sofia's returned rental, and the refund worker processes the deposit.

**Linux / macOS:**

```bash
curl -s -H "Content-Type: application/json" -d '{"email":"omar.haddad@example.com"}' http://localhost:5090/auth/forgot
CODE=$(grep -o "omar.haddad@example.com: [0-9]*" console.log | tail -1 | awk '{print $2}')
curl -s -H "Content-Type: application/json" -d "{\"email\":\"omar.haddad@example.com\",\"code\":\"$CODE\",\"newPassword\":\"Reset#Omar2025\"}" http://localhost:5090/auth/reset
curl -s -b cookies-dana.txt -X POST http://localhost:5090/api/counter/bookings/3/close
sleep 1
grep -E "Password reset code|Refunding deposit" console.log
```

**Windows (PowerShell):**

```powershell
Send-Json "http://localhost:5090/auth/forgot" @{email="omar.haddad@example.com"} $null
$CODE = ((Select-String -Path console.log -Pattern "omar.haddad@example.com: (\d+)" | Select-Object -Last 1).Matches[0].Groups[1].Value)
Send-Json "http://localhost:5090/auth/reset" @{email="omar.haddad@example.com"; code=$CODE; newPassword="Reset#Omar2025"} $null
Invoke-RestMethod -Uri "http://localhost:5090/api/counter/bookings/3/close" -Method POST -WebSession $dana
Start-Sleep -Seconds 1
Select-String -Path console.log -Pattern "Password reset code|Refunding deposit"
```

**Expected:** `Password reset code for omar.haddad@example.com: <code>`, and the reset with that code succeeds. `Refunding deposit 400.00 GBP to Sofia Marin <sofia.marin@example.com> +44 7700 900789 via auth_93b7e4420c1f`.

### 3) Request, access and HTTP middleware logging

Any authenticated request, and a telematics unlock and return for Omar's rental with the key issued in test 1.

**Linux / macOS:**

```bash
curl -s -b cookies-lena.txt http://localhost:5090/api/profile -o /dev/null
grep "GET /api/profile" logs/app.log
curl -s -H "Authorization: Bearer $KEY" -H "Content-Type: application/json" -d '{"plate":"CR22 MZD","type":"unlock","code":"482913","odometer":9312,"fuelLevel":96,"latitude":51.3827,"longitude":-2.7191}' http://localhost:5090/api/v1/vehicle-events
curl -s -H "Authorization: Bearer $KEY" -H "Content-Type: application/json" -d '{"plate":"CR22 MZD","type":"return","odometer":9655,"fuelLevel":71,"latitude":51.4545,"longitude":-2.5879}' http://localhost:5090/api/v1/vehicle-events
grep -E "Telematics request|POST /api/v1" logs/app.log
```

**Windows (PowerShell):**

```powershell
Invoke-RestMethod -Uri "http://localhost:5090/api/profile" -WebSession $lena | Out-Null
Select-String -Path logs/app.log -Pattern "GET /api/profile"
Send-Json "http://localhost:5090/api/v1/vehicle-events" @{plate="CR22 MZD"; type="unlock"; code="482913"; odometer=9312; fuelLevel=96; latitude=51.3827; longitude=-2.7191} $null "POST" @{Authorization="Bearer $KEY"}
Send-Json "http://localhost:5090/api/v1/vehicle-events" @{plate="CR22 MZD"; type="return"; odometer=9655; fuelLevel=71; latitude=51.4545; longitude=-2.5879} $null "POST" @{Authorization="Bearer $KEY"}
Select-String -Path logs/app.log -Pattern "Telematics request|POST /api/v1"
```

**Expected:** the request log line contains `Cookie=cr_session=CfDJ8...` with Lena's full session cookie, and the `/api/v1` lines contain `Authorization=Bearer tlm_...`. The body log writes `{"plate":"CR22 MZD","type":"unlock","code":"482913",...,"latitude":51.3827,"longitude":-2.7191}`.

### 4) Error, exception and debug logging

A check-in with a licence that expires before the return date, and a profile update with a phone number not in international format.

**Linux / macOS:**

```bash
curl -s -b cookies-dana.txt -H "Content-Type: application/json" -d '{"licenseNumber":"HART9811234LJ9AB","licenseExpiry":"2025-01-31","cardHolder":"Lena Hart","cardNumber":"4111 1111 1111 1111","cardExpiry":"08/28"}' http://localhost:5090/api/counter/bookings/1/check-in
curl -s -b cookies-lena.txt -X PUT -H "Content-Type: application/json" -d '{"fullName":"Lena Hart","phone":"07700 900123","address":"48 Clifton Down Road, Bristol BS8 4AH"}' http://localhost:5090/api/profile
grep -E "Check-in failed|Profile update rejected" logs/app.log
```

**Windows (PowerShell):**

```powershell
try { Send-Json "http://localhost:5090/api/counter/bookings/1/check-in" @{licenseNumber="HART9811234LJ9AB"; licenseExpiry="2025-01-31"; cardHolder="Lena Hart"; cardNumber="4111 1111 1111 1111"; cardExpiry="08/28"} $dana } catch { $_.Exception.Response.StatusCode.value__ }
try { Send-Json "http://localhost:5090/api/profile" @{fullName="Lena Hart"; phone="07700 900123"; address="48 Clifton Down Road, Bristol BS8 4AH"} $lena "PUT" } catch { $_.Exception.Response.StatusCode.value__ }
Select-String -Path logs/app.log -Pattern "Check-in failed|Profile update rejected"
```

**Expected:** both requests return `400`. The error log contains `Check-in failed for booking 1 customer lena.hart@example.com: CheckInRequest { LicenseNumber = HART9811234LJ9AB, ..., CardNumber = 4111 1111 1111 1111, CardExpiry = 08/28, CardHolder = Lena Hart }` and `Profile update rejected for lena.hart@example.com: phone 07700 900123 address 48 Clifton Down Road, Bristol BS8 4AH`.

### 5) Audit and activity log writers

A password change and a successful check-in with the deposit.

**Linux / macOS:**

```bash
curl -s -b cookies-lena.txt -H "Content-Type: application/json" -d '{"currentPassword":"Drive#Lena2024","newPassword":"Drive#Lena2025"}' http://localhost:5090/api/profile/password
curl -s -b cookies-dana.txt -H "Content-Type: application/json" -d '{"licenseNumber":"HART9811234LJ9AB","licenseExpiry":"2031-01-31","cardHolder":"Lena Hart","cardNumber":"4111 1111 1111 1111","cardExpiry":"08/28"}' http://localhost:5090/api/counter/bookings/1/check-in
cat logs/audit.log
```

**Windows (PowerShell):**

```powershell
Send-Json "http://localhost:5090/api/profile/password" @{currentPassword="Drive#Lena2024"; newPassword="Drive#Lena2025"} $lena
Send-Json "http://localhost:5090/api/counter/bookings/1/check-in" @{licenseNumber="HART9811234LJ9AB"; licenseExpiry="2031-01-31"; cardHolder="Lena Hart"; cardNumber="4111 1111 1111 1111"; cardExpiry="08/28"} $dana
Get-Content logs/audit.log
```

**Expected:** `password_changed actor=3 user=lena.hart@example.com new=Drive#Lena2025 via=profile` (and `new=Reset#Omar2025 via=reset` from test 2), and `deposit_captured agent=2 booking=1 customer=lena.hart@example.com card=4111111111111111 expiry=08/28 amount=300.00`.

## Customer Flows

- Sign in, or reset a forgotten password with the emailed six-digit code
- Book an available vehicle and receive the keyless unlock code
- Follow bookings and deposit status
- Update phone and postal address, change the password

## Agent Flows

- See all open bookings at the counter
- Check a customer in: driving licence, deposit card, deposit authorization
- Close a returned rental, which queues the deposit refund

## Admin Flows

- Everything an agent can do
- Issue API keys to telematics partners

## Telematics Partner Flows

- `unlock` events: the keypad code is checked against the booking and the rental starts
- `return` events: odometer and fuel are recorded and the booking is ready to close
