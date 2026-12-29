const normalize = (text: string) =>
  text.normalize('NFD').replace(/\p{Diacritic}/gu, '').replace(/đ/gi, 'd').toLowerCase()

/** Tìm không phân biệt hoa thường và dấu. */
export const matches = (text: string, query: string) =>
  normalize(text).includes(normalize(query.trim()))
