# User Management App

A user account management web application built with ASP.NET Core Razor Pages. It supports account registration and sign-in, email confirmation, and password recovery through email.

## Technology

- ASP.NET Core Razor Pages
- Entity Framework Core with PostgreSQL
- Resend for HTTPS email delivery
- Bootstrap 5

## Configuration

Set these environment variables in your hosting environment. In ASP.NET Core configuration, double underscores map to nested settings.

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `Resend__ApiKey` | Resend API key |
| `Resend__FromEmail` | Sender email address (defaults to `onboarding@resend.dev`) |

Database migrations are applied automatically when the application starts, so the database must be reachable with the configured connection string.

## Run with Docker

Build the image from the project root:

```sh
docker build -t user-management-app .
```

Run it with the required settings supplied by your deployment platform:

```sh
docker run --rm -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Host=your-db-host;Port=5432;Database=your-db;Username=your-user;Password=your-password" \
  -e Resend__ApiKey="your-resend-api-key" \
  -e Resend__FromEmail="onboarding@resend.dev" \
  user-management-app
```

The container listens on port `8080`. When running behind a reverse proxy, configure it to send the `X-Forwarded-For` and `X-Forwarded-Proto` headers.
