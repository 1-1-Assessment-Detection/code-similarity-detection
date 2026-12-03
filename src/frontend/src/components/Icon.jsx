import searchIcon from '../assets/icon-search.svg';
import swapIcon from '../assets/icon-swap.svg';
import uploadIcon from '../assets/icon-upload.svg';
import zoomIcon from '../assets/icon-zoom.svg';

export default function Icon({ name, size = 20, strokeWidth = 1.8 }) {
  const assetIcons = {
    search: searchIcon,
    swap: swapIcon,
    upload: uploadIcon,
    zoom: zoomIcon,
  };

  if (assetIcons[name]) {
    return <img aria-hidden="true" className="icon" src={assetIcons[name]} alt="" />;
  }

  const paths = {
    dashboard: <><rect x="3" y="3" width="7" height="7" rx="2" /><rect x="14" y="3" width="7" height="7" rx="2" /><rect x="3" y="14" width="7" height="7" rx="2" /><rect x="14" y="14" width="7" height="7" rx="2" /></>,
    plus: <><path d="M12 5v14" /><path d="M5 12h14" /></>,
    scans: <><path d="M6 2h9l4 4v16H6z" /><path d="M14 2v5h5" /><path d="M9 12h7M9 16h7" /></>,
    ranking: <><path d="M6 19V9M12 19V5M18 19v-7" /><path d="M3 21h18" /></>,
    compare: <><path d="m8 7-4 5 4 5M16 7l4 5-4 5" /><path d="m14 4-4 16" /></>,
    cluster: <><circle cx="12" cy="5" r="3" /><circle cx="5" cy="18" r="3" /><circle cx="19" cy="18" r="3" /><path d="m10.5 7.6-4 7.8M13.5 7.6l4 7.8M8 18h8" /></>,
    sun: <><circle cx="12" cy="12" r="4" /><path d="M12 2v2M12 20v2M4.93 4.93l1.42 1.42M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.42-1.42M17.66 6.34l1.41-1.41" /></>,
    moon: <path d="M20.5 14.2A8.5 8.5 0 0 1 9.8 3.5 8.5 8.5 0 1 0 20.5 14.2Z" />,
    filter: <><path d="M4 5h16M7 12h10M10 19h4" /></>,
    file: <><path d="M6 2h9l4 4v16H6z" /><path d="M14 2v5h5" /></>,
    play: <path d="m8 5 11 7-11 7z" />,
    chevron: <path d="m9 18 6-6-6-6" />,
    arrowUp: <><path d="m18 15-6-6-6 6" /><path d="M12 9v11" /></>,
    clock: <><circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /></>,
    users: <><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" /><circle cx="9" cy="7" r="4" /><path d="M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" /></>,
    shield: <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10Z" />,
    dots: <><circle cx="5" cy="12" r="1" fill="currentColor" /><circle cx="12" cy="12" r="1" fill="currentColor" /><circle cx="19" cy="12" r="1" fill="currentColor" /></>,
    download: <><path d="M12 3v12M7 10l5 5 5-5" /><path d="M5 21h14" /></>,
    menu: <><path d="M4 7h16M4 12h16M4 17h16" /></>,
    close: <><path d="m6 6 12 12M18 6 6 18" /></>,
    check: <path d="m5 12 4 4L19 6" />,
    alert: <><path d="M12 3 2.5 20h19z" /><path d="M12 9v4M12 17h.01" /></>,
  };

  return (
    <svg
      aria-hidden="true"
      className="icon"
      fill="none"
      height={size}
      viewBox="0 0 24 24"
      width={size}
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth={strokeWidth}
    >
      {paths[name] ?? paths.dashboard}
    </svg>
  );
}
