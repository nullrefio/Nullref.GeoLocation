import type { AnchorHTMLAttributes } from 'react'

/** Every link that leaves the site opens in a new tab with rel="noopener noreferrer". */
export function ExternalLink(props: AnchorHTMLAttributes<HTMLAnchorElement>) {
  // eslint-disable-next-line jsx-a11y/anchor-has-content -- children arrive through props
  return <a {...props} target="_blank" rel="noopener noreferrer" />
}
