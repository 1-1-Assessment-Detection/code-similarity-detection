import { useRef, useState } from 'react';
import Icon from '../components/Icon';

function ToggleRow({ title, description, checked, onChange, tone = '' }) {
  return (
    <label className={`toggle-row ${tone}`}>
      <span><strong>{title}</strong><small>{description}</small></span>
      <input type="checkbox" checked={checked} onChange={(event) => onChange(event.target.checked)} />
      <i aria-hidden="true" />
    </label>
  );
}

export default function CreateScanPage() {
  const [templateFiltering, setTemplateFiltering] = useState(true);
  const [aiHarness, setAiHarness] = useState(true);
  const [anonymize, setAnonymize] = useState(false);
  const [archive, setArchive] = useState({ name: 'BT01-submissions.zip', size: '1,8 MB', mock: true });
  const [fileError, setFileError] = useState('');
  const [notice, setNotice] = useState('');
  const fileInputRef = useRef(null);

  const handleFile = (file) => {
    if (!file) return;
    if (!file.name.toLowerCase().endsWith('.zip')) {
      setFileError('Vui lòng chọn đúng tệp có phần mở rộng .zip.');
      return;
    }
    setArchive({ name: file.name, size: `${(file.size / 1024 / 1024).toFixed(1)} MB`, mock: false });
    setFileError('');
  };

  const handleDrop = (event) => {
    event.preventDefault();
    handleFile(event.dataTransfer.files[0]);
  };

  const handleStart = () => {
    setNotice('Đã kiểm tra cấu hình giao diện. Cần kết nối POST /api/v1/similarity/scans để tạo tác vụ thật.');
  };

  return (
    <div className="page-stack">
      <section className="setup-banner">
        <div><span className="section-kicker">Bước chuẩn bị</span><h2>Thiết lập phiên quét</h2><p>Hỗ trợ bộ bài nộp một file bằng Python hoặc C++.</p></div>
        <span className="config-status"><i />Cấu hình hợp lệ</span>
      </section>

      {notice && <div className="inline-notice success"><Icon name="check" size={18} /><span>{notice}</span><button type="button" onClick={() => setNotice('')} aria-label="Đóng thông báo"><Icon name="close" size={16} /></button></div>}

      <div className="create-scan-grid">
        <section className="panel form-panel">
          <div className="panel-heading compact"><div><span className="section-kicker">Cấu hình đầu vào</span><h2>Thông tin bài tập</h2></div></div>
          <div className="form-grid">
            <label className="field"><span>Mã bài tập</span><select defaultValue="BT01"><option>BT01 — Thuật toán sắp xếp</option><option>BT02 — Cây nhị phân</option><option>BT04 — Duyệt đồ thị DFS</option></select></label>
            <label className="field"><span>Ngôn ngữ</span><select defaultValue="python"><option value="python">Python</option><option value="cpp">C++</option></select></label>
          </div>
          <label className="field code-field"><span>Code khung giảng viên</span><textarea defaultValue={'def solve():\n    # phần khung sẽ được loại khỏi so sánh\n    pass'} /><small>Để trống khi bài tập không có code khung. Quy tắc bắt buộc vẫn chờ API Contract xác nhận.</small></label>

          <div className="options-heading"><span>Tùy chọn phân tích</span><small>Cấu hình prototype</small></div>
          <div className="toggle-list">
            <ToggleRow title="Loại code khung mẫu" description="Giảm báo nhầm do phần khai báo chung" checked={templateFiltering} onChange={setTemplateFiltering} />
            <ToggleRow title="Phân tích AI cho ca khó" description="Sinh giải thích ngắn bằng tiếng Việt" checked={aiHarness} onChange={setAiHarness} tone="violet" />
            <ToggleRow title="Ẩn danh mã sinh viên khi xuất báo cáo" description="Bảo vệ dữ liệu khi chia sẻ" checked={anonymize} onChange={setAnonymize} />
          </div>
        </section>

        <div className="upload-column">
          <section
            className={`upload-zone ${fileError ? 'has-error' : ''}`}
            onDragOver={(event) => event.preventDefault()}
            onDrop={handleDrop}
          >
            <div className="upload-icon"><Icon name="upload" size={24} /></div>
            <h2>Kéo thả tệp ZIP vào đây</h2>
            <p>hoặc chọn tệp từ máy tính</p>
            <button className="button secondary" type="button" onClick={() => fileInputRef.current?.click()}>Chọn tệp .zip</button>
            <input ref={fileInputRef} hidden type="file" accept=".zip,application/zip" onChange={(event) => handleFile(event.target.files[0])} />
            <small>Mỗi bài nộp là tệp .py hoặc .cpp · giới hạn theo cấu hình backend</small>
            {fileError && <span className="field-error">{fileError}</span>}
          </section>

          {archive && (
            <div className="selected-file">
              <span className="file-type">ZIP</span>
              <div><strong>{archive.name}</strong><small>{archive.mock ? '24 bài · ' : ''}{archive.size}{archive.mock ? ' · hợp lệ minh họa' : ' · chờ backend kiểm tra'}</small></div>
              <button type="button" onClick={() => setArchive(null)} aria-label="Bỏ tệp"><Icon name="close" size={16} /></button>
            </div>
          )}

          <section className="summary-card">
            <div><span className="section-kicker">Kiểm tra cấu hình</span><h2>Tóm tắt trước khi chạy</h2></div>
            <dl>
              <div><dt>Ngôn ngữ</dt><dd>Python</dd></div>
              <div><dt>Số bài hợp lệ</dt><dd>{archive?.mock ? '24 / 24' : 'Chờ kiểm tra'}</dd></div>
              <div><dt>Cặp sẽ sàng lọc</dt><dd>{archive?.mock ? '276' : 'Chờ tính'}</dd></div>
              <div><dt>AI Harness</dt><dd>{aiHarness ? 'Bật cho ca khó' : 'Đã tắt'}</dd></div>
            </dl>
            <button className="button primary full-width" type="button" disabled={!archive} onClick={handleStart}><Icon name="play" size={16} />Bắt đầu phiên quét</button>
          </section>
        </div>
      </div>
    </div>
  );
}
