import { useMemo, useState } from 'react';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { clusterEdges, clusterNodes } from '../data/mockData';

const clusterMeta = {
  1: { name: 'Nhóm Quick Sort', color: '#4778ff', description: '4 bài có cấu trúc chia để trị gần giống nhau.' },
  2: { name: 'Nhóm đổi vòng lặp', color: '#9b6cff', description: '4 bài giữ logic, thay đổi cú pháp điều khiển.' },
  3: { name: 'Nhóm tham khảo chung', color: '#29a878', description: '3 bài có một số đoạn mẫu phổ biến.' },
};

export default function ClusterGraphPage() {
  const [selectedCluster, setSelectedCluster] = useState(1);
  const [minimumScore, setMinimumScore] = useState(45);

  const visibleEdges = useMemo(() => clusterEdges.filter((edge) => edge[2] >= minimumScore), [minimumScore]);
  const nodeById = useMemo(() => Object.fromEntries(clusterNodes.map((node) => [node.id, node])), []);
  const selectedNodes = clusterNodes.filter((node) => node.cluster === selectedCluster);

  return (
    <div className="page-stack">
      <section className="graph-metrics">
        <article><span>11</span><small>Sinh viên có liên kết</small></article><article><span>3</span><small>Cụm được phát hiện</small></article><article><span>12</span><small>Liên kết hiển thị</small></article><article><span>94,8%</span><small>Độ tương đồng cao nhất</small></article>
      </section>

      <div className="cluster-layout">
        <section className="panel graph-panel">
          <div className="panel-heading graph-heading"><div><span className="section-kicker">SCAN-26018 · BT01</span><h2>Mạng lưới tương đồng</h2></div><div className="graph-controls"><label><span>Điểm tối thiểu</span><strong>{minimumScore}%</strong><input type="range" min="40" max="90" step="5" value={minimumScore} onChange={(event) => setMinimumScore(Number(event.target.value))} /></label><button className="icon-button bordered" type="button" aria-label="Phóng to đồ thị"><Icon name="zoom" size={18} /></button></div></div>
          <div className="graph-canvas">
            <svg role="img" aria-labelledby="graph-title graph-description" viewBox="110 25 620 430">
              <title id="graph-title">Đồ thị các nhóm bài nộp tương đồng</title>
              <desc id="graph-description">Ba cụm sinh viên được nối bằng các cạnh có điểm tương đồng từ {minimumScore} phần trăm.</desc>
              {visibleEdges.map(([sourceId, targetId, score]) => {
                const source = nodeById[sourceId]; const target = nodeById[targetId];
                return <g key={`${sourceId}-${targetId}`}><line className={`graph-edge cluster-${source.cluster}`} x1={source.x} y1={source.y} x2={target.x} y2={target.y} style={{ '--edge-opacity': Math.max(0.28, score / 100) }} /><text className="edge-label" x={(source.x + target.x) / 2} y={(source.y + target.y) / 2 - 6}>{score}%</text></g>;
              })}
              {clusterNodes.map((node) => <g className={`graph-node ${selectedCluster === node.cluster ? 'selected' : ''}`} key={node.id} onClick={() => setSelectedCluster(node.cluster)} role="button" tabIndex="0" aria-label={`${node.id}, ${clusterMeta[node.cluster].name}`} onKeyDown={(event) => { if (event.key === 'Enter' || event.key === ' ') setSelectedCluster(node.cluster); }}><circle className={`node-ring cluster-${node.cluster}`} cx={node.x} cy={node.y} r="27" /><circle cx={node.x} cy={node.y} r="21" /><text x={node.x} y={node.y + 4}>{node.id}</text></g>)}
            </svg>
            <div className="graph-legend">{Object.entries(clusterMeta).map(([id, meta]) => <button className={Number(id) === selectedCluster ? 'active' : ''} type="button" key={id} onClick={() => setSelectedCluster(Number(id))}><i style={{ background: meta.color }} />{meta.name}</button>)}</div>
          </div>
        </section>

        <aside className="cluster-inspector">
          <section className="panel selected-cluster-card">
            <div className="cluster-color" style={{ background: clusterMeta[selectedCluster].color }}><Icon name="cluster" size={24} /></div>
            <span className="section-kicker">Cụm đang chọn</span><h2>{clusterMeta[selectedCluster].name}</h2><p>{clusterMeta[selectedCluster].description}</p>
            <div className="cluster-stat-row"><span><strong>{selectedNodes.length}</strong><small>thành viên</small></span><span><strong>{selectedCluster === 1 ? '89,2%' : selectedCluster === 2 ? '82,7%' : '58,0%'}</strong><small>trung bình</small></span></div>
            <a className="button secondary full-width" href="#/ranking">Mở danh sách cặp</a>
          </section>
          <section className="panel member-list"><div className="panel-heading compact"><div><span className="section-kicker">Thành viên</span><h2>Bài nộp trong cụm</h2></div></div>{selectedNodes.map((node) => <div className="member-row" key={node.id}><span className="member-avatar">{node.id.replace('SV', '')}</span><div><strong>{node.id}</strong><small>{node.submissionId}</small></div><StatusBadge status={node.risk} /></div>)}</section>
          <section className="panel graph-tip"><Icon name="shield" size={20} /><div><strong>Cách đọc đồ thị</strong><p>Nút là bài nộp, cạnh là cặp tương đồng. Đường đậm hơn biểu thị điểm cao hơn.</p></div></section>
        </aside>
      </div>
    </div>
  );
}
