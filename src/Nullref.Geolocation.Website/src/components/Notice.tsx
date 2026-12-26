import type { ReactNode } from 'react'

/** The one place that renders "nothing found", "incomplete" and "something broke". */
export function Notice({
  title,
  children,
  tone = 'info',
  action,
}: {
  title: string
  children?: ReactNode
  tone?: 'info' | 'error'
  action?: ReactNode
}) {
  return (
    <div
      className={tone === 'error' ? 'state-notice is-error' : 'state-notice'}
      role={tone === 'error' ? 'alert' : 'status'}
    >
      <div>
        <h2>{title}</h2>
        {children ? <p>{children}</p> : null}
      </div>
      {action}
    </div>
  )
}
