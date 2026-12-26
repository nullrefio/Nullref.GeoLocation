import { useState } from 'react'

/** Copies `text` and says so. If the clipboard is unavailable it says that instead of pretending. */
export function CopyButton({ text, label }: { text: string; label: string }) {
  const [status, setStatus] = useState<'idle' | 'copied' | 'failed'>('idle')

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text)
      setStatus('copied')
    } catch {
      setStatus('failed')
    }
    window.setTimeout(() => setStatus('idle'), 2000)
  }

  return (
    <button type="button" className="btn btn-quiet btn-small" onClick={copy}>
      {status === 'copied' ? 'Copied' : status === 'failed' ? 'Copy failed' : label}
    </button>
  )
}
