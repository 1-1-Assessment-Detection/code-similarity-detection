import { Component, type ReactNode } from 'react'

// Bắt lỗi khi vẽ giao diện để hiện thông báo thay vì trang trắng
export default class ErrorBoundary extends Component<{ children: ReactNode }, { error: Error | null }> {
  state = { error: null as Error | null }

  static getDerivedStateFromError(error: Error) {
    return { error }
  }

  render() {
    if (!this.state.error) return this.props.children
    return (
      <main className="main">
        <p className="error">Giao diện bị lỗi: {this.state.error.message}</p>
        <a onClick={() => this.setState({ error: null })}>Thử lại</a>
      </main>
    )
  }
}
