# User Management App

A user account management web application built with ASP.NET Core Razor Pages. It supports account registration and sign-in, email confirmation, and password recovery through email.

## Technology

- ASP.NET Core Razor Pages
- Entity Framework Core with PostgreSQL
- MailKit for SMTP email delivery
- Bootstrap 5

## Configuration

Set these environment variables in your hosting environment. In ASP.NET Core configuration, double underscores map to nested settings.

| Variable | Description |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `Smtp__Host` | SMTP server hostname |
| `Smtp__Port` | SMTP server port |
| `Smtp__Username` | SMTP authentication username |
| `Smtp__Password` | SMTP authentication password |
| `Smtp__FromEmail` | Sender email address |
| `Smtp__FromName` | Sender display name |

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
  -e Smtp__Host="your-smtp-host" \
  -e Smtp__Port="587" \
  -e Smtp__Username="your-smtp-user" \
  -e Smtp__Password="your-smtp-password" \
  -e Smtp__FromEmail="noreply@example.com" \
  -e Smtp__FromName="User Management App" \
  user-management-app
```

The container listens on port `8080`. When running behind a reverse proxy, configure it to send the `X-Forwarded-For` and `X-Forwarded-Proto` headers.
