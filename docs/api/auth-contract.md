# Auth API - how it works now

Base URL when running locally with Docker: `http://localhost:8080/api/auth`

## Register - `POST /api/auth/register`

```json
{
  "email": "you@example.com",
  "password": "Passw0rd!",
  "confirmPassword": "Passw0rd!",
  "firstName": "Dipesh",
  "lastName": "Sedhai",
  "phoneNumber": "optional, can leave this out"
}
```

- `201 Created` -> `{ "userId": "...", "email": "...", "firstName": "...", "lastName": "..." }`
- `400` -> something is wrong with the input. The response tells you which field.
- `409` -> that email is already registered

Password rules: at least 8 characters, with an uppercase letter, a lowercase letter
and a number. `confirmPassword` must match.

## Login - `POST /api/auth/login`

```json
{ "email": "you@example.com", "password": "Passw0rd!" }
```

- `200 OK` -> `{ "accessToken", "accessTokenExpiresAtUtc", "refreshToken", "refreshTokenExpiresAtUtc" }`
- `401` -> wrong email or password. It never says which one, on purpose.

The access token lasts 15 minutes and the refresh token lasts 7 days.

**Account lockout:** after **5** wrong passwords in a row, the account is locked for
**5 minutes**. While it's locked, even the right password gets the same `401` and the
same "Email or password is incorrect." message, so the app can't tell a lockout apart
from a wrong password (on purpose). A successful login resets the count. Both numbers
come from config (`Identity:Lockout:MaxFailedAccessAttempts` and
`Identity:Lockout:LockoutMinutes`).

## Logout - `POST /api/auth/logout` (new)

```json
{ "refreshToken": "the one you're holding now" }
```

- `200 OK` -> `{ "message": "You have been logged out." }`

This cancels that one refresh token, so it can't be used to refresh again. No access
token is needed, so you can still log out after the access token has expired. It always
returns `200`, even for an unknown or already-cancelled token, because either way the
user is logged out. The access token itself keeps working until it expires (at most
15 minutes), so delete both tokens from the device as well.

## Refresh - `POST /api/auth/refresh`

```json
{ "refreshToken": "the one you got from login" }
```

- `200 OK` -> same shape as login, with a brand new pair of tokens
- `401` -> the refresh token is wrong, expired, or already used

Each refresh token works **once**. When you refresh, save the *new* refresh token
and throw the old one away, because the old one stops working straight away.

## Forgot password - `POST /api/auth/forgot-password` (new)

```json
{ "email": "you@example.com" }
```

The user gets an email with a **6-digit code**. Every outcome has its own status and message,
and the error body has an `errorCode` you can switch on (the `detail` text is safe to show as is):

| What happened | Status | `errorCode` | Message the user sees |
|---|---|---|---|
| Code emailed | `200` | - | "A reset code has been sent to you@example.com. It expires in 10 minutes." |
| No account with that email | `404` | `account_not_found` | "No account exists with this email address." |
| Asked again too soon | `429` | `too_many_requests` | "A code was sent a moment ago. You can ask for another one in 42 seconds." (also `retryAfterSeconds` in the body and a `Retry-After` header) |
| Mail server problem | `503` | `email_send_failed` | "We couldn't send the email right now. Please try again in a few minutes." |
| Email isn't a valid email | `400` | - | field error from validation |

Rules for the code: it works **once**, expires after **10 minutes**, and can only be
requested once per **60 seconds** (the app should grey out "resend" for a minute).

If email isn't set up on your machine, nothing is sent and the code is printed in the API
logs instead, so you can still test:

```
docker compose logs api | findstr "EMAIL"
```

## Reset password - `POST /api/auth/reset-password` (new)

```json
{
  "email": "you@example.com",
  "code": "123456",
  "newPassword": "NewPassw0rd!",
  "confirmNewPassword": "NewPassw0rd!"
}
```

| What happened | Status | `errorCode` | Message the user sees |
|---|---|---|---|
| Password changed | `200` | - | "Your password has been reset. You can log in with the new password." |
| No account with that email | `404` | `account_not_found` | "No account exists with this email address." |
| No code was requested, or it was already used | `400` | `code_not_found` | "There is no active reset code for this email. Request a new one." |
| Code expired | `400` | `code_expired` | "This code has expired. Request a new one." |
| Wrong code | `400` | `code_invalid` | "That code is wrong. You have 3 tries left." (`attemptsLeft` in the body) |
| 5 wrong codes | `429` | `too_many_attempts` | "Too many wrong codes. This code no longer works - request a new one." |
| New password breaks the rules, or code isn't 6 digits | `400` | - | field errors (`errors` object), same rules as register |

Things to know:
- If the new password breaks the rules, the code is **not** used up, so the user can try again with a better password.
- After 5 wrong tries, or once the code is used, the user has to go back and request a new code.
- Resetting the password logs the user out everywhere. Any refresh token from before
  the reset stops working, so the app should send them to the login screen.

## The protected page - `GET /api/index`

Send the access token as a header: `Authorization: Bearer <accessToken>`

- No token, or a bad or expired one -> `401`
- Valid token -> `200` with `{ "userId": ..., "email": ..., "roles": [] }`

## Good to know

- All the lifetimes above (access token, refresh token, reset code) come from config,
  so they can change without touching the code.
- Full field definitions are in
  [`backend/PitayaPro.Api/Contracts/Auth/AuthContracts.cs`](../../backend/PitayaPro.Api/Contracts/Auth/AuthContracts.cs).
  Swagger at `/swagger` is always up to date too. It's only switched on when the API
  runs in the `Development` environment (which is what Docker Compose uses).
- If the database can't be reached, any endpoint returns `503` with
  "The data service is temporarily unavailable. Please try again shortly." Any other
  unexpected error returns `500`. Neither ever includes a stack trace.
- The farms and blocks endpoints are in [`farms-contract.md`](farms-contract.md).
