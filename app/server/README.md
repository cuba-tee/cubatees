# cuba-tee-backend

Run database migrations:

- `dotnet ef migrations add Init`
- `dotnet ef database update`

Launch postgres:

`docker run --name cuba-tee-db -e POSTGRES_PASSWORD=password -p 5432:5432 -d postgres`

Launch pg-admin:

`docker run -p 8080:80 -e PGADMIN_DEFAULT_EMAIL=admin@admin.com -e PGADMIN_DEFAULT_PASSWORD=admin --name pgadmin -d dpage/pgadmin4 `