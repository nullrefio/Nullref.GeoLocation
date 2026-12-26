import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

/**
 * Tokens live on :root (light) and [data-theme='dark'] in index.css. Every text/background pair
 * must pass WCAG AA in BOTH themes (Midnight Console palette).
 */
const css = readFileSync(new URL('../index.css', import.meta.url), 'utf8')
const html = readFileSync(new URL('../../index.html', import.meta.url), 'utf8')

function block(selector: RegExp): Record<string, string> {
  const body = selector.exec(css)?.[1] ?? ''
  const out: Record<string, string> = {}
  for (const m of body.matchAll(/--([\w-]+):\s*([^;]+);/g)) out[m[1]] = m[2].trim()
  return out
}

const light = block(/:root\s*\{([^}]*)\}/)
const darkOverrides = block(/\[data-theme='dark'\]\s*\{([^}]*)\}/)
const themes: Record<string, Record<string, string>> = {
  light,
  dark: { ...light, ...darkOverrides },
}

function channel(hex: string, i: number): number {
  const c = Number.parseInt(hex.slice(1 + i * 2, 3 + i * 2), 16) / 255
  return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4)
}
const luminance = (hex: string) =>
  0.2126 * channel(hex, 0) + 0.7152 * channel(hex, 1) + 0.0722 * channel(hex, 2)

/** Composite an #rrggbbaa colour over an opaque #rrggbb background. */
function over(fg: string, bg: string): string {
  const a = fg.length === 9 ? Number.parseInt(fg.slice(7), 16) / 255 : 1
  const mix = (i: number) =>
    Math.round(
      Number.parseInt(fg.slice(1 + i * 2, 3 + i * 2), 16) * a +
        Number.parseInt(bg.slice(1 + i * 2, 3 + i * 2), 16) * (1 - a),
    )
      .toString(16)
      .padStart(2, '0')
  return `#${mix(0)}${mix(1)}${mix(2)}`
}

function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (hi + 0.05) / (lo + 0.05)
}

describe('theme tokens', () => {
  it('defines the same colour tokens in both themes', () => {
    const colours = (tokens: Record<string, string>) =>
      Object.keys(tokens)
        .filter((k) => k.startsWith('color-'))
        .sort()
    expect(colours(darkOverrides)).toEqual(colours(light))
  })

  it('keeps the Midnight Console dark palette: near-black canvas, sky-blue actions, mint success', () => {
    const dark = themes.dark
    expect(dark['color-bg']).toBe('#0a0a11')
    expect(dark['color-surface']).toBe('#12121d')
    expect(dark['color-primary']).toBe('#7cc4ff')
    expect(dark['color-accent']).toBe('#5fd6a0')
    expect(luminance(dark['color-bg'])).toBeLessThan(0.02)
    expect(luminance(themes.light['color-bg'])).toBeGreaterThan(0.8)
  })

  it('sets the theme before first paint', () => {
    expect(html).toContain("localStorage.getItem('geo-theme')")
    expect(html).toContain("setAttribute('data-theme'")
  })

  it('components read tokens, never hard-coded colours', () => {
    const outside = css
      .replace(/:root\s*\{[^}]*\}/, '')
      .replace(/\[data-theme='dark'\]\s*\{[^}]*\}/, '')
    expect(outside.match(/#[0-9a-fA-F]{3,8}\b/g) ?? []).toEqual([])
  })

  const text: [string, string, string][] = [
    ['color-ink', 'color-bg', 'text on page'],
    ['color-ink', 'color-surface', 'text on cards'],
    ['color-ink', 'color-surface-raised', 'text on raised panels'],
    ['color-ink', 'color-bg-deep', 'text on code blocks and the footer'],
    ['color-ink-muted', 'color-bg', 'muted text on page'],
    ['color-ink-muted', 'color-surface', 'muted text on cards'],
    ['color-ink-muted', 'color-surface-raised', 'muted text on raised panels'],
    ['color-ink-muted', 'color-bg-deep', 'muted text on the footer'],
    ['color-link', 'color-bg', 'links on page'],
    ['color-link', 'color-surface', 'links on cards'],
    ['color-accent', 'color-bg', 'mint on page'],
    ['color-accent', 'color-surface', 'mint on cards'],
    ['color-danger', 'color-surface', 'danger on cards'],
    ['color-violet', 'color-bg', 'violet kickers on the page'],
    ['color-violet', 'color-surface', 'violet on cards'],
    ['color-violet', 'color-bg-deep', 'violet on the footer and code blocks'],
    ['color-violet', 'color-surface-raised', 'violet on raised panels'],
    ['color-amber', 'color-surface', 'amber on cards'],
    ['color-pink', 'color-surface', 'pink on cards'],
    ['color-sky', 'color-surface', 'sky on cards'],
    ['color-on-primary', 'color-primary', 'text on primary buttons'],
    ['color-on-primary', 'color-primary-hover', 'text on hovered primary buttons'],
    ['color-on-primary', 'color-brand-end', 'brand mark text at the gradient end'],
    ['color-on-accent', 'color-accent', 'text on mint fills'],
    ['color-bg', 'color-ink', 'text on hovered mint buttons'],
  ]

  describe.each(Object.keys(themes))('%s theme', (name) => {
    const t = themes[name]

    it.each(text)('%s on %s passes WCAG AA (4.5:1): %s', (fg, bg) => {
      expect(contrast(t[fg], t[bg])).toBeGreaterThanOrEqual(4.5)
    })

    it('tinted badges and icons keep readable text', () => {
      const tints: [string, string][] = [
        ['color-accent', 'color-accent-soft'],
        ['color-danger', 'color-danger-soft'],
        ['color-violet', 'color-violet-soft'],
        ['color-amber', 'color-amber-soft'],
        ['color-sky', 'color-sky-soft'],
        ['color-pink', 'color-pink-soft'],
      ]
      for (const [fg, soft] of tints) {
        expect(contrast(t[fg], over(t[soft], t['color-surface']))).toBeGreaterThanOrEqual(4.5)
      }
    })

    it('the error notice keeps readable text on its tint', () => {
      const fill = over(t['color-danger-soft'], t['color-bg'])
      expect(contrast(t['color-ink'], fill)).toBeGreaterThanOrEqual(4.5)
      expect(contrast(t['color-ink-muted'], fill)).toBeGreaterThanOrEqual(4.5)
    })

    it('a highlighted suggestion keeps readable text', () => {
      const fill = over(t['color-violet-soft'], t['color-surface'])
      expect(contrast(t['color-ink'], fill)).toBeGreaterThanOrEqual(4.5)
    })
  })
})
