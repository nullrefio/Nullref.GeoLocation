import { expect, test } from '@playwright/test'
import { mockApi } from './mockApi'

test('shows places chosen in the URL side by side', async ({ page }) => {
  await mockApi(page)
  await page.goto('/compare?p=county:13121&p=city:Austin,TX')
  const table = page.getByRole('table')
  await expect(table.getByText('1,066,710')).toBeVisible()
  await expect(table.getByRole('link', { name: 'Fulton County, GA' })).toHaveAttribute(
    'href',
    '/county/13121',
  )
  await expect(table.getByRole('link', { name: 'Austin, TX' })).toBeVisible()
  await expect(table.getByText('$80,000', { exact: false })).toBeVisible()
  await expect(table.getByText('Relatively High')).toBeVisible()
})

test('offers examples when empty and ignores invalid places in the URL', async ({ page }) => {
  await mockApi(page)
  await page.goto('/compare?p=zip:12&p=nonsense')
  await expect(page.getByRole('link', { name: 'Atlanta, Austin, Denver' })).toBeVisible()
  await expect(page.getByRole('table')).toHaveCount(0)
})

test('adds a ZIP from the form, rejects a bad one, and removes a place', async ({ page }) => {
  await mockApi(page)
  await page.goto('/compare')
  await page.getByLabel('ZIP code').fill('12')
  await page.getByRole('button', { name: 'Add to comparison' }).click()
  await expect(page.getByRole('alert')).toContainText('five-digit ZIP')

  await page.getByLabel('ZIP code').fill('30301')
  await page.getByRole('button', { name: 'Add to comparison' }).click()
  await expect(page.getByRole('table')).toBeVisible()
  await expect(page).toHaveURL(/p=zip(:|%3A)30301/)

  await page.getByRole('button', { name: /^Remove/ }).click()
  await expect(page.getByRole('table')).toHaveCount(0)
})
