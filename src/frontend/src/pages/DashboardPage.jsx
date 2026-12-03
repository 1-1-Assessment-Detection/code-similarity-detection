import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { scanSessions } from '../data/mockData';

const metrics = [
  { label: 'Phiên quét tháng này', value: '18', detail: '+12,5% so với tháng trước', icon: 'scans', tone: 'blue' },
  { label: 'Bài nộp đã phân tích', value: '624', detail: '98,7% xử lý thành công', icon: 'users', tone: 'violet' },
  { label: 'Cặp cần xem xét', value: '31', detail: '8 cặp có rủi ro cao', icon: 'alert', tone: 'orange' },
  { label: 'Thời gian trung bình', value: '2m 41s', detail: 'Nhanh hơn 18 giây', icon: 'clock', tone: 'green' },
];

export default function DashboardPage() {
  return (
    <div className="page-stack">
      <section className="welcome-banner">
        <div>
          <span className="section-kicker">Báo cáo hoạt động</span>
          <h2>Chào buổi sáng, Thiên</h2>
          <p>Hệ thống đã hoàn thành 4 phiên quét trong 24 giờ qua. Có 8 cặp bài rủi ro cao đang chờ xem xét.</p>
        </div>
        <a className="button primary" href="#/create-scan"><Icon name="plus" size={18} />Tạo phiên quét</a>
      </section>

      <section className="metrics-grid" aria-label="Chỉ số tổng quan">
        {metrics.map((metric) => (
          <article className="metric-card" key={metric.label}>
            <div className={`metric-icon ${metric.tone}`}><Icon name={metric.icon} size={21} /></div>
            <div>
              <span>{metric.label}</span>
              <strong>{metric.value}</strong>
              <small><Icon name="arrowUp" size={13} />{metric.detail}</small>
            </div>
          </article>
        ))}
      </section>

      <div className="dashboard-grid">
        <section className="panel recent-panel">
          <div className="panel-heading">
            <div><span className="section-kicker">Cập nhật gần đây</span><h2>Phiên quét mới nhất</h2></div>
            <a className="text-link" href="#/scans">Xem tất cả</a>
          </div>
          <div className="session-list">
            {scanSessions.slice(0, 4).map((scan) => (
              <a className="session-row" href="#/scans" key={scan.id}>
                <div className="session-file-icon"><Icon name="file" /></div>
                <div className="session-main">
                  <strong>{scan.assignment}</strong>
                  <span>{scan.id} · {scan.language} · {scan.submissions} bài nộp</span>
                </div>
                <div className="session-time"><span>{scan.createdAt.split(' · ')[0]}</span><small>{scan.duration}</small></div>
                <StatusBadge status={scan.status} />
                <Icon name="chevron" size={17} />
              </a>
            ))}
          </div>
        </section>

        <section className="panel risk-panel">
          <div className="panel-heading">
            <div><span className="section-kicker">Phân bố</span><h2>Mức độ rủi ro</h2></div>
            <span className="mock-label">Dữ liệu minh họa</span>
          </div>
          <div className="risk-chart-wrap">
            <div className="risk-donut"><div><strong>48</strong><span>cặp phân tích</span></div></div>
            <div className="risk-legend">
              <div><i className="risk-dot high" /><span>Rủi ro cao</span><strong>8</strong><small>16,7%</small></div>
              <div><i className="risk-dot medium" /><span>Trung bình</span><strong>15</strong><small>31,3%</small></div>
              <div><i className="risk-dot low" /><span>Rủi ro thấp</span><strong>25</strong><small>52,0%</small></div>
            </div>
          </div>
          <a className="button secondary full-width" href="#/ranking"><Icon name="ranking" size={17} />Mở bảng xếp hạng</a>
        </section>
      </div>

      <section className="panel quick-actions-panel">
        <div className="panel-heading compact"><div><span className="section-kicker">Truy cập nhanh</span><h2>Công cụ phân tích</h2></div></div>
        <div className="quick-actions">
          <a href="#/compare"><span className="quick-icon blue"><Icon name="compare" /></span><div><strong>So sánh hai bài</strong><small>Xem đoạn mã tương đồng song song</small></div><Icon name="chevron" /></a>
          <a href="#/clusters"><span className="quick-icon violet"><Icon name="cluster" /></span><div><strong>Mở Cluster Graph</strong><small>Khám phá các nhóm liên kết</small></div><Icon name="chevron" /></a>
          <a href="#/ranking"><span className="quick-icon orange"><Icon name="ranking" /></span><div><strong>Xem xếp hạng</strong><small>Ưu tiên cặp có điểm cao</small></div><Icon name="chevron" /></a>
        </div>
      </section>
    </div>
  );
}
