import { useState } from 'react'

export const shareUrl = (scanId: string) => `${window.location.origin}/share/${scanId}`

/** Chép liên kết rồi báo bằng toast. */
export function useCopyLink() {
  const [copied, setCopied] = useState(false)
  return {
    copied,
    setCopied,
    async copy(url: string) {
      await navigator.clipboard.writeText(url)
      setCopied(true)
    },
  }
}
