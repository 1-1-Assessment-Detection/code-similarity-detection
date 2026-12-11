import { useEffect, useMemo, useState } from 'react';
import Header from './components/Header';
import Sidebar from './components/Sidebar';
import ComparePage from './pages/ComparePage';
import RankingPage from './pages/RankingPage';
import ScanSessionsPage from './pages/ScanSessionsPage';

// Ranking and comparison are opened from a scan, so they keep "Phiên quét" active in the menu.
const pageConfig = {
  scans: {
    title: 'Phiên quét',
    eyebrow: 'Queue',
    component: ScanSessionsPage,
    menu: 'scans',
  },
  ranking: {
    title: 'Xếp hạng cặp nghi vấn',
    eyebrow: 'Ranking',
    description: 'Ưu tiên điều tra theo điểm tương đồng và mức rủi ro.',
    component: RankingPage,
    menu: 'scans',
  },
  compare: {
    title: 'So sánh code Side-by-Side',
    eyebrow: 'Evidence',
    description: 'Đối chiếu dòng 1-based và giải thích AI có kiểm soát.',
    component: ComparePage,
    menu: 'scans',
  },
};

function decodeSegment(segment) {
  try {
    return decodeURIComponent(segment);
  } catch {
    return segment;
  }
}

/** `#/page/param1/param2`, e.g. `#/compare/<scanId>/<pairId>`. */
function getRouteFromHash() {
  const [page, ...params] = window.location.hash.replace(/^#\/?/, '').split('/').map(decodeSegment);
  return pageConfig[page] ? { page, params } : { page: 'scans', params: [] };
}

function getInitialTheme() {
  const storedTheme = window.localStorage.getItem('codelens-theme');
  if (storedTheme === 'dark' || storedTheme === 'light') return storedTheme;
  return window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

export default function App() {
  const [route, setRoute] = useState(getRouteFromHash);
  const activePage = route.page;
  const [theme, setTheme] = useState(getInitialTheme);
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);

  useEffect(() => {
    const handleHashChange = () => setRoute(getRouteFromHash());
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
        activePage={currentPage.menu}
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
          <Page params={route.params} />
        </main>
      </div>
    </div>
  );
}
