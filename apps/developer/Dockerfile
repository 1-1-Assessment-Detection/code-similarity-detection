FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
# Địa chỉ trang quét bài, gắn vào trang lúc build (Railway tự truyền biến cùng tên của service)
ARG VITE_WEB_URL
ENV VITE_WEB_URL=$VITE_WEB_URL
RUN npm run build

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
# nginx tự thay biến môi trường (PORT, BACKEND_URL) vào file mẫu này khi khởi động
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
