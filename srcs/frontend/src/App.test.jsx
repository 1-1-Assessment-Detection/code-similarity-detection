import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import App from './App';

describe('CodeLens interface', () => {
  beforeEach(() => {
    window.location.hash = '';
    window.localStorage.clear();
    delete document.documentElement.dataset.theme;
    mockApi({ 'GET /api/v1/web/scans': [200, []] });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('opens on the scan list with a single navigation item', async () => {
    render(<App />);

    expect(screen.getByRole('heading', { level: 1, name: 'Phiên quét' })).toBeInTheDocument();
    const navigation = screen.getByRole('navigation', { name: 'Điều hướng chính' });
    expect(within(navigation).getAllByRole('link')).toHaveLength(1);
    expect(within(navigation).getByRole('link', { name: 'Phiên quét' })).toHaveAttribute('href', '#/scans');
    expect(screen.getByRole('link', { name: /Tạo phiên mới/ })).toHaveAttribute('href', '#/scans/new');
    expect(await screen.findByText('Chưa có phiên quét nào')).toBeInTheDocument();
  });

  it('falls back to the scan list for removed pages', () => {
    window.location.hash = '#/clusters';
    render(<App />);

    expect(screen.getByRole('heading', { level: 1, name: 'Phiên quét' })).toBeInTheDocument();
  });

  it('replaces the scan list with the creation form', () => {
    window.location.hash = '#/scans/new';
    render(<App />);

    expect(screen.getByRole('heading', { level: 1, name: 'Phiên quét' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Thiết lập phiên quét' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Quay lại danh sách/ })).toHaveAttribute('href', '#/scans');
    expect(screen.queryByPlaceholderText('Tìm mã phiên hoặc bài tập')).not.toBeInTheDocument();
  });

  it('keeps the scan menu item active on a scan result', () => {
    window.location.hash = '#/ranking';
    render(<App />);

    const navigation = screen.getByRole('navigation', { name: 'Điều hướng chính' });
    expect(within(navigation).getByRole('link', { name: 'Phiên quét' })).toHaveClass('active');
  });

  it('persists the selected dark theme', async () => {
    render(<App />);

    fireEvent.click(screen.getByRole('button', { name: 'Chuyển sang chế độ tối' }));

    await waitFor(() => expect(document.documentElement).toHaveAttribute('data-theme', 'dark'));
    expect(window.localStorage.getItem('codelens-theme')).toBe('dark');
  });

  it('rejects a non-ZIP upload before any API call', () => {
    window.location.hash = '#/scans/new';
    const { container } = render(<App />);
    const fileInput = container.querySelector('input[type="file"]');
    const invalidFile = new File(['plain text'], 'submissions.txt', { type: 'text/plain' });

    fireEvent.change(fileInput, { target: { files: [invalidFile] } });

    expect(screen.getByText('Vui lòng chọn đúng tệp có phần mở rộng .zip.')).toBeInTheDocument();
  });

  it('creates a scan from the uploaded ZIP and opens its ranking', async () => {
    const fetchMock = mockApi({ 'POST /api/v1/web/scans': [202, { scan_id: 'scan_new', status: 'processing' }] });
    window.location.hash = '#/scans/new';
    const { container } = render(<App />);

    fireEvent.change(screen.getByPlaceholderText('Ví dụ: BT01'), { target: { value: ' BT01 ' } });
    fireEvent.change(screen.getByRole('combobox'), { target: { value: 'cpp' } });
    fireEvent.change(container.querySelector('input[type="file"]'), { target: { files: [new File(['zip'], 'bai-nop.zip')] } });
    fireEvent.click(screen.getByRole('button', { name: /Bắt đầu phiên quét/ }));

    await waitFor(() => expect(window.location.hash).toBe('#/ranking/scan_new'));
    const form = fetchMock.mock.calls[0][1].body;
    expect(form.get('assignment_id')).toBe('BT01');
    expect(form.get('language')).toBe('cpp');
    expect(form.get('template_code')).toBeNull();
    expect(form.get('file').name).toBe('bai-nop.zip');
  });

  it('shows the validation errors returned by the backend', async () => {
    mockApi({ 'POST /api/v1/web/scans': [400, { title: 'Invalid', errors: { file: ['a.txt: only .py files are accepted for this language.'] } }] });
    window.location.hash = '#/scans/new';
    const { container } = render(<App />);

    fireEvent.change(screen.getByPlaceholderText('Ví dụ: BT01'), { target: { value: 'BT01' } });
    fireEvent.change(container.querySelector('input[type="file"]'), { target: { files: [new File(['zip'], 'bai-nop.zip')] } });
    fireEvent.click(screen.getByRole('button', { name: /Bắt đầu phiên quét/ }));

    expect(await screen.findByText('a.txt: only .py files are accepted for this language.')).toBeInTheDocument();
    expect(window.location.hash).toBe('#/scans/new');
  });

  it('lists scans from the backend and filters them by id', async () => {
    mockApi({ 'GET /api/v1/web/scans': [200, [scanSummary({ scan_id: 'scan_a', assignment_id: 'BT01' }), scanSummary({ scan_id: 'scan_b', assignment_id: 'BT02', status: 'failed' })]] });
    window.location.hash = '#/scans';
    render(<App />);

    expect(await screen.findByText('scan_a')).toBeInTheDocument();
    fireEvent.change(screen.getByPlaceholderText('Tìm mã phiên hoặc bài tập'), { target: { value: 'BT02' } });

    expect(screen.getByText('scan_b')).toBeInTheDocument();
    expect(screen.queryByText('scan_a')).not.toBeInTheDocument();
  });

  it('reports a rejected API key', async () => {
    mockApi({ 'GET /api/v1/web/scans': [401, { title: 'Missing or invalid API key.' }] });
    window.location.hash = '#/scans';
    render(<App />);

    expect(await screen.findByRole('alert')).toHaveTextContent('CODE_SIMILARITY_API_KEY');
  });

  it('ranks the pairs of a finished scan and links to the comparison', async () => {
    mockApi({
      'GET /api/v1/web/scans/scan_a': [200, {
        scan: scanSummary({ scan_id: 'scan_a', pair_count: 1, max_similarity: 87.5 }),
        submissions: [{ submission_id: 'sv01.py', student_id: 'sv01', line_count: 3 }, { submission_id: 'sv02.py', student_id: 'sv02', line_count: 4 }],
        pairs: [{ pair_id: 'p1', submission_a_id: 'sv01.py', submission_b_id: 'sv02.py', similarity: 87.5, ai_status: 'skipped', risk_level: null }],
      }],
    });
    window.location.hash = '#/ranking/scan_a';
    render(<App />);

    const table = await screen.findByRole('table');
    expect(within(table).getByText('sv01.py')).toBeInTheDocument();
    expect(within(table).getByText('Chưa đánh giá AI')).toBeInTheDocument();
    expect(within(table).getByRole('link', { name: 'So sánh' })).toHaveAttribute('href', '#/compare/scan_a/p1');
  });

  it('highlights the matched lines of both submissions', async () => {
    mockApi({
      'GET /api/v1/web/scans/scan_a/pairs/p1': [200, {
        pair_id: 'p1', scan_id: 'scan_a', language: 'python', similarity: 60, ai_status: 'skipped', risk_level: null, ai_explanation: null,
        submission_a: { submission_id: 'sv01.py', student_id: 'sv01', line_count: 3, source_code: 'a = 1\nb = 2\nprint(a)' },
        submission_b: { submission_id: 'sv02.py', student_id: 'sv02', line_count: 2, source_code: 'x = 1\r\nprint(x)' },
        segments: [{ a_from: 2, a_to: 3, b_from: 1, b_to: 2 }],
      }],
    });
    window.location.hash = '#/compare/scan_a/p1';
    render(<App />);

    const left = await screen.findByLabelText('Mã nguồn sv01.py');
    const right = screen.getByLabelText('Mã nguồn sv02.py');
    expect(left.querySelectorAll('.matched')).toHaveLength(2);
    expect(left.querySelector('.matched')).toHaveTextContent('b = 2');
    expect(right.querySelectorAll('.matched')).toHaveLength(2);
    expect(screen.getByText('A 2–3 ↔ B 1–2')).toBeInTheDocument();
  });
});

function scanSummary(overrides) {
  return {
    scan_id: 'scan_x', assignment_id: 'BT01', language: 'python', source: 'upload', status: 'done', error_message: null,
    submission_count: 2, pair_count: 0, max_similarity: null,
    created_at: '2026-12-01T09:00:00Z', started_at: '2026-12-01T09:00:01Z', finished_at: '2026-12-01T09:00:03Z',
    ...overrides,
  };
}

/** Replaces fetch with fixed responses keyed by "METHOD path". */
function mockApi(routes) {
  const fetchMock = vi.fn(async (url, options = {}) => {
    const route = routes[`${options.method ?? 'GET'} ${url}`];
    if (!route) return new Response(null, { status: 404 });
    const [status, body] = route;
    return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}
