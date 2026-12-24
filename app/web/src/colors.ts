// Gán màu cho các nhóm đang hiện trên biểu đồ.
// order: thứ tự cố định của mọi khóa (cũ trước, kể cả khóa đã thu hồi), nên màu đi theo khóa,
// không đổi khi lọc bớt khóa hay tạo khóa mới. Vị trí vượt bảng màu lấy màu còn trống.
export function assignColors(shown: string[], order: string[], palette: string[]): Record<string, string> {
  const colors: Record<string, string> = {}
  const used = new Set<string>()
  for (const id of shown) {
    const i = order.indexOf(id)
    if (i >= 0 && i < palette.length) { colors[id] = palette[i]; used.add(palette[i]) }
  }
  const free = palette.filter(c => !used.has(c))
  for (const id of shown) if (!colors[id]) colors[id] = free.shift() ?? palette[palette.length - 1]
  return colors
}
