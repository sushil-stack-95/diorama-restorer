# Single-container deployment image for Diorama Restorer Web + API + Admin
# Build from repository root:  docker build -f backend/Dockerfile -t diorama-restorer .
# Run:                         docker run -p 4000:4000 --env-file backend/.env diorama-restorer

FROM node:24-alpine
WORKDIR /app

COPY shared ./shared
COPY prototype ./prototype
COPY backend ./backend

ENV NODE_ENV=production
ENV PORT=4000
EXPOSE 4000

CMD ["node", "backend/src/server.ts"]
