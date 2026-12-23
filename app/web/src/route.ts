export type Page = 'usage' | 'keys' | 'docs'

// Đường dẫn dạng #/keys hoặc #/usage?project=<id>
export interface Route { page: Page; params: URLSearchParams }

export function parseRoute(hash: string): Route {
  const [path, query] = hash.replace(/^#\/?/, '').split('?')
  const page: Page = path === 'keys' || path === 'docs' ? path : 'usage'
  return { page, params: new URLSearchParams(query) }
}

export function go(page: Page, params?: Record<string, string>) {
  const query = params ? new URLSearchParams(params).toString() : ''
  window.location.hash = `/${page}${query ? '?' + query : ''}`
}
