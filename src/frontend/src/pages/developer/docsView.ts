// Chuyển tài liệu OpenAPI (chỉ có /scans) của backend sang dữ liệu cho trang Tài liệu API (không phụ thuộc React).
export interface Schema {
  $ref?: string
  type?: string | string[]
  description?: string
  required?: string[]
  properties?: Record<string, Schema>
  items?: Schema
  oneOf?: Schema[]
}
type Content = Record<string, { schema?: Schema; example?: unknown }>
interface Operation {
  summary?: string
  description?: string
  requestBody?: { content: Content }
  responses: Record<string, { description?: string; content?: Content }>
}
export interface OpenApiDoc {
  paths: Record<string, Record<string, Operation>>
  components?: { schemas?: Record<string, Schema> }
}

export interface Field { name: string; required: boolean; meaning: string }
export interface Endpoint {
  method: string
  path: string
  title: string
  description: string
  requestFields: Field[]
  requestExample: string
  success: { code: string; fields: Field[]; example: string }
}

const json = (content?: Content) => content?.['application/json']

// Trải phẳng trường lồng nhau: submissions[].student_id
export function fieldsOf(doc: OpenApiDoc, schema?: Schema, prefix = ''): Field[] {
  const target = schema?.$ref ? doc.components?.schemas?.[schema.$ref.split('/').pop()!] : schema
  return Object.entries(target?.properties ?? {}).flatMap(([key, prop]) => {
    const nullable = !!prop.oneOf || [prop.type].flat().includes('null')
    const actual = prop.oneOf?.find((s) => s.type !== 'null') ?? prop
    const meaning = prop.description ?? actual.description
    if (!meaning) return []
    const name = prefix + key + (actual.items ? '[]' : '')
    // Trường cho phép null thì không bắt buộc gửi
    const required = !nullable && !!target?.required?.includes(key)
    return [{ name, required, meaning }, ...fieldsOf(doc, actual.items ?? actual, name + '.')]
  })
}

export function endpointsOf(doc: OpenApiDoc): Endpoint[] {
  return Object.entries(doc.paths).flatMap(([path, operations]) =>
    Object.entries(operations).map(([method, op]) => {
      const body = json(op.requestBody?.content)
      const code = Object.keys(op.responses).find((c) => c.startsWith('2')) ?? ''
      const ok = json(op.responses[code]?.content)
      // POST và GET dùng chung kiểu phản hồi: chỉ liệt kê trường có trong ví dụ của từng endpoint
      const example = (ok?.example ?? {}) as object
      return {
        method: method.toUpperCase(), path,
        title: op.summary ?? path,
        description: op.description ?? '',
        requestFields: fieldsOf(doc, body?.schema),
        requestExample: curlOf(method.toUpperCase(), path, body?.example),
        success: { code, fields: fieldsOf(doc, ok?.schema).filter((f) => f.name.split(/[.[]/)[0] in example), example: JSON.stringify(ok?.example, null, 2) ?? '' },
      }
    }))
}

// Mã lỗi gộp từ mọi endpoint, mỗi mã một dòng
export function errorsOf(doc: OpenApiDoc): [string, string][] {
  const errors = new Map<string, string>()
  for (const operations of Object.values(doc.paths))
    for (const op of Object.values(operations))
      for (const [code, res] of Object.entries(op.responses))
        if (Number(code) >= 400 && !errors.has(code)) errors.set(code, res.description ?? '')
  return [...errors].sort(([a], [b]) => Number(a) - Number(b))
}

function curlOf(method: string, path: string, body: unknown) {
  const lines = [
    `curl -X ${method} https://api.example.com${path.replace(/\{\w+\}/g, 'scan_2026_001')}`,
    '-H "X-API-Key: $CSD_API_KEY"',
  ]
  if (body !== undefined) lines.push('-H "Content-Type: application/json"', `-d '${JSON.stringify(body, null, 2)}'`)
  return lines.join(' \\\n  ')
}
