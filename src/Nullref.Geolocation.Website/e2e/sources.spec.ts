import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test('lists each source with its vintage, licence and attribution', async ({ page }) => {
  await mockApi(page)
  await page.goto('/sources')
  const link = page.getByRole('link', { name: 'GeoNames postal codes (US)' })
  await expect(link).toHaveAttribute('href', 'https://download.geonames.org/export/zip/US.zip')
  await expect(link).toHaveAttribute('rel', 'noopener noreferrer')
  await expect(page.getByText(/Vintage 2026-10 · CC BY 4.0/)).toBeVisible()
  await expect(page.getByRole('main').getByText(/Postal code data from GeoNames/)).toBeVisible()
  await expect(page.getByText(/loaded 10\/29\/2026/)).toBeVisible()
})

test('shows an error with retry when the API is down', async ({ page }) => {
  await mockApi(page, { sources: 503 })
  await page.goto('/sources')
  await expect(page.getByRole('heading', { name: 'Could not load the sources' })).toBeVisible()
})
