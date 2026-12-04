import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import App from './App';

describe('CodeLens interface', () => {
  beforeEach(() => {
    window.location.hash = '';
    window.localStorage.clear();
    delete document.documentElement.dataset.theme;
  });

  it('opens on the scan creation screen with the five Figma navigation items', () => {
    render(<App />);

    expect(screen.getByRole('heading', { level: 1, name: 'Tạo phiên quét ZIP' })).toBeInTheDocument();

    const navigation = screen.getByRole('navigation', { name: 'Điều hướng chính' });
    expect(within(navigation).getAllByRole('link')).toHaveLength(5);
    expect(within(navigation).getByRole('link', { name: /Cluster Graph/ })).toBeInTheDocument();
  });

  it('persists the selected dark theme', async () => {
    render(<App />);

    fireEvent.click(screen.getByRole('button', { name: 'Chuyển sang chế độ tối' }));

    await waitFor(() => expect(document.documentElement).toHaveAttribute('data-theme', 'dark'));
    expect(window.localStorage.getItem('codelens-theme')).toBe('dark');
  });

  it('rejects a non-ZIP upload before any API call', () => {
    const { container } = render(<App />);
    const fileInput = container.querySelector('input[type="file"]');
    const invalidFile = new File(['plain text'], 'submissions.txt', { type: 'text/plain' });

    fireEvent.change(fileInput, { target: { files: [invalidFile] } });

    expect(screen.getByText('Vui lòng chọn đúng tệp có phần mở rộng .zip.')).toBeInTheDocument();
  });

  it('filters the scan queue by session id', () => {
    window.location.hash = '#/scans';
    render(<App />);

    fireEvent.change(screen.getByPlaceholderText('Tìm mã phiên hoặc bài tập'), {
      target: { value: 'SCAN-26015' },
    });

    expect(screen.getByText('SCAN-26015')).toBeInTheDocument();
    expect(screen.queryByText('SCAN-26018')).not.toBeInTheDocument();
  });
});
