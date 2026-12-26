import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test.beforeEach(async ({ page }) => {
  await mockApi(page)
})

test('markets the product and shows live coverage from the API', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { level: 1 })).toContainText('in one request')
  await expect(page.getByRole('heading', { name: 'How it works' })).toBeVisible()
  await expect(page.getByText(/covers 2 states and territories/)).toBeVisible()
  const api = page.getByRole('link', { name: 'Explore the API' })
  await expect(api).toHaveAttribute('target', '_blank')
  await expect(api).toHaveAttribute('rel', 'noopener noreferrer')
})

test('the feature cards link to the explorer, compare, hazards and sources', async ({ page }) => {
  await page.goto('/')
  const main = page.getByRole('main')
  await expect(main.getByRole('link', { name: 'Explore every county' })).toHaveAttribute(
    'href',
    '/explore',
  )
  await expect(main.getByRole('link', { name: 'Compare places' })).toHaveAttribute(
    'href',
    '/compare',
  )
  await expect(main.getByRole('link', { name: 'Natural hazard risk' })).toHaveAttribute(
    'href',
    '/explore?metric=risk',
  )
  await expect(main.getByRole('link', { name: 'Sources you can check' })).toHaveAttribute(
    'href',
    '/sources',
  )
})

for (const [text, target] of [
  ['30301', '/lookup?mode=zip&zip=30301'],
  ['Atlanta, GA', '/lookup?mode=city&city=Atlanta&state=GA'],
  ['atl', '/lookup?mode=search&term=atl'],
] as const) {
  test(`searching "${text}" opens ${target}`, async ({ page }) => {
    await page.goto('/')
    await page.getByRole('combobox').fill(text)
    await page.getByRole('button', { name: 'Look up' }).click()
    await expect(page).toHaveURL(new RegExp(target.replace(/[?]/g, '\\?')))
  })
}

test('an empty search stays on the home page', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Look up' }).click()
  await expect(page).toHaveURL(/\/$/)
})
