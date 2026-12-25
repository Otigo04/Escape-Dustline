# Compiles and tests the modules, then puts them into a fixed Nakama version. A failing unit test fails the build.
FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY tsconfig.json ./
COPY src ./src
COPY test/unit.test.mjs test/save.test.mjs ./test/
RUN npm test

FROM heroiclabs/nakama:3.43.1
COPY --from=build /app/build/index.js /nakama/data/modules/index.js
