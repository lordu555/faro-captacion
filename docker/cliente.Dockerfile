FROM node:24-alpine AS construir
WORKDIR /cliente
COPY src/cliente/package.json src/cliente/package-lock.json ./
RUN npm ci
COPY src/cliente ./
RUN npm run build

# La versión de la imagen debe coincidir con la de @playwright/test.
FROM mcr.microsoft.com/playwright:v1.66.1-noble AS pruebas
RUN npx --yes playwright@1.66.1 install msedge
WORKDIR /cliente
COPY src/cliente/package.json src/cliente/package-lock.json ./
RUN npm ci
COPY src/cliente ./
CMD ["sh", "-c", "npm test && npm run test:e2e"]

FROM nginx:alpine AS cliente
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=construir /cliente/dist /usr/share/nginx/html
