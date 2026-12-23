// Chép tài liệu API vào web: npm run docs:sync [địa chỉ backend]
// - Swagger của backend (chỉ bật ở Development) -> src/docs-data/openapi.json,
//   chỉ giữ các đường dẫn /api/v1/similarity/scans* và schema chúng dùng.
// - docs/api/examples/*.json -> src/docs-data/examples/
import { copyFile, mkdir, readdir, writeFile } from 'node:fs/promises'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const out = join(root, 'src', 'docs-data')
const backend = (process.argv[2] ?? 'http://localhost:5164').replace(/\/$/, '')

let openapi
try {
  const res = await fetch(`${backend}/openapi/v1.json`)
  if (!res.ok) throw new Error(`mã ${res.status}`)
  openapi = await res.json()
} catch (e) {
  console.error(`Không tải được Swagger từ ${backend}/openapi/v1.json (${e.message}).`)
  console.error('Hãy chạy backend ở chế độ Development (dotnet run) rồi thử lại. File cũ được giữ nguyên.')
  process.exit(1)
}

const paths = Object.fromEntries(Object.entries(openapi.paths).filter(([p]) => p.startsWith('/api/v1/similarity/scans')))

// Giữ các schema được tham chiếu (kể cả lồng nhau)
const schemas = {}
const visit = node => {
  if (!node || typeof node !== 'object') return
  if (typeof node.$ref === 'string') {
    const name = node.$ref.split('/').pop()
    if (!schemas[name]) { schemas[name] = openapi.components.schemas[name]; visit(schemas[name]) }
  }
  Object.values(node).forEach(visit)
}
visit(paths)

await mkdir(join(out, 'examples'), { recursive: true })
await writeFile(join(out, 'openapi.json'),
  JSON.stringify({ openapi: openapi.openapi, info: openapi.info, paths, components: { schemas } }, null, 2) + '\n')

const examples = join(root, '..', '..', 'docs', 'api', 'examples')
const files = (await readdir(examples)).filter(f => f.endsWith('.json'))
for (const f of files) await copyFile(join(examples, f), join(out, 'examples', f))

console.log(`Đã chép ${Object.keys(paths).length} đường dẫn, ${Object.keys(schemas).length} schema, ${files.length} file ví dụ vào src/docs-data/.`)
