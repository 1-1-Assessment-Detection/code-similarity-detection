# Logo Code Similarity (mẫu 15 · Khối S)

Đây là nơi gốc cho mọi logo và biểu tượng của dự án. Cần logo cho web, tài liệu, slide hay thiết kế thì lấy từ đây.
Bản gốc trên Figma: [CSD · Logo 15 · Khối S](https://www.figma.com/design/OgC6hIsezRhUuCDuJ9UCH4/CSD?node-id=167-3773).

## Chọn tệp nào

| Dùng ở đâu | Tệp |
|---|---|
| Web, nền sáng | `svg/logo.svg` (nền trong suốt) |
| Web, nền tối | `svg/logo-coral.svg` (nền đỏ san hô) |
| Tài liệu, slide | `png/logo.png` (512 px) hoặc `png/logo-1024.png` |
| Ảnh nhẹ cho web | `webp/`, `avif/` (256, 512, 1024 px) |
| Biểu tượng tab, điện thoại | `web/` |
| JPG, GIF, ảnh chia sẻ liên kết | `khac/` |

Tên tệp không có số là bản 512 px. Màu logo: `#201E2A`, nền đỏ san hô: `#FF645D`.

## Khi đổi logo

1. Thay tệp trong thư mục này trước.
2. Chép các tệp web đang dùng sang `src/frontend/public/`: `svg/*.svg` vào `brand/`, `web/icons/icon-*` và `web/icons/maskable-*` vào `icons/`, các tệp còn lại trong `web/` để ở ngay `public/`.
   Bản sao này là cần thiết vì khi đóng gói, web chỉ đọc được tệp trong `src/frontend/`.
