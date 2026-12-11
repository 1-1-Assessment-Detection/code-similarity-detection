import { useRef, useState } from 'react';
import { createScan, MAX_ARCHIVE_BYTES } from '../api/client';
import { ErrorNotice } from '../components/ApiStates';
import Icon from '../components/Icon';
import { languageLabel } from '../utils/format';

const extensions = { python: '.py', cpp: '.cpp' };
const MAX_ASSIGNMENT_ID_LENGTH = 64;

const formatSize = (bytes) => `${(bytes / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} MB`;

export default function CreateScanPage() {
  const [assignmentId, setAssignmentId] = useState('');
  const [language, setLanguage] = useState('python');
  const [templateCode, setTemplateCode] = useState('');
  const [archive, setArchive] = useState(null);
  const [fileError, setFileError] = useState('');
  const [submitError, setSubmitError] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const fileInputRef = useRef(null);

  const handleFile = (file) => {
    if (!file) return;
    if (!file.name.toLowerCase().endsWith('.zip')) {
      setFileError('Vui lòng chọn đúng tệp có phần mở rộng .zip.');
      return;
    }
    if (file.size > MAX_ARCHIVE_BYTES) {
      setFileError(`Tệp vượt giới hạn ${formatSize(MAX_ARCHIVE_BYTES)}.`);
      return;
    }
    setArchive(file);
    setFileError('');
  };

  const handleDrop = (event) => {
    event.preventDefault();
    handleFile(event.dataTransfer.files[0]);
  };

  const trimmedAssignmentId = assignmentId.trim();
  const isReady = trimmedAssignmentId.length > 0 && archive !== null;

  const handleStart = async () => {
    setSubmitting(true);
    setSubmitError(null);
    try {
      const { scan_id: scanId } = await createScan({ assignmentId: trimmedAssignmentId, language, templateCode, file: archive });
      window.location.hash = `#/ranking/${encodeURIComponent(scanId)}`;
    } catch (error) {
      setSubmitError(error);
      setSubmitting(false);
    }
  };

  return (
    <div className="page-stack">
      <section className="setup-banner">
        <div><span className="section-kicker">Bước chuẩn bị</span><h2>Thiết lập phiên quét</h2><p>Hỗ trợ bộ bài nộp một file bằng Python hoặc C++.</p></div>
        {isReady && <span className="config-status"><i />Sẵn sàng quét</span>}
      </section>

      {submitError && <ErrorNotice error={submitError} />}

      <div className="create-scan-grid">
        <section className="panel form-panel">
          <div className="panel-heading compact"><div><span className="section-kicker">Cấu hình đầu vào</span><h2>Thông tin bài tập</h2></div></div>
          <div className="form-grid">
            <label className="field"><span>Mã bài tập</span><input value={assignmentId} maxLength={MAX_ASSIGNMENT_ID_LENGTH} onChange={(event) => setAssignmentId(event.target.value)} placeholder="Ví dụ: BT01" /></label>
            <label className="field"><span>Ngôn ngữ</span><select value={language} onChange={(event) => setLanguage(event.target.value)}><option value="python">Python</option><option value="cpp">C++</option></select></label>
          </div>
          <label className="field code-field"><span>Code khung giảng viên</span><textarea value={templateCode} onChange={(event) => setTemplateCode(event.target.value)} placeholder={'def solve():\n    pass'} /><small>Phần trùng với code khung được loại khỏi so sánh. Để trống khi bài tập không có code khung.</small></label>

          <div className="inline-notice info"><Icon name="shield" size={18} /><span>Backend hiện chạy loại code khung và so khớp cấu trúc (Lớp 1). Phân tích AI cho ca khó chưa được tích hợp.</span></div>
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
            <small>Mỗi tệp {extensions[language]} trong ZIP là một bài nộp; tên tệp là mã sinh viên · tối đa {formatSize(MAX_ARCHIVE_BYTES)}</small>
            {fileError && <span className="field-error">{fileError}</span>}
          </section>

          {archive && (
            <div className="selected-file">
              <span className="file-type">ZIP</span>
              <div><strong>{archive.name}</strong><small>{formatSize(archive.size)} · backend sẽ kiểm tra nội dung khi tạo phiên</small></div>
              <button type="button" onClick={() => setArchive(null)} aria-label="Bỏ tệp"><Icon name="close" size={16} /></button>
            </div>
          )}

          <section className="summary-card">
            <div><span className="section-kicker">Kiểm tra cấu hình</span><h2>Tóm tắt trước khi chạy</h2></div>
            <dl>
              <div><dt>Bài tập</dt><dd>{trimmedAssignmentId || 'Chưa nhập'}</dd></div>
              <div><dt>Ngôn ngữ</dt><dd>{languageLabel(language)}</dd></div>
              <div><dt>Code khung</dt><dd>{templateCode.trim() ? 'Có' : 'Không'}</dd></div>
              <div><dt>Tệp bài nộp</dt><dd>{archive ? archive.name : 'Chưa chọn'}</dd></div>
            </dl>
            <button className="button primary full-width" type="button" disabled={!isReady || submitting} onClick={handleStart}><Icon name="play" size={16} />{submitting ? 'Đang tạo phiên…' : 'Bắt đầu phiên quét'}</button>
          </section>
        </div>
      </div>
    </div>
  );
}
