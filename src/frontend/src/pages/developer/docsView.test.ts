import assert from 'node:assert/strict'
import { test } from 'node:test'
import { endpointsOf, errorsOf, type OpenApiDoc } from './docsView.ts'

const doc: OpenApiDoc = {
  paths: {
    '/scans': {
      post: {
        summary: 'Tạo',
        requestBody: { content: { 'application/json': { schema: { $ref: '#/components/schemas/Req' }, example: { language: 'cpp' } } } },
        responses: { 202: { content: { 'application/json': { schema: { $ref: '#/components/schemas/Res' }, example: { status: 'processing' } } } }, 401: { description: 'Sai khóa' }, 400: { description: 'Sai dữ liệu' } },
      },
    },
    '/scans/{scanId}': { get: { responses: { 200: {}, 401: { description: 'Sai khóa' }, 404: { description: 'Không thấy' } } } },
  },
  components: {
    schemas: {
      Req: {
        required: ['language', 'template_code', 'items'],
        properties: {
          language: { type: 'string', description: 'Ngôn ngữ' },
          template_code: { type: ['null', 'string'], description: 'Khung' },
          items: { type: 'array', description: 'Bài nộp', items: { $ref: '#/components/schemas/Item' } },
          usage: { oneOf: [{ type: 'null' }, { description: 'Mức dùng', $ref: '#/components/schemas/Usage' }] },
        },
      },
      Item: { required: ['id'], properties: { id: { type: 'string', description: 'Mã' } } },
      Res: { properties: { status: { description: 'Trạng thái' }, results: { description: 'Kết quả', items: { $ref: '#/components/schemas/Item' } } } },
      Usage: { properties: { count: { type: 'integer' } } },
    },
  },
}

test('trải phẳng trường lồng nhau, trường cho phép null là không bắt buộc', () => {
  assert.deepEqual(endpointsOf(doc)[0].requestFields, [
    { name: 'language', required: true, meaning: 'Ngôn ngữ' },
    { name: 'template_code', required: false, meaning: 'Khung' },
    { name: 'items[]', required: true, meaning: 'Bài nộp' },
    { name: 'items[].id', required: true, meaning: 'Mã' },
    { name: 'usage', required: false, meaning: 'Mức dùng' },
  ])
})

test('ví dụ curl có body khi POST và điền mã lượt quét khi GET', () => {
  const [post, get] = endpointsOf(doc)
  assert.match(post.requestExample, /-d '\{\n {2}"language": "cpp"\n\}'$/)
  assert.equal(post.success.code, '202')
  assert.deepEqual(post.success.fields.map((f) => f.name), ['status'])
  assert.equal(get.requestExample, 'curl -X GET https://api.example.com/scans/scan_2026_001 \\\n  -H "X-API-Key: $CSD_API_KEY"')
})

test('mã lỗi gộp không trùng và tăng dần', () => {
  assert.deepEqual(errorsOf(doc).map(([code]) => code), ['400', '401', '404'])
})
