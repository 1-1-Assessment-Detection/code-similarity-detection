/** Nội dung trang Tài liệu API, chép nguyên từ design (frame 5.8). */

export type Field = { name: string; required?: boolean; description: string }

export const sections = [
  { id: 'xac-thuc', label: 'Xác thực' },
  { id: 'tao-luot-quet', label: 'Tạo lượt quét' },
  { id: 'lay-ket-qua', label: 'Lấy kết quả' },
  { id: 'ma-loi', label: 'Mã lỗi' },
] as const

export type SectionId = (typeof sections)[number]['id']

export const authHeader = 'X-API-Key: $CSD_API_KEY'

export const requestFields: Field[] = [
  { name: 'assignment_id', required: true, description: 'Mã bài tập' },
  { name: 'language', required: true, description: 'python hoặc cpp' },
  {
    name: 'template_code',
    required: false,
    description: 'Phần khung dùng chung, được loại khỏi kết quả so sánh',
  },
  {
    name: 'submissions[]',
    required: true,
    description: 'Danh sách bài nộp, không được rỗng. Cần ít nhất 2 bài để có cặp so sánh',
  },
  {
    name: 'submissions[].submission_id',
    required: true,
    description: 'Mã bài nộp, không trùng trong cùng một yêu cầu',
  },
  { name: 'submissions[].student_id', required: true, description: 'Mã sinh viên' },
  { name: 'submissions[].source_code', required: true, description: 'Mã nguồn của bài nộp' },
]

export const responseFields: Field[] = [
  { name: 'scan_id', description: 'Mã lượt quét' },
  { name: 'status', description: 'processing, done hoặc failed' },
  { name: 'results[]', description: 'Kết quả từng bài nộp, chỉ có khi status là done' },
  { name: 'results[].submission_id', description: 'Mã bài nộp' },
  { name: 'results[].student_id', description: 'Mã sinh viên' },
  { name: 'results[].max_similarity', description: 'Độ giống cao nhất với một bài khác (0-100)' },
  {
    name: 'results[].matched_with_submission_id',
    description: 'Bài giống nhất, null nếu không trùng bài nào',
  },
  { name: 'results[].matched_lines[]', description: 'Các khoảng dòng trùng trong bài này' },
  { name: 'results[].matched_lines[].from_line', description: 'Dòng bắt đầu' },
  { name: 'results[].matched_lines[].to_line', description: 'Dòng kết thúc' },
  { name: 'results[].ai_explanation', description: 'Giải thích của AI về phần trùng' },
  { name: 'results[].risk_level', description: 'low, medium hoặc high' },
  { name: 'results[].report_url', description: 'Đường dẫn báo cáo' },
  { name: 'ai_usage', description: 'Mức dùng AI của lượt quét, có thể không có' },
  { name: 'ai_usage.request_count', description: 'Số lần gọi AI' },
  { name: 'ai_usage.prompt_tokens', description: 'Token gửi lên AI' },
  { name: 'ai_usage.completion_tokens', description: 'Token AI trả về' },
  { name: 'ai_usage.duration_ms', description: 'Tổng thời gian gọi AI (mili giây)' },
  { name: 'ai_usage.total_tokens', description: 'Tổng token: gửi lên cộng trả về' },
]

export const createRequest = String.raw`curl -X POST https://api.example.com/api/v1/similarity/scans \
  -H "X-API-Key: $CSD_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{
    "assignment_id": "BT01",
    "language": "python",
    "template_code": "import sys\n",
    "submissions": [
      {
        "submission_id": "sub_001",
        "student_id": "SV01",
        "source_code": "import sys\n\ndef square(n):\n  ..."
      },
      {
        "submission_id": "sub_014",
        "student_id": "SV14",
        "source_code": "import sys\n\ndef square(value):\n  ..."
      }
    ]
  }'`

export const createResponse = `{
  "scan_id": "scan_2026_001",
  "status": "processing"
}`

export const resultRequest = String.raw`curl -X GET https://api.example.com/api/v1/similarity/scans/scan_2026_001 \
  -H "X-API-Key: $CSD_API_KEY"`

export const resultResponse = `{
  "scan_id": "scan_2026_001",
  "status": "done",
  "results": [
    {
      "submission_id": "sub_001",
      "student_id": "SV01",
      "max_similarity": 86.5,
      "matched_with_submission_id": "sub_014",
      "matched_lines": [
        { "from_line": 3, "to_line": 4 }
      ],
      "ai_explanation": "Hai hàm cùng tính bình phương, khác tên tham số.",
      "risk_level": "high",
      "report_url": "https://example.com/reports/scan_2026_001/sub_001"
    }
  ],
  "ai_usage": {
    "request_count": 3,
    "prompt_tokens": 4200,
    "completion_tokens": 350,
    "duration_ms": 5800,
    "total_tokens": 4550
  }
}`

export const errors = [
  { code: '400', meaning: 'Dữ liệu sai hoặc trùng mã bài. Sửa theo nội dung message' },
  { code: '401', meaning: 'Thiếu hoặc sai khóa API' },
  { code: '404', meaning: 'Không tìm thấy lượt quét' },
  { code: '413', meaning: 'Yêu cầu vượt quá 20 MB' },
  { code: '415', meaning: 'Sai kiểu nội dung, cần application/json' },
  { code: '500', meaning: 'Lỗi phía máy chủ. Ghi lại thời điểm và scan_id trước khi gửi lại' },
]
