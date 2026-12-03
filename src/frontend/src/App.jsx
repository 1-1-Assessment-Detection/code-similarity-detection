import { useEffect, useMemo, useState } from 'react';
import Header from './components/Header';
import Sidebar from './components/Sidebar';
import ClusterGraphPage from './pages/ClusterGraphPage';
import ComparePage from './pages/ComparePage';
import CreateScanPage from './pages/CreateScanPage';
import RankingPage from './pages/RankingPage';
import ScanSessionsPage from './pages/ScanSessionsPage';

const pageConfig = {
  'create-scan': {
    title: 'Tạo phiên quét ZIP',
    eyebrow: '01 / Intake',
    description: 'Tải bộ bài nộp và bắt đầu phân tích bất đồng bộ.',
    component: CreateScanPage,
  },
  scans: {
    title: 'Danh sách phiên quét',
    eyebrow: '02 / Queue',
    description: 'Theo dõi trạng thái processing, done và error.',
    component: ScanSessionsPage,
  },
  ranking: {
    title: 'Xếp hạng cặp nghi vấn',
    eyebrow: '03 / Ranking',
    description: 'Ưu tiên điều tra theo điểm tương đồng và mức rủi ro.',
    component: RankingPage,
  },
  compare: {
    title: 'So sánh code Side-by-Side',
    eyebrow: '04 / Evidence',
    description: 'Đối chiếu dòng 1-based và giải thích AI có kiểm soát.',
    component: ComparePage,
  },
  clusters: {
    title: 'Cluster Graph',
    eyebrow: '05 / Network',
    description: 'Khám phá nhóm bài nộp có liên kết tương đồng.',
    component: ClusterGraphPage,
  },
};

function getPageFromHash() {
  const page = window.location.hash.replace('#/', '');
  return pageConfig[page] ? page : 'create-scan';
}

function getInitialTheme() {
  const storedTheme = window.localStorage.getItem('codelens-theme');
  if (storedTheme === 'dark' || storedTheme === 'light') return storedTheme;
  return window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

export default function App() {
  const [activePage, setActivePage] = useState(getPageFromHash);
  const [theme, setTheme] = useState(getInitialTheme);
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);

  useEffect(() => {
    const handleHashChange = () => setActivePage(getPageFromHash());
    window.addEventListener('hashchange', handleHashChange);
    return () => window.removeEventListener('hashchange', handleHashChange);
  }, []);

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    document.documentElement.style.colorScheme = theme;
    window.localStorage.setItem('codelens-theme', theme);
  }, [theme]);

  const currentPage = useMemo(() => pageConfig[activePage], [activePage]);
  const Page = currentPage.component;

  return (
    <div className="app-shell">
      <Sidebar
        activePage={activePage}
        isOpen={isSidebarOpen}
        onClose={() => setIsSidebarOpen(false)}
      />
      <div className="app-main">
        <Header
          meta={currentPage}
          theme={theme}
          onMenuOpen={() => setIsSidebarOpen(true)}
          onThemeToggle={() => setTheme((value) => (value === 'light' ? 'dark' : 'light'))}
        />
        <main className="page-content">
          <Page />
        </main>
      </div>
    </div>
  );
}
