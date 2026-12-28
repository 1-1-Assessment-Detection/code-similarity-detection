import assert from 'node:assert/strict'
import { test } from 'node:test'
import { endpointsOf, errorsOf, fieldsOf, type OpenApiDoc, linesOfField, tokensOf } from './docsView.ts'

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
    { name: 'language', type: 'string', required: true, meaning: 'Ngôn ngữ' },
    { name: 'template_code', type: 'string | null', required: false, meaning: 'Khung' },
    { name: 'items[]', type: 'array', required: true, meaning: 'Bài nộp' },
    { name: 'items[].id', type: 'string', required: true, meaning: 'Mã' },
    { name: 'usage', type: 'object | null', required: false, meaning: 'Mức dùng' },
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

test('trường có kiểu dữ liệu dễ đọc', () => {
  const fields = fieldsOf(doc, {
    properties: {
      ma: { type: 'string', description: 'x' },
      diem: { type: ['number', 'string'], description: 'x' },       // .NET ghi số kèm string
      dem: { type: ['integer', 'string'], description: 'x' },
      bai: { type: ['null', 'string'], description: 'x' },
      ds: { type: ['null', 'array'], description: 'x', items: { type: 'string' } },
      usage: { oneOf: [{ type: 'null' }, { description: 'x', $ref: '#/components/schemas/Usage' }] },
    },
  })
  assert.deepEqual(fields.map((f) => f.type), ['string', 'number', 'integer', 'string | null', 'array | null', 'object | null'])
})

test('linesOfField: tìm mọi dòng chứa trường, trường mảng thì lấy cả khối', () => {
  const text = JSON.stringify({ scan_id: 's', results: [{ submission_id: 'a', matched_with_submission_id: 'b' }, { submission_id: 'c' }], tags: [] }, null, 2)
  assert.deepEqual(linesOfField(text, 'scan_id'), [1])
  assert.deepEqual(linesOfField(text, 'results[]'), [2, 3, 4, 5, 6, 7, 8, 9, 10])
  assert.deepEqual(linesOfField(text, 'results[].submission_id'), [4, 8])
  assert.deepEqual(linesOfField(text, 'tags[]'), [11])
  assert.deepEqual(linesOfField(text, 'khong_co'), [])
})

test('tokensOf: tách tên trường, chuỗi, số và giữ nguyên nội dung dòng', () => {
  const line = '  "max_similarity": 86.5, "a": "x: \\"1\\"", "b": null'
  const tokens = tokensOf(line)
  assert.equal(tokens.map((t) => t.text).join(''), line)
  assert.deepEqual(tokens.filter((t) => t.kind).map((t) => [t.kind, t.text]), [
    ['key', '"max_similarity"'], ['value', '86.5'], ['key', '"a"'], ['string', '"x: \\"1\\""'], ['key', '"b"'], ['value', 'null'],
  ])
  assert.deepEqual(tokensOf('curl -X GET https://api.example.com/api/v1').filter((t) => t.kind), [])
})
