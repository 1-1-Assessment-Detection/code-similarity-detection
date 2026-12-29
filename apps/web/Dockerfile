FROM node:22-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
# Địa chỉ trang nhà phát triển, gắn vào trang lúc build (Railway tự truyền biến cùng tên của service)
ARG DEVELOPER_URL
ENV DEVELOPER_URL=$DEVELOPER_URL
RUN npm run build

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
# nginx tự thay biến môi trường (PORT, BACKEND_URL, CSD_API_KEY) vào file mẫu này khi khởi động
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
