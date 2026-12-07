# FMS

## Services & ports

| Service | Address | Notes |
|---|---|---|
| Gateway | http://localhost:5200 | Single entry point for the frontend |
| FMS API | http://localhost:5290 | Should not be called directly by the frontend |
| FMS.Notifications | http://localhost:5295 | Exposes `/health` only |
| RabbitMQ (AMQP) | localhost:5672 | Used by the API and Notifications |
| RabbitMQ Management UI | http://localhost:15672 | User/password from `docker-compose.yml`; requires `docker compose up -d` and Docker Desktop running |
| Frontend (Vite) | http://localhost:5173 | `npm run dev` |

## Run order

RabbitMQ must start first (Notifications fails without it), then the API and Notifications, then the Gateway:

1. RabbitMQ: `docker compose up -d` (from this repo's root)
2. API: `cd FMS` then `dotnet run --launch-profile http`
3. Notifications: `cd FMS.Notifications` then `dotnet run --launch-profile FMS.Notifications`
4. Gateway: `cd FMS.Gateway` then `dotnet run --launch-profile http`
5. Frontend: from the frontend repo, `npm run dev`
