import Icon from './Icon';

export function ErrorNotice({ error, onRetry }) {
  return (
    <div className="inline-notice error" role="alert">
      <Icon name="alert" size={18} />
      <span>
        {error.message}
        {error.details?.length > 0 && <ul className="error-details">{error.details.map((detail) => <li key={detail}>{detail}</li>)}</ul>}
      </span>
      {onRetry && <button className="button secondary small" type="button" onClick={onRetry}>Thử lại</button>}
    </div>
  );
}

export function LoadingState({ label = 'Đang tải dữ liệu…' }) {
  return <div className="empty-state" role="status"><Icon name="clock" size={28} /><strong>{label}</strong></div>;
}

export function EmptyState({ icon = 'search', title, children }) {
  return <div className="empty-state"><Icon name={icon} size={28} /><strong>{title}</strong>{children && <span>{children}</span>}</div>;
}
